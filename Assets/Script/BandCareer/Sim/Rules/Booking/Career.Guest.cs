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
        public string Words => Reaction >= 0.55 ? "had the room" : Reaction >= 0.35 ? "went down well" : "had a quiet one";
    }

    public sealed partial class Career
    {
        /// <summary>The other band on this booking, or null. The same booking always tells the same set.</summary>
        public GuestSet GuestSetOf(CareerState state, Booking booking) => GuestSetOf(World, state, booking);

        internal static GuestSet GuestSetOf(World world, CareerState state, Booking booking)
        {
            if (booking?.Guest == null) return null;
            var band = state.Cast.FirstOrDefault(c => c != null && c.Role == "fellowBand" && c.Name == booking.Guest);
            var venue = world.City.Venues.FirstOrDefault(v => v.Id == booking.VenueId);
            if (band == null || venue == null) return null;
            // Bookings from before shared bills played out carry no With: their turnout factor already counts their people.
            double share = booking.With == BandAsk.Support ? 0.35 : booking.With == BandAsk.CoHeadline ? 0.25 : booking.With == BandAsk.Invite ? 0.12 : 0;
            return new GuestSet
            {
                Name = band.Name,
                Scene = band.Scene,
                Opens = booking.With != BandAsk.Support,
                Fans = (int) Math.Round(world.Regulars(venue) * share),
                Reaction = 0.15 + 0.6 * Rng.For(state.Seed, "guestset", booking.Id).NextDouble(),
            };
        }
    }
}
