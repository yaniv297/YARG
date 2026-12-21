using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>What a gig could pay, before the player decides (MONEY T128). Every figure is after costs, in pounds.</summary>
    public sealed class GigEstimate
    {
        public VenueDeal Deal;
        /// <summary>The most the night can cost: the band's costs, with nothing coming in. A positive number.</summary>
        public int MaxLoss;
        /// <summary>The fee or door money plus merch, minus costs, for the expected crowd. Negative = a loss.</summary>
        public int Expected;
        /// <summary>The same with every ticket sold.</summary>
        public int SoldOut;
        /// <summary>What is set aside when the booking is confirmed. Under MaxLoss only when a pub takes a band that is short of money.</summary>
        public int Reserved;
        /// <summary>False when the costs are more than the band has available.</summary>
        public bool Affordable;
        public int ExpectedAttendance;
        /// <summary>T170: the likely range of the crowd (one night in ten below, one in ten above); the expected crowd at home.</summary>
        public int AttendanceLow, AttendanceHigh;
        /// <summary>T170: the night's money (as Expected) at the low and the high crowd.</summary>
        public int ExpectedLow, ExpectedHigh;
        /// <summary>
        /// T143: the same night promoter-backed (the promoter carries the costs, the band takes a smaller share; never a
        /// loss). Null at a flat-fee pub, on a booking already made, and on the promoter estimate itself.
        /// </summary>
        public GigEstimate Promoter;
    }

    /// <summary>
    /// MONEY T128: venue deals, ticket prices, merch and the booking estimates. Money only: nothing here changes who comes or how
    /// they take it.
    /// </summary>
    internal static class Deals
    {
        /// <summary>The deal a venue offers the band today. Fixed on the booking once confirmed.</summary>
        public static VenueDeal For(World world, CareerState s, VenueDef venue)
        {
            var t = world.Tuning.Money;
            int i = venue.Tier - 1;
            string kind = world.DealKind(venue);
            var deal = new VenueDeal { Kind = kind, Costs = world.GigCost(venue) + world.TravelCost(venue, s.Today) };
            if (kind == DealKinds.Flat)
            {
                deal.Fee = world.Fee(venue);
                return deal;
            }

            deal.Ticket = (int) Math.Round(t.TicketByTier[i] * (1 + t.StatureTicketMax * Stature(t, s)), MidpointRounding.AwayFromZero);
            deal.Share = kind == DealKinds.Guarantee ? t.GuaranteeShareByTier[i] : t.DoorShareByTier[i];
            if (kind == DealKinds.Guarantee) deal.Fee = venue.Fee ?? t.GuaranteeByTier[i];
            return deal;
        }

        /// <summary>
        /// T143: the promoter-backed deal for a venue that isn't a flat-fee pub, else null. Same tickets as the venue's own
        /// deal; the promoter carries the costs; the band's share is one number (<see cref="PromoterShare"/>).
        /// </summary>
        public static VenueDeal Promoted(World world, CareerState s, VenueDef venue)
        {
            var own = For(world, s, venue);
            if (own.Kind == DealKinds.Flat) return null;
            return new VenueDeal { Kind = DealKinds.Promoter, Ticket = own.Ticket, Share = PromoterShare(world, s, venue), Costs = world.TravelCost(venue, s.Today) };
        }

        /// <summary>
        /// The deal on a gig somebody invites the band to: nothing to lose, and worth saying yes to. A pub pays its usual fee.
        /// </summary>
        public static VenueDeal Offered(World world, CareerState s, VenueDef venue)
        {
            var deal = Promoted(world, s, venue);
            if (deal == null) return For(world, s, venue);
            deal.Share = Math.Max(deal.Share, world.Tuning.Events.OfferShare);
            return deal;
        }

        /// <summary>T143: the band's share of the ticket money on a promoter-backed night. Today the tuning; a booking agent and a promoter's memory of the band improve it later (S6).</summary>
        public static double PromoterShare(World world, CareerState s, VenueDef venue) => world.Tuning.Money.PromoterShare;

        /// <summary>The band's stature in the city, 0..1, from how many fans it has there (log scale).</summary>
        private static double Stature(MoneyTuning t, CareerState s)
        {
            double fans = s.Fans.Values.Sum(f => f?.Total ?? 0);
            if (fans <= t.StatureFromFans) return 0;
            return Math.Min(1, Math.Log(fans / t.StatureFromFans) / Math.Log(t.StatureFullFans / t.StatureFromFans));
        }

        /// <summary>Merch after its own costs: so much a head by how deep a fan is, a little more in a packed house.</summary>
        public static int Merch(World world, Crowd crowd) =>
            (int) Math.Round(PerHeads(world.Tuning.Money, crowd) * PackedLift(world, crowd), MidpointRounding.AwayFromZero);

        private static double PackedLift(World world, Crowd crowd) => 1 + world.Tuning.Money.MerchPackedLift * Math.Max(0, Atmosphere.Of(world, crowd));

        private static double PerHeads(MoneyTuning t, Crowd crowd) => crowd.Segments.Sum(seg => seg.Count * PerHead(t, seg.Group));

        private static double PerHead(MoneyTuning t, CrowdGroup group)
        {
            switch (group)
            {
                case CrowdGroup.Friends: return 0;
                case CrowdGroup.Devoted: return t.MerchDevoted;
                case CrowdGroup.Established: return t.MerchEstablished;
                case CrowdGroup.Casual: return t.MerchCasual;
                default: return t.MerchLocal;
            }
        }

        /// <summary>T-shirts or a record to sell. Always true where shirts cost nothing.</summary>
        internal static bool HasMerch(World world, CareerState s) =>
            world.Tuning.Money.ShirtsCost <= 0 || s.ShirtsMadeOn.HasValue || s.Releases.Exists(r => r.Date <= s.Today);

        public static GigEstimate Estimate(World world, CareerState s, VenueDeal deal, Crowd forecast)
        {
            bool merch = HasMerch(world, s);
            int available = Math.Max(0, Money.Available(s));
            int here = forecast.Attendance;
            // Sold out: the expected crowd's mix in a full house.
            var full = new Crowd { VenueId = forecast.VenueId, Capacity = forecast.Capacity, Demand = forecast.Capacity + 1, Segments = new List<CrowdSegment>() };
            double scale = here <= 0 ? 0 : forecast.Capacity / (double) here;
            double fullMerch = !merch ? 0 : PerHeads(world.Tuning.Money, forecast) * scale * PackedLift(world, full);
            int merchHere = merch ? Merch(world, forecast) : 0;
            int low = forecast.Low > 0 || forecast.High > 0 ? forecast.Low : here, high = forecast.Low > 0 || forecast.High > 0 ? forecast.High : here;
            int At(int n) => deal.Pays(n) + (here <= 0 ? 0 : (int) Math.Round(merchHere * (double) n / here, MidpointRounding.AwayFromZero)) - deal.Costs;
            return new GigEstimate
            {
                ExpectedLow = At(low), ExpectedHigh = At(high),
                Deal = deal,
                MaxLoss = deal.Costs,
                Expected = deal.Pays(here) + (merch ? Merch(world, forecast) : 0) - deal.Costs,
                SoldOut = deal.Pays(forecast.Capacity) + (int) Math.Round(fullMerch, MidpointRounding.AwayFromZero) - deal.Costs,
                Reserved = Math.Min(deal.Costs, available),
                // A pub pays on the night and takes anyone: the fee covers the costs. Everywhere else the money has to be there.
                Affordable = deal.Kind == DealKinds.Flat || available >= deal.Costs,
                ExpectedAttendance = here,
                AttendanceLow = low,
                AttendanceHigh = high,
            };
        }
    }

    public sealed partial class Career
    {
        /// <summary>The three figures for a gig at this venue on this date (a booked gig there keeps its own deal). Changes nothing.</summary>
        public GigEstimate EstimateGig(CareerState state, string venueId, GameDate date)
        {
            var venue = Venue(venueId);
            var booked = state.Bookings.FirstOrDefault(b => b.Status == BookingStatus.Booked && b.VenueId == venueId && b.Date == date);
            var forecast = Attendance.Compute(World, state, venue, date, true);
            var fresh = booked == null ? Deals.For(World, state, venue) : null;
            if (fresh != null) fresh.Costs += World.PapersCost(venue, date);
            var estimate = Deals.Estimate(World, state, booked?.Deal ?? fresh, forecast);
            if (booked != null)
            {
                estimate.Reserved = state.Commitments.Where(c => c.BookingId == booked.Id).Sum(c => c.Amount);
                estimate.Affordable = true;
                return estimate;
            }

            var promoted = Deals.Promoted(World, state, venue);
            if (promoted != null) estimate.Promoter = Deals.Estimate(World, state, promoted, forecast);
            return estimate;
        }
    }
}
