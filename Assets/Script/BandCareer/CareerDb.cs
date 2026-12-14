using System;
using System.Collections.Generic;
using System.IO;
using BandCareer.Sim;
using SQLite;
using YARG.Helpers;

namespace BandCareer.Game
{
    [Table("Gig")]
    public class GigRow
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool Processed { get; set; }
        public string Report { get; set; }
    }

    [Table("GigSong")]
    public class GigSongRow
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        [Indexed]
        public int GigId { get; set; }
        public int Position { get; set; }
        public string SongKey { get; set; }
        public string Artist { get; set; }
        public string Title { get; set; }
    }

    [Table("Attempt")]
    public class AttemptRow
    {
        [PrimaryKey]
        public Guid Id { get; set; }
        [Indexed]
        public int GigId { get; set; }
        public string SongKey { get; set; }
        public AttemptStatus Status { get; set; }
        public bool Failed { get; set; }
        public float SongSpeed { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
    }

    [Table("AttemptResult")]
    public class AttemptResultRow
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        [Indexed]
        public Guid AttemptId { get; set; }
        public Guid ProfileId { get; set; }
        public string ProfileName { get; set; }
        public int Instrument { get; set; }
        public int Difficulty { get; set; }
        public double Percent { get; set; }
        public bool FullCombo { get; set; }
        public int Score { get; set; }
    }

    [Table("SongMastery")]
    public class SongMasteryRow
    {
        [PrimaryKey]
        public string SongKey { get; set; }
        public string Artist { get; set; }
        public string Title { get; set; }
        public int Points { get; set; }
        public int Performances { get; set; }
        public DateTime? MasteredAt { get; set; }
    }

    /// <summary>
    /// The spike's save file, kept apart from YARG's own score database.
    /// </summary>
    public sealed class CareerDb : IDisposable
    {
        private readonly SQLiteConnection _db;

        private CareerDb(string path)
        {
            _db = new SQLiteConnection(path);
            _db.CreateTable<GigRow>();
            _db.CreateTable<GigSongRow>();
            _db.CreateTable<AttemptRow>();
            _db.CreateTable<AttemptResultRow>();
            _db.CreateTable<SongMasteryRow>();
        }

        public static CareerDb Open()
        {
            string directory = Path.Combine(PathHelper.PersistentDataPath, "bandcareer");
            Directory.CreateDirectory(directory);
            return new CareerDb(Path.Combine(directory, "spike.db"));
        }

        public void RunInTransaction(Action action) => _db.RunInTransaction(action);

        public int CreateGig(IEnumerable<GigSongRow> songs)
        {
            var gig = new GigRow { CreatedAt = DateTime.Now };
            _db.RunInTransaction(() =>
            {
                _db.Insert(gig);
                int position = 0;
                foreach (var song in songs)
                {
                    song.GigId = gig.Id;
                    song.Position = position++;
                    _db.Insert(song);
                }
            });
            return gig.Id;
        }

        public List<GigSongRow> GetGigSongs(int gigId) =>
            _db.Query<GigSongRow>("SELECT * FROM GigSong WHERE GigId = ? ORDER BY Position", gigId);

        public List<GigRow> GetUnprocessedGigs() =>
            _db.Query<GigRow>("SELECT * FROM Gig WHERE Processed = 0 ORDER BY Id");

        public GigRow GetLastProcessedGig() =>
            _db.FindWithQuery<GigRow>("SELECT * FROM Gig WHERE Processed = 1 ORDER BY Id DESC LIMIT 1");

        /// <summary>
        /// Marks the gig processed. False if it already was, so its results are applied only once.
        /// </summary>
        public bool TryClaimGig(int gigId) =>
            _db.Execute("UPDATE Gig SET Processed = 1 WHERE Id = ? AND Processed = 0", gigId) == 1;

        public void SaveReport(int gigId, string report) =>
            _db.Execute("UPDATE Gig SET Report = ? WHERE Id = ?", report, gigId);

        public Guid StartAttempt(int gigId, string songKey, float songSpeed)
        {
            var attempt = new AttemptRow
            {
                Id = Guid.NewGuid(),
                GigId = gigId,
                SongKey = songKey,
                Status = AttemptStatus.Started,
                SongSpeed = songSpeed,
                StartedAt = DateTime.Now,
            };
            _db.Insert(attempt);
            return attempt.Id;
        }

        public void MarkFailed(Guid attemptId) =>
            _db.Execute("UPDATE Attempt SET Failed = 1 WHERE Id = ?", attemptId);

        /// <summary>
        /// Records a finished song. Does nothing if the attempt is no longer open, so a duplicate
        /// end-of-song signal can't record it twice.
        /// </summary>
        public bool CompleteAttempt(Guid attemptId, bool failed, IReadOnlyList<AttemptResultRow> results)
        {
            bool recorded = false;
            _db.RunInTransaction(() =>
            {
                int changed = _db.Execute(
                    "UPDATE Attempt SET Status = ?, Failed = (Failed OR ?), EndedAt = ? WHERE Id = ? AND Status = ?",
                    (int) AttemptStatus.Completed, failed, DateTime.Now, attemptId, (int) AttemptStatus.Started);
                if (changed != 1)
                {
                    return;
                }

                foreach (var result in results)
                {
                    result.AttemptId = attemptId;
                    _db.Insert(result);
                }

                recorded = true;
            });
            return recorded;
        }

        /// <summary>
        /// Closes attempts that were started but never finished: restarts, skips, quits and crashes.
        /// </summary>
        public int AbandonOpenAttempts(int gigId) =>
            _db.Execute("UPDATE Attempt SET Status = ?, EndedAt = ? WHERE GigId = ? AND Status = ?",
                (int) AttemptStatus.Abandoned, DateTime.Now, gigId, (int) AttemptStatus.Started);

        public List<AttemptRow> GetAttempts(int gigId) =>
            _db.Query<AttemptRow>("SELECT * FROM Attempt WHERE GigId = ? ORDER BY StartedAt", gigId);

        public List<AttemptResultRow> GetResults(Guid attemptId) =>
            _db.Query<AttemptResultRow>("SELECT * FROM AttemptResult WHERE AttemptId = ?", attemptId);

        public SongMasteryRow GetMastery(string songKey) =>
            _db.FindWithQuery<SongMasteryRow>("SELECT * FROM SongMastery WHERE SongKey = ?", songKey);

        public List<SongMasteryRow> GetAllMastery() =>
            _db.Query<SongMasteryRow>("SELECT * FROM SongMastery ORDER BY Points DESC, Title");

        public void SaveMastery(SongMasteryRow row) => _db.InsertOrReplace(row);

        public void Dispose() => _db.Dispose();
    }
}
