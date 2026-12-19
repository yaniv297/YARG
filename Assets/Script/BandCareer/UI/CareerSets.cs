using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace BandCareer.Game.UI
{
    /// <summary>The sets being put together for booked gigs. CareerPlans keeps them; a played set is in the save.</summary>
    public static class CareerSets
    {
        /// <summary>The set for a gig, to be changed in place. Empty until something's been added.</summary>
        public static List<SlotPlan> For(Booking booking) => CareerPlans.Set(booking.Id);

        /// <summary>The set from the band's last gig, as far as it fits, or null before the first one.</summary>
        public static List<SlotPlan> FromLastGig(double seconds)
        {
            var gig = CareerApp.State.Gigs.LastOrDefault();
            return gig == null ? null : From(gig, seconds);
        }

        /// <summary>The sets the band has played, latest first. One that was played again only counts the last time.</summary>
        public static IEnumerable<GigRecord> Earlier()
        {
            var seen = new HashSet<string>();
            return Enumerable.Reverse(CareerApp.State.Gigs).Where(g => g.SongKeys.Count > 0 && seen.Add(string.Join("|", g.SongKeys)));
        }

        /// <summary>The set from a gig, as far as it fits.</summary>
        public static List<SlotPlan> From(GigRecord gig, double seconds)
        {
            var state = CareerApp.State;
            var set = new List<SlotPlan>();
            for (int i = 0; i < gig.SongKeys.Count; i++)
            {
                if (!state.Repertoire.TryGetValue(gig.SongKeys[i], out var entry)) continue;
                seconds -= entry.Song.LengthSeconds;
                if (seconds < 0) break;
                bool simulated = i < gig.Outcomes.Count && gig.Outcomes[i] == SlotOutcome.Simulated;
                set.Add(new SlotPlan { SongKey = gig.SongKeys[i], Mode = simulated ? SlotMode.Sim : SlotMode.Play });
            }

            return set;
        }

        public static double Seconds(IEnumerable<SlotPlan> set) => set.Sum(s => CareerApp.State.Repertoire[s.SongKey].Song.LengthSeconds);

        /// <summary>How many songs of this set have to be played for real tonight (none, once the band has earned a whole-gig simulation).</summary>
        public static int MustPlay(IEnumerable<string> songKeys, bool releaseShow = false) =>
            global::BandCareer.Sim.Career.ManualSlotsNeeded(CareerApp.World.Tuning, CareerApp.State, songKeys, releaseShow);
    }
}
