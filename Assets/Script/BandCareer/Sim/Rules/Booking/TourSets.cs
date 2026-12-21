using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Tour setlists (S5, 2026-12-21): one main set for a whole tour, and every night starts from it. Songs marked to take turns
    /// that stand next to each other share one place in the set: each night plays the next of them, so two nights never sound
    /// quite the same and every one of them gets played. A night that's shorter than the set loses songs from the end, but
    /// keeps the closer.
    /// </summary>
    public static class TourSets
    {
        /// <summary>The places in the set, in order: each is one song, or the songs that take turns there.</summary>
        public static List<List<SlotPlan>> Places(IList<SlotPlan> set, ICollection<string> turns)
        {
            var places = new List<List<SlotPlan>>();
            bool lastTurns = false;
            foreach (var slot in set)
            {
                bool t = turns != null && turns.Contains(slot.SongKey);
                if (t && lastTurns) places[places.Count - 1].Add(slot);
                else places.Add(new List<SlotPlan> { slot });
                lastTurns = t;
            }

            return places;
        }

        /// <summary>One night's set: the next song in each shared place, cut to fit the night with the closer kept.</summary>
        public static List<SlotPlan> Night(IList<SlotPlan> set, ICollection<string> turns, int night, Func<string, double> seconds, double slotSeconds)
        {
            var result = Places(set, turns).Select(p => p[((night % p.Count) + p.Count) % p.Count]).Select(s => new SlotPlan { SongKey = s.SongKey, Mode = s.Mode }).ToList();
            while (result.Count > 1 && result.Sum(s => seconds(s.SongKey)) > slotSeconds) result.RemoveAt(result.Count - 2);
            return result;
        }

        /// <summary>The longest a night of this set can be: every fixed song, and the longest song of each shared place.</summary>
        public static double LongestNight(IList<SlotPlan> set, ICollection<string> turns, Func<string, double> seconds) =>
            Places(set, turns).Sum(p => p.Max(s => seconds(s.SongKey)));

        /// <summary>Which night of its tour a date is, counted from nought; nought for a date that isn't on a tour.</summary>
        public static int NightOf(CareerState state, Booking booking) =>
            booking.TourId == null ? 0 : state.Bookings.Count(b => b.TourId == booking.TourId && b.Status != BookingStatus.Cancelled && b.Date < booking.Date);
    }
}
