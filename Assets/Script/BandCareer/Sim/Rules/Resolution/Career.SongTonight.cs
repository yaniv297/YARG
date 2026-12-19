using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>How tonight's crowd took one song, in words, before the gig is worked out.</summary>
    public sealed class SongTonight
    {
        public string SongKey;
        public SlotOutcome Outcome;
        public ReactionBand Band;
        /// <summary>The reaction itself, never shown: the gig night's vibe follows it as the gig's momentum does (SetOrder).</summary>
        public double Reaction;
        /// <summary>Follows the song's title, lower case: "went down a storm".</summary>
        public string Words;
        /// <summary>Most of the band's fans know it and it isn't going badly: the vibe doesn't drop for it.</summary>
        public bool FansKnow;
    }

    public sealed partial class Career
    {
        /// <summary>
        /// How the crowd at today's gig took a song just played for real, worked out exactly as PlayGig will: the same crowd
        /// (from the state before the gig), the same performance and the same reaction. Pure: it changes nothing, and the
        /// gig's result is whatever PlayGig makes of it later. Null when it can't be told (no gig booked for today at a
        /// venue, the song isn't in the repertoire, or it never started).
        /// </summary>
        private static bool FansKnow(CareerState state, string songKey, double reaction)
        {
            if (reaction < 0.25 || !state.Reputation.TryGetValue(songKey, out var rep)) return false;
            double fans = state.Fans.Values.Sum(f => (double) f.Total);
            return fans > 0 && rep.Scenes.Values.Sum(m => m.Known) >= fans / 2;
        }

        public SongTonight HowItWentDown(CareerState state, int bookingId, RawSlotResult raw, bool closer = false)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (raw == null || raw.SongKey == null || !state.Repertoire.TryGetValue(raw.SongKey, out var entry)) return null;
            var booking = state.Bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking == null || booking.Status != BookingStatus.Booked || booking.Date != state.Today || booking.VenueId == null) return null;
            var venue = World.City.Venues.FirstOrDefault(v => v.Id == booking.VenueId);
            if (venue == null) return null;

            var perf = new SongPerformance
            {
                SongKey = raw.SongKey,
                Outcome = PerformanceRules.Classify(raw),
                Percent = raw.BestHumanPercent,
                FullCombo = raw.BestHumanFullCombo,
                GoldStars = raw.BestHumanGoldStars,
            };
            if (perf.Outcome == SlotOutcome.NotReached) return null;

            var crowd = Attendance.Compute(World, state, venue, state.Today, false);
            var reaction = Reception.React(World, state, crowd, perf, SongMinutes(entry), closer);
            return new SongTonight
            {
                SongKey = raw.SongKey,
                FansKnow = OnTheNewRecord(state, booking, raw.SongKey) && reaction.Reaction >= 0 || FansKnow(state, raw.SongKey, reaction.Reaction),
                Outcome = perf.Outcome,
                Reaction = reaction.Reaction,
                Band = Words.ReactionBandOf(Tuning.Words, reaction.Reaction),
                // The gig's record takes the next id when it's worked out, so the report usually picks the same words.
                Words = Words.SongCrowd(state, state.NextId, perf, reaction.Reaction, World),
            };
        }
    }
}
