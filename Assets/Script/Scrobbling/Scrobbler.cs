using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using YARG.Core.Logging;
using YARG.Core.Song;
using YARG.Core.Utility;
using YARG.Gameplay;
using YARG.Menu.Persistent;

namespace YARG.Scrobbling
{
    /// <summary>
    /// Logs every song the player played (gameplay) or heard (menu music player) to a CSV
    /// in persistentDataPath, for later import into a scrobbling service.
    ///   scrobbles.csv         : one row per play (append-only)
    ///   scrobbles-summary.csv : per-song totals, rewritten after each new row
    /// A gameplay play counts when the song finished or at least half of it was played.
    /// A menu play counts when more than half of it was actually listened to (paused time excluded).
    /// Never throws into the game.
    /// </summary>
    public static class Scrobbler
    {
        private const string LOG_FILE = "scrobbles.csv";
        private const string SUMMARY_FILE = "scrobbles-summary.csv";
        private const string LOG_HEADER = "timestamp_utc,artist,title,album,source,seconds_heard,song_length_seconds";

        private static readonly object _lock = new();

        // Menu music player listening state
        private static SongEntry _menuSong;
        private static double _menuHeard;
        private static double _menuLength;

        private static string _dir;

        private static string Dir
        {
            get
            {
                // persistentDataPath must be read on the main thread; cache it the first time.
                _dir ??= Application.persistentDataPath;
                return _dir;
            }
        }

        // ---------------------------------------------------------------- gameplay

        /// <summary>Call from GameManager.OnDestroy, before the song runner is disposed.</summary>
        public static void OnGameplayExit(GameManager gm)
        {
            try
            {
                if (gm == null || gm.Song == null || gm.IsPractice || gm.IsReplay)
                {
                    return;
                }

                double length = gm.SongLength;
                if (length <= 0)
                {
                    length = gm.Song.SongLengthSeconds;
                }
                if (length <= 0)
                {
                    return;
                }

                double played = Math.Max(0, Math.Min(gm.SongTime, length));
                if (played >= length / 2.0)
                {
                    Record(gm.Song, "play", played, length);
                }
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Scrobbler: gameplay hook failed");
            }
        }

        // ---------------------------------------------------------------- menu music

        /// <summary>
        /// Call every frame from MusicPlayer.Update. <paramref name="song"/> is the song the current
        /// mixer is playing (null if none); listened time only accrues while <paramref name="playing"/>.
        /// A change of song finalises the previous one.
        /// </summary>
        public static void MenuTick(SongEntry song, bool playing, double deltaSeconds, double lengthSeconds)
        {
            try
            {
                if (song == null)
                {
                    return;
                }

                if (!ReferenceEquals(song, _menuSong))
                {
                    MenuFlush();
                    _menuSong = song;
                    _menuHeard = 0;
                    _menuLength = 0;
                }

                if (lengthSeconds > 0)
                {
                    _menuLength = lengthSeconds;
                }

                if (playing && deltaSeconds > 0 && deltaSeconds < 1.0)
                {
                    _menuHeard += deltaSeconds;
                }
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Scrobbler: menu tick failed");
            }
        }

        /// <summary>Finalise the current menu song (call when the music player is disabled).</summary>
        public static void MenuFlush()
        {
            try
            {
                var song = _menuSong;
                double heard = _menuHeard;
                double length = _menuLength > 0 ? _menuLength : song?.SongLengthSeconds ?? 0;

                _menuSong = null;
                _menuHeard = 0;
                _menuLength = 0;

                if (song == null || length <= 0)
                {
                    return;
                }

                if (heard > length / 2.0)
                {
                    Record(song, "menu", Math.Min(heard, length), length);
                }
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Scrobbler: menu flush failed");
            }
        }

        // ---------------------------------------------------------------- clipboard

        private const string COPIED_FILE = "scrobbles-copied.txt";

        /// <summary>Copies the plays logged since the last copy to the clipboard in the scrobble importer's format, so none is pasted twice.</summary>
        public static void CopyNewToClipboard() => CopyToClipboard(onlyNew: true);

        /// <summary>Copies the whole log to the clipboard in the scrobble importer's format.</summary>
        public static void CopyAllToClipboard() => CopyToClipboard(onlyNew: false);

        private static void CopyToClipboard(bool onlyNew)
        {
            try
            {
                string dir = Dir;
                lock (_lock)
                {
                    string logPath = Path.Combine(dir, LOG_FILE);
                    string copiedPath = Path.Combine(dir, COPIED_FILE);
                    if (!File.Exists(logPath))
                    {
                        ToastManager.ToastWarning("No plays logged yet.");
                        return;
                    }

                    var rows = File.ReadAllLines(logPath, Encoding.UTF8).Skip(1).Where(l => l.Length > 0).ToList();
                    int already = 0;
                    if (onlyNew && File.Exists(copiedPath) && int.TryParse(File.ReadAllText(copiedPath).Trim(), out int n))
                    {
                        already = Math.Min(Math.Max(n, 0), rows.Count);
                    }

                    var copy = rows.Skip(already).ToList();
                    if (copy.Count == 0)
                    {
                        ToastManager.ToastInformation("No new plays since the last copy.");
                        return;
                    }

                    GUIUtility.systemCopyBuffer = string.Join("\n", copy.Select(ToImport).Where(l => l != null)) + "\n";
                    File.WriteAllText(copiedPath, rows.Count.ToString(CultureInfo.InvariantCulture));
                    ToastManager.ToastInformation($"Copied {copy.Count} play{(copy.Count == 1 ? "" : "s")} to the clipboard.");
                }
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Scrobbler: copy to clipboard failed");
                ToastManager.ToastError("Couldn't copy the plays.");
            }
        }

