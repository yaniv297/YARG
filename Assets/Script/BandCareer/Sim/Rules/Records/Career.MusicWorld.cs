using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>One line of the national chart.</summary>
    public sealed class NationalChartEntry
    {
        public int Place;
        public int? LastPlace;
        public int Listens, Weeks;
        public string ArtistKey, ArtistName, Title;
        /// <summary>The band's own record, if it ever gets this far.</summary>
        public int? RecordingId;
    }

    public sealed partial class Career
    {
        public const int NationalChartLength = 40;
        private const int ChartWeeks = 40, NewsKept = 200;
        private const double ActiveArtists = 240;
        private const double ReleaseChance = 1 / 18.0, BreakChance = 0.0015, ComebackChance = 0.002, SplitChance = 0.00015, ScandalChance = 0.0004;

        /// <summary>
        /// Monday in the music world: real artists put out real songs (never one in the library), some take a break or come
        /// back, the odd one splits up or gets into trouble, and the news says who's number one. The band is not pushed in: its
        /// songs are on the national chart only if their listens put them there. Every draw has its own stream.
        /// </summary>
        internal void MusicWorldWeek(CareerState s)
        {
            if (World.RealArtists.Count == 0) return;
            var w = s.MusicWorld ??= new MusicWorldState();
            int week = s.Today.Day / 7;
            if (w.Artists.Count == 0) Begin(s, w);

            foreach (var a in World.RealArtists.OrderBy(a => a.Key, StringComparer.Ordinal))
            {
                if (!w.Artists.TryGetValue(a.Key, out var me) || me.SplitUp) continue;
                var rng = Rng.For(s.Seed, "world-artist", a.Key, week);
                if (!me.Active)
                {
                    if (rng.Chance(ComebackChance))
                    {
                        me.Active = true;
                        me.Heat = Math.Min(1, me.Heat + 0.15);
                        News(w, s, WorldNewsKinds.Comeback, a.Key);
                    }

                    continue;
                }

                me.Heat = Math.Max(0.02, Math.Min(1, me.Heat + rng.Signed(0.01) + (a.Stature / 5.0 * 0.7 - me.Heat) * 0.004));
                double roll = rng.NextDouble();
                if (roll < SplitChance)
                {
                    me.Active = false;
                    me.SplitUp = true;
                    News(w, s, WorldNewsKinds.Split, a.Key);
                    continue;
                }

                if (roll < SplitChance + BreakChance)
                {
                    me.Active = false;
                    News(w, s, WorldNewsKinds.Break, a.Key);
                    continue;
                }

                if (roll < SplitChance + BreakChance + ScandalChance)
                {
                    me.Heat = Math.Max(0.02, me.Heat - 0.15);
                    News(w, s, WorldNewsKinds.Scandal, a.Key);
                }

                if (rng.Chance(ReleaseChance) && NextSong(s.Today, w, a, rng) is string title)
                {
                    // A song's real fame counts for nothing: how it does is the artist's heat and luck in this save.
                    double luck = Math.Exp(0.8 * (rng.NextDouble() + rng.NextDouble() + rng.NextDouble() - 1.5) * 2);
                    int peak = (int) Math.Round(3000 * Math.Pow(10, me.Heat * 2.5) * luck);
                    w.Releases.Add(new WorldRelease { Id = w.NextId++, ArtistKey = a.Key, Title = title, Out = s.Today, Peak = peak });
                    if (me.Heat > 0.55 || luck > 2.2) News(w, s, WorldNewsKinds.Single, a.Key, title);
                }
            }

            // A song doing far better than its artist usually does is news in its second week, and warms them up.
            foreach (var r in w.Releases.Where(r => s.Today.DaysSince(r.Out) == 7))
            {
                var me = w.Artists[r.ArtistKey];
                if (r.Peak < 2.5 * 3000 * Math.Pow(10, me.Heat * 2.5)) continue;
                me.Heat = Math.Min(1, me.Heat + 0.06);
                News(w, s, WorldNewsKinds.Hit, r.ArtistKey, r.Title);
            }

            var top = NationalChart(s).FirstOrDefault();
            if (top != null && top.LastPlace != 1) News(w, s, WorldNewsKinds.NumberOne, top.ArtistKey, top.Title);
            if (w.News.Count > NewsKept) w.News.RemoveRange(0, w.News.Count - NewsKept);
        }

        /// <summary>The first Monday: who's about. Bigger artists are a little more likely to be, and everyone starts near their real stature.</summary>
        private void Begin(CareerState s, MusicWorldState w)
        {
            // About this many are about at once, however long the list of artists grows.
            double scale = Math.Min(1, ActiveArtists / World.RealArtists.Sum(a => 0.4 + 0.2 * Math.Max(1, Math.Min(5, a.Stature)) / 5.0));
            foreach (var a in World.RealArtists.OrderBy(a => a.Key, StringComparer.Ordinal))
            {
                var rng = Rng.For(s.Seed, "world-begin", a.Key);
                double size = Math.Max(1, Math.Min(5, a.Stature)) / 5.0;
                w.Artists[a.Key] = new WorldArtist
                {
                    Active = rng.Chance((0.4 + 0.2 * size) * scale),
                    Heat = Math.Max(0.02, Math.Min(1, size * 0.75 + rng.Signed(0.15))),
                };
            }

            // Christmas classics: every Christmas song of an artist who's about is already out, and comes back each December.
            foreach (var song in World.WorldSongs.Where(x => IsChristmas(x.Title) && w.Artists.TryGetValue(x.ArtistKey, out var a) && a.Active)
                         .OrderBy(x => x.ArtistKey, StringComparer.Ordinal).ThenBy(x => x.Title, StringComparer.Ordinal))
            {
                var rng = Rng.For(s.Seed, "world-christmas", song.ArtistKey, song.Title);
                double luck = Math.Exp(0.8 * (rng.NextDouble() + rng.NextDouble() + rng.NextDouble() - 1.5) * 2);
                w.Releases.Add(new WorldRelease
                {
                    Id = w.NextId++, ArtistKey = song.ArtistKey, Title = song.Title, Out = s.Today.AddDays(-400),
                    Peak = (int) Math.Round(2 * 3000 * Math.Pow(10, w.Artists[song.ArtistKey].Heat * 2.5) * luck),
                });
            }

            // A world already going: songs from the last few months, so the first chart isn't empty.
            for (int back = ChartWeeks; back >= 1; back--)
            {
                foreach (var a in World.RealArtists.OrderBy(a => a.Key, StringComparer.Ordinal))
                {
                    var me = w.Artists[a.Key];
                    var rng = Rng.For(s.Seed, "world-before", a.Key, back);
                    if (!me.Active || !rng.Chance(ReleaseChance) || !(NextSong(s.Today.AddDays(-7 * back), w, a, rng) is string title)) continue;
                    double luck = Math.Exp(0.8 * (rng.NextDouble() + rng.NextDouble() + rng.NextDouble() - 1.5) * 2);
                    w.Releases.Add(new WorldRelease
                    {
                        Id = w.NextId++, ArtistKey = a.Key, Title = title, Out = s.Today.AddDays(-7 * back),
                        Peak = (int) Math.Round(3000 * Math.Pow(10, me.Heat * 2.5) * luck),
                    });
                }
            }
        }

        /// <summary>One of their songs not out yet in this save and not in the library, or null. Christmas songs come out in November and December only.</summary>
        private string NextSong(GameDate day, MusicWorldState w, RealArtistDef a, Rng rng)
        {
            bool season = day.Calendar.Month >= 11;
            var theirs = World.WorldSongs.Where(x => x.ArtistKey == a.Key && (season || !IsChristmas(x.Title))
                                                     && !w.Releases.Any(r => r.ArtistKey == a.Key && r.Title == x.Title)).ToList();
            return theirs.Count == 0 ? null : theirs[rng.Int(0, theirs.Count)].Title;
        }

        private static void News(MusicWorldState w, CareerState s, string kind, string artist, string title = null) =>
            w.News.Add(new WorldNews { Id = w.NextId++, Day = s.Today, Kind = kind, ArtistKey = artist, Title = title });

        private static readonly string[] ChristmasWords = { "christmas", "xmas", "santa", "sleigh", "mistletoe", "jingle", "rudolph", "reindeer", "noel", "yule" };

        public static bool IsChristmas(string title)
        {
            string t = (title ?? "").ToLowerInvariant();
            return ChristmasWords.Any(t.Contains);
        }

        /// <summary>
        /// A Christmas song is only played in December, more each week up to Christmas, and comes back every year, bigger
        /// for having been a hit before. Nobody plays it the rest of the year.
        /// </summary>
        private static int ChristmasListens(WorldRelease r, GameDate weekStart)
        {
            var c = weekStart.Calendar;
            if (weekStart < r.Out || c.Month != 12 || c.Day > 28) return 0;
            int years = c.Year - r.Out.Calendar.Year;
            return (int) Math.Round(r.Peak * (0.35 + 0.65 * c.Day / 28.0) * (years == 0 ? 1 : 0.6 + 0.1 * Math.Min(years, 6)));
        }

        /// <summary>A release's listens in the week starting <paramref name="weekStart"/>: up in its first week, best in its second, then fading.</summary>
        private static int ListensIn(WorldRelease r, GameDate weekStart)
        {
            if (IsChristmas(r.Title)) return ChristmasListens(r, weekStart);
            int age = weekStart.DaysSince(r.Out) / 7;
            if (weekStart < r.Out || age > ChartWeeks) return 0;
            double run = age == 0 ? 0.7 : Math.Pow(0.83, age - 1) + 0.01;
            return (int) Math.Round(r.Peak * run);
        }

        /// <summary>The national chart: this week's most played songs anywhere, real artists' and, only on merit, the band's.</summary>
        public List<NationalChartEntry> NationalChart(CareerState s)
        {
            var now = NationalWeek(s, 0);
            var before = NationalWeek(s, 1);
            for (int i = 0; i < now.Count; i++)
            {
                now[i].Place = i + 1;
                int was = before.FindIndex(b => b.ArtistKey == now[i].ArtistKey && b.Title == now[i].Title && b.RecordingId == now[i].RecordingId);
                if (was >= 0) now[i].LastPlace = was + 1;
            }

            return now;
        }

        private List<NationalChartEntry> NationalWeek(CareerState s, int back)
        {
            var w = s.MusicWorld;
            var all = new List<NationalChartEntry>();
            if (w == null) return all;
            var start = s.Today.AddDays(-7 * back);
            foreach (var r in w.Releases)
            {
                int listens = ListensIn(r, start);
                if (listens <= 0) continue;
                all.Add(new NationalChartEntry
                {
                    ArtistKey = r.ArtistKey, ArtistName = World.RealArtist(r.ArtistKey)?.Name ?? r.ArtistKey, Title = r.Title, Listens = listens,
                    Weeks = start.DaysSince(r.Out) / 7 + 1,
                });
            }

            foreach (var rec in s.Recordings.Where(r => r.WeeklyListens.Count > back))
            {
                int listens = rec.WeeklyListens[rec.WeeklyListens.Count - 1 - back];
                if (listens > 0 && s.Repertoire.TryGetValue(rec.SongKey, out var entry))
                    all.Add(new NationalChartEntry { RecordingId = rec.Id, ArtistName = s.BandName, Title = entry.Song.Title, Listens = listens });
            }

            return all.OrderByDescending(e => e.Listens).ThenBy(e => e.Title, StringComparer.Ordinal).Take(NationalChartLength).ToList();
        }
    }
}
