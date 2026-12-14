using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BandCareer.Sim;

namespace BandCareer.Save
{
    public enum BandSaveStatus
    {
        /// <summary>Opens normally.</summary>
        Ready,
        /// <summary>A gig was started and never processed (a crash); it's processed when the band opens.</summary>
        GigToRecover,
        /// <summary>Saved by a newer build of the game. Listed, never opened or changed.</summary>
        TooNew,
        /// <summary>The file can't be read as a band save.</summary>
        Damaged,
    }

    /// <summary>One line of "Your bands". Read from the State row's columns, without loading the career.</summary>
    public sealed class BandSummary
    {
        public string Path;
        public string BandName;
        /// <summary>The band's latest in-game date.</summary>
        public GameDate? Today;
        public int Funds;
        /// <summary>Real time of the last save (UTC, ISO 8601).</summary>
        public string SavedAt;
        public BandSaveStatus Status;
        public string Problem;
    }

    /// <summary>
    /// The folder of band saves: one SQLite file per band, each opened on its own. Creating a band writes a new
    /// file under a temporary name and renames it once it's complete, so no other band is touched and a
    /// half-made band never shows up.
    /// </summary>
    public sealed class BandLibrary
    {
        public const string Extension = ".band.db";
        private const string CreatingExtension = ".creating";

        private readonly Func<string, ISaveDb> _open;
        private readonly Func<DateTime> _clock;

        public string Directory { get; }

        /// <param name="directory">The folder of band files (created when needed).</param>
        /// <param name="open">Opens a SQLite connection on a file path, creating the file if needed.</param>
        public BandLibrary(string directory, Func<string, ISaveDb> open, Func<DateTime> clock = null)
        {
            Directory = directory ?? throw new ArgumentNullException(nameof(directory));
            _open = open ?? throw new ArgumentNullException(nameof(open));
            _clock = clock;
        }

        /// <summary>Every band in the folder, most recently saved first. A file that can't be read is listed as Damaged.</summary>
        public List<BandSummary> List()
        {
            if (!System.IO.Directory.Exists(Directory)) return new List<BandSummary>();
            var bands = new List<BandSummary>();
            foreach (var path in System.IO.Directory.GetFiles(Directory, "*" + Extension).OrderBy(p => p, StringComparer.Ordinal))
            {
                bands.Add(Summarize(path));
            }

            return bands
                .OrderByDescending(b => b.SavedAt ?? "", StringComparer.Ordinal)
                .ThenBy(b => b.BandName ?? "", StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>Saves a new band (from Career.CreateBand) in a new file of its own.</summary>
        public BandSave Create(CareerState initial)
        {
            if (initial == null) throw new ArgumentNullException(nameof(initial));
            System.IO.Directory.CreateDirectory(Directory);
            string path = NewPath(initial.BandName);
            string temp = path + CreatingExtension;
            try
            {
                var db = _open(temp);
                try
                {
                    BandSave.Create(db, initial, _clock, temp);
                }
                finally
                {
                    db.Dispose();
                }

                File.Move(temp, path);
            }
            catch
            {
                TryDelete(temp);
                TryDelete(temp + "-journal");
                throw;
            }

            return Open(path, null);
        }

        /// <summary>
        /// Opens a band and processes any gig a crash left behind (see <see cref="BandSave.Recovered"/>).
        /// Throws <see cref="SaveTooNewException"/> for a save from a newer build, leaving it untouched.
        /// </summary>
        public BandSave Open(string path, Career career, StateMigrations migrations = null)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("no band save here", path);
            var db = _open(path);
            try
            {
                var save = BandSave.Open(db, _clock, path, migrations);
                if (career != null) save.Recover(career);
                return save;
            }
            catch
            {
                db.Dispose();
                throw;
            }
        }

        private BandSummary Summarize(string path)
        {
            var summary = new BandSummary { Path = path, BandName = BandNameFromFile(path) };
            try
            {
                using (var db = _open(path))
                {
                    int schema = SaveSchema.VersionOf(db);
                    if (schema > SaveSchema.Version)
                    {
                        summary.Status = BandSaveStatus.TooNew;
                        summary.Problem = "saved by a newer version of the game";
                        return summary;
                    }

                    if (schema < 1) throw new InvalidDataException("not a band save");
                    var row = db.Query<StateRow>("SELECT Id, Version, '' AS Json, BandName, Today, Funds, Revision, Command, CreatedAt, SavedAt FROM State WHERE Id = 1").FirstOrDefault();
                    if (row == null) throw new InvalidDataException("no band in this save");
                    summary.BandName = row.BandName;
                    summary.Today = new GameDate((int) row.Today);
                    summary.Funds = (int) row.Funds;
                    summary.SavedAt = row.SavedAt;
                    if (row.Version > CareerState.CurrentVersion)
                    {
                        summary.Status = BandSaveStatus.TooNew;
                        summary.Problem = "saved by a newer version of the game";
                    }
                    else
                    {
                        long open = db.Scalar<long>("SELECT COUNT(*) FROM Gig WHERE Processed = 0");
                        summary.Status = open > 0 ? BandSaveStatus.GigToRecover : BandSaveStatus.Ready;
                    }
                }
            }
            catch (Exception e)
            {
                summary.Status = BandSaveStatus.Damaged;
                summary.Problem = e.Message;
            }

            return summary;
        }

        private string NewPath(string bandName)
        {
            string slug = Slug(bandName);
            while (true)
            {
                string path = System.IO.Path.Combine(Directory, slug + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + Extension);
                if (!File.Exists(path) && !File.Exists(path + CreatingExtension)) return path;
            }
        }

        /// <summary>A file-name-safe version of the band name (the real name lives inside the file).</summary>
        public static string Slug(string name)
        {
            var sb = new StringBuilder();
            foreach (char c in (name ?? "").Trim().ToLowerInvariant())
            {
                if (c < 128 && char.IsLetterOrDigit(c)) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
                if (sb.Length >= 40) break;
            }

            string slug = sb.ToString().Trim('-');
            return slug.Length == 0 ? "band" : slug;
        }

        private static string BandNameFromFile(string path)
        {
            string file = System.IO.Path.GetFileName(path);
            return file.EndsWith(Extension, StringComparison.Ordinal) ? file.Substring(0, file.Length - Extension.Length) : file;
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
