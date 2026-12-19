using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>The other band's night on a shared bill: who they are, who they bring, and how their set goes.</summary>
    public sealed class GuestSet
    {
        public string Name, Scene;
        /// <summary>True when they play before the band does.</summary>
        public bool Opens;
        /// <summary>Their people, who are in the room for them.</summary>
        public int Fans;
        /// <summary>How their set went, 0..1.</summary>
        public double Reaction;
        /// <summary>After the gig: how many of their people the band won over.</summary>
        public int Won;
        public string Words => Reaction >= 0.55 ? "smashed it" : Reaction >= 0.35 ? "went down well" : "fell a bit flat";
    }

    public sealed partial class Career
    {
        /// <summary>The other band on this booking, or null. The same booking always tells the same set.</summary>
        public GuestSet GuestSetOf(CareerState state, Booking booking) => GuestSetOf(World, state, booking);

        /// <summary>
        /// What the two bands are doing. Bookings from before this was kept are told by their turnout factor, which is
        /// what stood in for the other band's people then.
        /// </summary>
        internal static BandAsk WithOf(Booking booking) => booking.With ??
            (booking.Turnout >= 1.3 ? BandAsk.Support : booking.Turnout >= 1.2 ? BandAsk.CoHeadline : BandAsk.Invite);

        /// <summary>The part of an old shared booking's turnout factor that the other band's people now stand for. 1 otherwise.</summary>
        internal static double OldGuestTurnout(Booking booking) => booking.Guest == null || booking.With != null ? 1
            : WithOf(booking) == BandAsk.Support ? 1.35 : WithOf(booking) == BandAsk.CoHeadline ? 1.25 : 1.1;

        internal static GuestSet GuestSetOf(World world, CareerState state, Booking booking)
        {
            if (booking?.Guest == null) return null;
            var band = state.Cast.FirstOrDefault(c => c != null && c.Role == "fellowBand" && c.Name == booking.Guest);
            var venue = world.City.Venues.FirstOrDefault(v => v.Id == booking.VenueId);
            if (band == null || venue == null) return null;
            var with = WithOf(booking);
            double share = with == BandAsk.Support ? 0.35 : with == BandAsk.CoHeadline ? 0.25 : 0.12;
            return new GuestSet
            {
                Name = band.Name,
                Scene = band.Scene,
                Opens = with != BandAsk.Support,
                Fans = (int) Math.Round(world.Regulars(venue) * share),
                Reaction = 0.15 + 0.6 * Rng.For(state.Seed, "guestset", booking.Id).NextDouble(),
            };
        }
    }
}
