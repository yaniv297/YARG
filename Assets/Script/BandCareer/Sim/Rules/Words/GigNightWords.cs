using System.Collections.Generic;

namespace BandCareer.Sim
{
    /// <summary>
    /// Picks the gig night feed's lines (GigNightWordTemplates). Pure and seeded by the state, the booking and the song,
    /// so the same night reads the same every time; <c>used</c> (tonight's lines so far, newest first) steers away from
    /// repeats.
    /// </summary>
    public static class GigNightWords
    {
        /// <summary>The line as a song starts.</summary>
        public static string Start(CareerState state, int bookingId, string songKey, bool first, bool played, IReadOnlyList<string> used)
        {
            var rng = Rng.For(state.Seed, "gignight", bookingId, songKey, "start");
            var pool = played ? GigNightWordTemplates.YourTurn : first ? GigNightWordTemplates.Opener : GigNightWordTemplates.Start;
            return WordVariety.Pick(pool, ref rng, used);
        }

        /// <summary>The line halfway through, by the crowd's band (null when nobody could tell).</summary>
        public static string During(CareerState state, int bookingId, string songKey, ReactionBand? band, IReadOnlyList<string> used)
        {
            var rng = Rng.For(state.Seed, "gignight", bookingId, songKey, "during");
            var pool = band is ReactionBand b ? GigNightWordTemplates.During[(int) b] : GigNightWordTemplates.DuringUnknown;
            return WordVariety.Pick(pool, ref rng, used);
        }

        /// <summary>The line as the song ends, or null when nobody could tell.</summary>
        public static string End(CareerState state, int bookingId, string songKey, ReactionBand? band, IReadOnlyList<string> used)
        {
            if (!(band is ReactionBand b)) return null;
            var rng = Rng.For(state.Seed, "gignight", bookingId, songKey, "end");
            return WordVariety.Pick(GigNightWordTemplates.End[(int) b], ref rng, used);
        }

        /// <summary>The line after the last song.</summary>
        public static string SetOver(CareerState state, int bookingId)
        {
            var rng = Rng.For(state.Seed, "gignight", bookingId, "over");
            return WordVariety.Pick(GigNightWordTemplates.SetOver, ref rng, null);
        }
    }
}
