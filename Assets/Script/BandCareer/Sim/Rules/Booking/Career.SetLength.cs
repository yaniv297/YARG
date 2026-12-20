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
            if (booking.Supporting != null) return SupportTourMinutes; // the road: opening for a bigger act
            if (booking.Festival != null) return booking.Headline ? HeadlineMinutes(state) : FestivalMinutes(World.City.Find(booking.VenueId)?.StageKind);
            var venue = booking.VenueId != null ? World.City.Venue(booking.VenueId) : World.City.Places.FirstOrDefault(p => p.Id == booking.Special?.PlaceId);
            if (venue == null) return 0;
            // A release show is the band's own night, and longer than usual.
            if (booking.ReleaseShowFor.HasValue) return (int) System.Math.Round(World.SlotMinutes(venue) * ReleaseShowLength / 5) * 5;
            int slot = Minutes(state, venue, BillingOf(state, booking));
            // The band asked for a shorter set when it booked: that is the slot now, and what the crowd holds it to.
            return booking.SetMinutes.HasValue && booking.SetMinutes.Value > 0 ? System.Math.Min(slot, booking.SetMinutes.Value) : slot;
        }

        /// <summary>
        /// The set lengths the band can ask for in a slot: every ten minutes from ten, then the full slot (a fifteen-minute
        /// slot offers ten and fifteen). The last is the full slot.
        /// </summary>
        public static System.Collections.Generic.List<int> SetLengths(int slotMinutes)
        {
            var result = new System.Collections.Generic.List<int>();
            for (int m = 10; m < slotMinutes; m += 10) result.Add(m);
            if (slotMinutes > 0) result.Add(slotMinutes);
            return result;
        }

        /// <summary>The set length at a venue on a date, for a booking not made yet.</summary>
        public int SlotMinutes(CareerState state, VenueDef venue, GameDate date) => Minutes(state, venue, BillingOf(state, date));

        /// <summary>
        /// The length a set is held against when the crowd decides it was short. First on the bill, two songs are a set, so
        /// it's less than the slot there.
        /// </summary>
        public int ExpectedMinutes(CareerState state, Booking booking)
        {
            int slot = SlotMinutes(state, booking);
            var billing = BillingOf(state, booking);
            if (billing == Billing.Opening) slot = System.Math.Min(slot, World.Tuning.Tiers.OpeningExpectedMinutes);
            if (billing == Billing.Own) return slot;
            // Nobody on early in the night expects more than a share of what the band knows: one song from a handful, more as it grows.
            var t = World.Tuning.Tiers;
            int songs = System.Math.Max(1, (int) System.Math.Floor(state.Repertoire.Count * t.RepertoireShare));
            return System.Math.Min(slot, songs * t.MinutesPerSong);
        }

        public Billing BillingOf(CareerState state, Booking booking) =>
            booking.Headline ? Billing.Own : booking.Supporting != null || booking.Festival != null ? Billing.Support : booking.Special != null || booking.ReleaseShowFor.HasValue ? Billing.Own : BillingFor(Before(state, booking.Date, booking.Id));

        /// <summary>The bill a booking made now for this date would be on.</summary>
        public Billing BillingOf(CareerState state, GameDate date) => BillingFor(Before(state, date, null));

        /// <summary>The other bands on that night, the main one last. Empty for the band's own show. Names only.</summary>
        public System.Collections.Generic.List<string> AlsoOn(CareerState state, string venueId, GameDate date, Billing billing)
        {
            // The road: on a support date the act whose tour it is plays last.
            var touring = state.Bookings.FirstOrDefault(b => b.Status != BookingStatus.Cancelled && b.VenueId == venueId && b.Date == date && b.Supporting != null);
            if (touring != null) return new System.Collections.Generic.List<string> { ActName(touring.Supporting) };
            // A festival: the rest of the stage that day, top of the bill last.
            var fest = state.Bookings.FirstOrDefault(b => b.Status != BookingStatus.Cancelled && b.VenueId == venueId && b.Date == date && b.Festival != null);
            if (fest != null)
            {
                var day = Poster(state, fest.Festival, date.Calendar.Year).Days.FirstOrDefault(d => d.Date == date);
                var stage = day?.Stages.FirstOrDefault(s => venueId == "fest-" + fest.Festival + "-" + s.StageId);
                if (stage != null) return stage.Acts.Where((a, i) => i != stage.Band && !string.IsNullOrEmpty(a)).Reverse().ToList();
            }

            var bill = Letters.Bill(state.Seed, venueId, date, billing == Billing.Opening ? 2 : billing == Billing.Support ? 1 : 0);
            // S4 world part 1: a local band that invited the band to play is on that night's bill, as the main band when the band
            // opens or supports, before it when the band is the main one.
            var host = HostBand(state, venueId, date);
            if (host == null) return bill;
            if (billing == Billing.Own) return new System.Collections.Generic.List<string> { host };
            bill[bill.Count - 1] = host;
            return bill;
        }

        /// <summary>The name of the local band whose invitation the booked gig there that night came from, or null.</summary>
        private static string HostBand(CareerState state, string venueId, GameDate date)
        {
            if (state.Offers.Count == 0) return null;
            var b = state.Bookings.FirstOrDefault(x => x.Status != BookingStatus.Cancelled && x.VenueId == venueId && x.Date == date);
            var o = b == null ? null : state.Offers.FirstOrDefault(x => x != null && x.BookingId == b.Id);
            var p = o?.PersonId == null ? null : state.Cast.FirstOrDefault(c => c != null && c.Id == o.PersonId.Value);
            return p != null && p.Role == "fellowBand" ? p.Name : null;
        }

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

        private int Minutes(CareerState state, VenueDef venue, Billing billing)
        {
            int normal = World.SlotMinutes(venue);
            var t = World.Tuning.Tiers;
            int cap = billing == Billing.Opening ? t.NewBandSlotMinutes : billing == Billing.Support ? t.SupportSlotMinutes : normal;
            // A band that has its songs down can have a longer go, up to the venue's usual set: you play less if you like.
            int mastered = state.Repertoire.Values.Count(e => RepertoireRules.IsMastered(e, World.Tuning));
            return System.Math.Min(normal, System.Math.Max(cap, mastered * t.MinutesPerSong));
        }
    }
}
