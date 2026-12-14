using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// A song's developed ability: the mean of the best N of its last M counted manual results (S1-rules 4.2).
    /// Early learning attempts drop out of the window; one bad night doesn't drag it down.
    /// </summary>
    public static class Ability
    {
        /// <summary>0..1, or null when the song has never been played for real.</summary>
        public static double? Of(RepertoireEntry entry, SimulatedTuning t)
        {
            if (entry.Recent.Count == 0) return null;
            var window = entry.Recent.Skip(Math.Max(0, entry.Recent.Count - t.AbilityWindow)).ToList();
            return window.Select(r => r.Percent).OrderByDescending(p => p).Take(t.AbilityBestOf).Average();
        }

        public static int FullCombosInWindow(RepertoireEntry entry, SimulatedTuning t) =>
            entry.Recent.Skip(Math.Max(0, entry.Recent.Count - t.AbilityWindow)).Count(r => r.FullCombo);
    }
}
