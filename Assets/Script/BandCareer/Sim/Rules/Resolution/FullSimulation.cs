using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// When a whole gig may be simulated (Yaniv, 19 Dec 2026: mastery should buy freedom, not just fewer songs to play).
    /// Judged on the planned set, not the repertoire, so a new song saved for an album never takes it away:
    /// the band has played at least MinGigs gigs; every song of the set is mastered and has been played live; at least
    /// SeasonedShare of the set's running time is songs played for real (gig, rehearsal or studio) SeasonedPlays times or more;
    /// and fewer than MaxInARow whole gigs have been simulated in a row. A simulated gig earns exactly what a played one would.
    /// </summary>
    public static class FullSimulation
    {
        public sealed class Result
        {
            public int Gigs, GigsNeeded;
            public int SetSongs, SetReady;
            public double Seasoned, SeasonedNeeded;
            public int InARow, MaxInARow;

            public bool GigsOk => Gigs >= GigsNeeded;
            public bool SetOk => SetSongs > 0 && SetReady == SetSongs;
            public bool SeasonedOk => Seasoned >= SeasonedNeeded - 1e-9;
            public bool InARowOk => MaxInARow <= 0 || InARow < MaxInARow; // 0 = no limit
            /// <summary>The band has earned it (the streak limit aside).</summary>
            public bool Earned => GigsOk && SetOk && SeasonedOk;
            /// <summary>Every song of the set may be simulated and none has to be played.</summary>
            public bool Available => Earned && InARowOk;
        }

        public static Result Check(Tuning tuning, CareerState state, IEnumerable<string> songKeys)
        {
            var t = tuning.Resolution.FullSimulation;
            var keys = songKeys?.Distinct().ToList() ?? new List<string>();
            var r = new Result
            {
                Gigs = state.Gigs.Count, GigsNeeded = t.MinGigs, SeasonedNeeded = t.SeasonedShare,
                InARow = state.SimulatedInARow, MaxInARow = t.MaxInARow, SetSongs = keys.Count,
            };
            double total = 0, seasoned = 0;
            foreach (string key in keys)
            {
                if (!state.Repertoire.TryGetValue(key, out var entry)) continue;
                if (RepertoireRules.IsEligible(entry, tuning)) r.SetReady++;
                double seconds = entry.Song.LengthSeconds > 0 ? entry.Song.LengthSeconds : 240.0;
                total += seconds;
                if (entry.TimesPlayed >= t.SeasonedPlays) seasoned += seconds;
            }

            r.Seasoned = total <= 0 ? 0 : seasoned / total;
            return r;
        }
    }
}
