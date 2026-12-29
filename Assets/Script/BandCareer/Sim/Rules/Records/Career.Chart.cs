using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>One line of the local chart.</summary>
    public sealed class ChartEntry
    {
        public int Place;
        /// <summary>Where it was a week before, or null when it wasn't on the chart.</summary>
        public int? LastPlace;
        public int Listens;
        /// <summary>The band's own record, or null for another band's song.</summary>
        public int? RecordingId;
        /// <summary>Another band's song: whose, and which of theirs (the words are the game's).</summary>
        public string BandKey, BandName;
        public int Song;
    }

    public sealed partial class Career
    {
        /// <summary>
        /// The local chart (Yaniv, 2026-12-20): this week's listens, the band's songs against the other local bands'. The
        /// others' numbers follow from the save's seed, the week and their size, so nothing about them is stored.
        /// </summary>
        public const int ChartLength = 20, RivalSongs = 4;
        private const int ChartCycle = 52, BiggestRival = 5;

        public List<ChartEntry> LocalChart(CareerState s)
        {
            int week = s.Today.Day / 7;
            var before = Ranked(s, week - 1, 1).Take(ChartLength).ToList();
            var now = Ranked(s, week, 0).Take(ChartLength).ToList();
            for (int i = 0; i < now.Count; i++)
            {
                var e = now[i];
                e.Place = i + 1;
                int was = before.FindIndex(b => b.RecordingId == e.RecordingId && b.BandKey == e.BandKey && b.Song == e.Song);
                if (was >= 0) e.LastPlace = was + 1;
            }

            return now;
        }

        /// <summary><paramref name="back"/> is how many counts before the latest to take for the band's own songs.</summary>
        private IEnumerable<ChartEntry> Ranked(CareerState s, int week, int back)
        {
            var all = new List<ChartEntry>();
            foreach (var rec in s.Recordings.Where(r => r.WeeklyListens.Count > back))
            {
                int listens = rec.WeeklyListens[rec.WeeklyListens.Count - 1 - back];
                if (listens > 0) all.Add(new ChartEntry { RecordingId = rec.Id, Listens = listens });
            }

            foreach (var band in s.Cast.Where(c => c != null && c.Role == "fellowBand" && c.Key != null))
                for (int i = 0; i < RivalSongs; i++)
                    all.Add(new ChartEntry { BandKey = band.Key, BandName = band.Name, Song = i, Listens = RivalListens(s.Seed, band, i, week) });

            return all.OrderByDescending(e => e.Listens).ThenBy(e => e.BandKey ?? "", StringComparer.Ordinal).ThenBy(e => e.Song);
        }

        /// <summary>A song of theirs peaks in its second week, settles into the band's back catalogue, and has another run a year on.</summary>
        private static int RivalListens(ulong seed, CastMember band, int song, int week)
        {
            var rng = Rng.For(seed, "rival-song", band.Id, song);
            int out_ = song * (ChartCycle / RivalSongs) + rng.Int(0, ChartCycle);
            double luck = 0.4 + 2.0 * rng.NextDouble() * rng.NextDouble();
            int age = ((week - out_) % ChartCycle + ChartCycle) % ChartCycle;
            // 12-21: a working band's songs keep being played (a back catalogue, not a trickle), and a well-known local act's
            // new song does tens of thousands a week; the band has to earn the top of the town (was 120 a size step and a 0.06 tail).
            double run = age == 0 ? 0.6 : Math.Pow(0.88, age - 1) + 0.15;
            double size = 300 * Math.Pow(3.7, Math.Max(1, band.Size) - 1);
            double wobble = 1 + Rng.For(seed, "rival-week", band.Id * RivalSongs + song, week).Signed(0.15);
            return (int) Math.Round(size * luck * run * wobble);
        }

        /// <summary>
        /// Monday: now and then another band gets bigger or smaller, and the band hears when one of its own songs gets high
        /// up the chart.
        /// </summary>
        internal void ChartWeek(CareerState s)
        {
            int week = s.Today.Day / 7;
            foreach (var band in s.Cast.Where(c => c != null && c.Role == "fellowBand"))
            {
                double roll = Rng.For(s.Seed, "rivals", band.Id, week).NextDouble();
                int step = roll < 0.012 && band.Size < BiggestRival ? 1 : roll > 0.992 && band.Size > 1 ? -1 : 0;
                if (step == 0) continue;
                band.Size += step;
                // 12-29: news of another band, not one of the band's own milestones (the big-news screen gave it a gold disc).
                Post(s, "scene", band.Name + (step > 0 ? " are on the up" : " are having a thin time"),
                    step > 0 ? "They're drawing bigger crowds than they used to." : "Their crowds aren't what they were.",
                    id: -(8000000 + week * 100 + band.Id % 100));
            }

            var chart = LocalChart(s);
            var best = chart.FirstOrDefault(e => e.RecordingId.HasValue);
            if (best == null || best.Place > 10 || !(s.Recordings.FirstOrDefault(r => r.Id == best.RecordingId) is Recording rec)
                || !s.Repertoire.TryGetValue(rec.SongKey, out var entry)) return;
            bool top = best.Place == 1 && best.LastPlace != 1;
            bool entered = !chart.Any(e => e.RecordingId.HasValue && e.LastPlace <= 10);
            if (!top && !entered) return;
            Post(s, "release", top ? entry.Song.Title + " is top of the local chart" : entry.Song.Title + " is on the local chart",
                top ? "Nobody round here is being played more this week." : "Number " + best.Place + " this week. The chart is under Records.",
                recordingId: rec.Id, id: -(7000000 + week));
        }
    }
}
