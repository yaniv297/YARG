using System.Linq;

namespace BandCareer.Sim
{
    public sealed partial class Career
    {
        /// <summary>
        /// How long the band plays at this booking. A special gig sets its own length. A new band's first gigs are
        /// short opening sets: tiers.newBandSlotMinutes for its first tiers.newBandGigs gigs (Yaniv, 2026-12-17).
        /// </summary>
        public int SlotMinutes(CareerState state, Booking booking)
        {
            if (booking.Special != null && booking.Special.SetMinutes > 0) return booking.Special.SetMinutes;
            var venue = booking.VenueId != null ? World.City.Venue(booking.VenueId) : World.City.Places.FirstOrDefault(p => p.Id == booking.Special?.PlaceId);
            return venue == null ? 0 : SlotMinutes(state, venue, booking.Date, booking.Id);
        }

        /// <summary>
        /// The set length at a venue on a date, for a booking not made yet. Counts the gigs played and the gigs booked
        /// before that date: the first tiers.newBandGigs of them are short.
        /// </summary>
        public int SlotMinutes(CareerState state, VenueDef venue, GameDate date) => SlotMinutes(state, venue, date, null);

        private int SlotMinutes(CareerState state, VenueDef venue, GameDate date, int? bookingId)
        {
            int normal = World.SlotMinutes(venue);
            var t = World.Tuning.Tiers;
            if (t.NewBandGigs <= 0) return normal;
            int before = state.Gigs.Count + state.Bookings.Count(b => b.Status == BookingStatus.Booked && b.Id != bookingId
                && (b.Date < date || (b.Date == date && bookingId.HasValue && b.Id < bookingId.Value)));
            return before < t.NewBandGigs ? System.Math.Min(normal, t.NewBandSlotMinutes) : normal;
        }
    }
}