        /// <summary>
        /// One log row in the importer's format: "artist", "track", "album", "timestamp", "album artist", "duration",
        /// every field quoted, no header; timestamp "yyyy-MM-dd HH:mm:ss" (UTC, as logged), duration in whole seconds.
        /// The album artist is the artist (the song files carry no separate one). Null for a row that can't be read.
        /// </summary>
        private static string ToImport(string row)
        {
            var f = ParseCsvLine(row);
            if (f.Count < 7 || string.IsNullOrEmpty(f[1]) || string.IsNullOrEmpty(f[2]))
            {
                return null;
            }

            string time = DateTime.TryParse(f[0], CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var t)
                ? t.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
                : "";
            return string.Join(", ", new[] { f[1], f[2], f[3], time, f[1], f[6] }.Select(Quoted));
        }

        private static string Quoted(string s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";

        // ---------------------------------------------------------------- files

        private static void Record(SongEntry song, string source, double heard, double length)
        {
            string artist = Clean(song.Artist.Original);
            string title = Clean(song.Name.Original);
            string album = Clean(song.Album.Original);
            string time = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

            string row = string.Join(",",
                Csv(time), Csv(artist), Csv(title), Csv(album), Csv(source),
                Math.Round(heard).ToString(CultureInfo.InvariantCulture),
                Math.Round(length).ToString(CultureInfo.InvariantCulture));

            string dir = Dir;
            lock (_lock)
            {
                try
                {
                    string logPath = Path.Combine(dir, LOG_FILE);
                    bool isNew = !File.Exists(logPath);
                    var sb = new StringBuilder();
                    if (isNew)
                    {
                        sb.Append(LOG_HEADER).Append('\n');
                    }
                    sb.Append(row).Append('\n');
                    File.AppendAllText(logPath, sb.ToString(), new UTF8Encoding(false));

                    YargLogger.LogInfo($"Scrobbled ({source}): {artist} - {title}");

                    WriteSummary(dir, logPath);
                }
                catch (Exception e)
                {
                    YargLogger.LogException(e, "Scrobbler: failed to write scrobble files");
                }
            }
        }

        private class Totals
        {
            public string Artist, Title, Album, Last;
            public int Played, Heard;
        }

        private static void WriteSummary(string dir, string logPath)
        {
            var totals = new Dictionary<string, Totals>(StringComparer.OrdinalIgnoreCase);
            bool header = true;
            foreach (string line in File.ReadAllLines(logPath, Encoding.UTF8))
            {
                if (header)
                {
                    header = false;
                    continue;
                }
                var f = ParseCsvLine(line);
                if (f.Count < 5)
                {
                    continue;
                }

                string key = f[1] + "\u0001" + f[2] + "\u0001" + f[3];
                if (!totals.TryGetValue(key, out var t))
                {
                    t = new Totals { Artist = f[1], Title = f[2], Album = f[3], Last = f[0] };
                    totals[key] = t;
                }
                if (f[4] == "menu") t.Heard++;
                else t.Played++;
                if (string.CompareOrdinal(f[0], t.Last) > 0) t.Last = f[0];
            }

            var sb = new StringBuilder();
            sb.Append("artist,title,album,plays,played,heard,last_played\n");
            foreach (var t in totals.Values
                .OrderByDescending(x => x.Played + x.Heard)
                .ThenBy(x => x.Artist, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase))
            {
                sb.Append(Csv(t.Artist)).Append(',')
                    .Append(Csv(t.Title)).Append(',')
                    .Append(Csv(t.Album)).Append(',')
                    .Append(t.Played + t.Heard).Append(',')
                    .Append(t.Played).Append(',')
                    .Append(t.Heard).Append(',')
                    .Append(Csv(t.Last)).Append('\n');
            }

            string summaryPath = Path.Combine(dir, SUMMARY_FILE);
            string tmp = summaryPath + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            if (File.Exists(summaryPath))
            {
                File.Delete(summaryPath);
            }
            File.Move(tmp, summaryPath);
        }

        private static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return string.Empty;
            }
            try
            {
                s = RichTextUtils.StripRichTextTags(s);
            }
            catch
            {
                // keep the raw text
            }
            return s.Replace('\r', ' ').Replace('\n', ' ').Trim();
        }

        private static string Csv(string s)
        {
            s ??= string.Empty;
            if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
            {
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            }
            return s;
        }

        private static List<string> ParseCsvLine(string line)
        {
            var fields = new List<string>();
            var cur = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (quoted)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            cur.Append('"');
                            i++;
                        }
                        else
                        {
                            quoted = false;
                        }
                    }
                    else
                    {
                        cur.Append(c);
                    }
                }
                else if (c == '"')
                {
                    quoted = true;
                }
                else if (c == ',')
                {
                    fields.Add(cur.ToString());
                    cur.Clear();
                }
                else
                {
                    cur.Append(c);
                }
            }
            fields.Add(cur.ToString());
            return fields;
        }
    }
}
