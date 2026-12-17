using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>Where a band is on the night's bill.</summary>
    public enum Billing
    {
        /// <summary>First on of several bands: two or three songs.</summary>
        Opening,
        /// <summary>Before the main band: four or five songs.</summary>
        Support,
        /// <summary>The band's own show.</summary>
        Own,
    }

    public sealed partial class Career
    {
        /// <summary>
        /// How long the band plays at this booking. A special gig sets its own length. A new band works its way up a bill
        /// (Yaniv, 2026-12-17: "early shows... like 2 or 3 songs, maybe an opening slot, maybe a local band night"): first on for
        /// tiers.newBandGigs gigs, then support for tiers.supportGigs, then its own shows.
        /// </summary>
        public int SlotMinutes(CareerState state, Booking booking)
        {
            if (booking.Special != null && booking.Special.SetMinutes > 0) return booking.Special.SetMinutes;
            var venue = booking.VenueId != null ? World.City.Venue(booking.VenueId) : World.City.Places.FirstOrDefault(p => p.Id == booking.Special?.PlaceId);
            return venue == null ? 0 : Minutes(venue, BillingOf(state, booking));
        }

        /// <summary>The set length at a venue on a date, for a booking not made yet.</summary>
        public int SlotMinutes(CareerState state, VenueDef venue, GameDate date) => Minutes(venue, BillingOf(state, date));

        /// <summary>
        /// The length a set is held against when the crowd decides it was short. First on the bill, two songs are a set, so
        /// it's less than the slot there.
        /// </summary>
        public int ExpectedMinutes(CareerState state, Booking booking)
        {
            int slot = SlotMinutes(state, booking);
            return BillingOf(state, booking) == Billing.Opening ? System.Math.Min(slot, World.Tuning.Tiers.OpeningExpectedMinutes) : slot;
        }

        public Billing BillingOf(CareerState state, Booking booking) =>
            booking.Special != null ? Billing.Own : BillingFor(Before(state, booking.Date, booking.Id));

        /// <summary>The bill a booking made now for this date would be on.</summary>
        public Billing BillingOf(CareerState state, GameDate date) => BillingFor(Before(state, date, null));

        /// <summary>The other bands on that night, the main one last. Empty for the band's own show. Names only.</summary>
        public System.Collections.Generic.List<string> AlsoOn(CareerState state, string venueId, GameDate date, Billing billing) =>
            Letters.Bill(state.Seed, venueId, date, billing == Billing.Opening ? 2 : billing == Billing.Support ? 1 : 0);

        /// <summary>Gigs played, and booked before that one.</summary>
        private static int Before(CareerState state, GameDate date, int? bookingId) =>
            state.Gigs.Count + state.Bookings.Count(b => b.Status == BookingStatus.Booked && b.Id != bookingId
                && (b.Date < date || (b.Date == date && bookingId.HasValue && b.Id < bookingId.Value)));

        private Billing BillingFor(int before) => BillingFor(World, before);

        private static Billing BillingFor(World world, int before)
        {
            var t = world.Tuning.Tiers;
            return before < t.NewBandGigs ? Billing.Opening : before < t.NewBandGigs + t.SupportGigs ? Billing.Support : Billing.Own;
        }

        /// <summary>
        /// How many more people are in on a shared bill than come for the place alone: the other bands bring theirs.
        /// </summary>
        internal static double SharedBillCrowd(World world, CareerState state, string venueId, GameDate date)
        {
            var own = state.Bookings.FirstOrDefault(b => b.Status == BookingStatus.Booked && b.VenueId == venueId && b.Date == date);
            // Only the smallest places put several local bands on. A bigger one judges the band by its own draw.
            if (own?.Special != null || world.City.Venue(venueId)?.Tier > 1) return 1;
            var t = world.Tuning.Tiers;
            var billing = BillingFor(world, Before(state, date, own?.Id));
            return 1 + (billing == Billing.Opening ? t.OpeningBillCrowd : billing == Billing.Support ? t.SupportBillCrowd : 0);
        }

        private int Minutes(VenueDef venue, Billing billing)
        {
            int normal = World.SlotMinutes(venue);
            var t = World.Tuning.Tiers;
            return billing == Billing.Opening ? System.Math.Min(normal, t.NewBandSlotMinutes)
                : billing == Billing.Support ? System.Math.Min(normal, t.SupportSlotMinutes) : normal;
        }
    }
}
