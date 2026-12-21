using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    public enum BookingRefusal
    {
        None,
        DateUnavailable,
        NotEnoughDraw,
        CancelledOnUs,
        BadLastShow,
        BadReputation,
        /// <summary>The band is in the studio that day (asked of nobody: no inbox message).</summary>
        InTheStudio,
        /// <summary>MONEY T128: the venue would have them, but the costs are more than the band has available (no inbox message).</summary>
        CantCoverCosts,
        /// <summary>Promoter confidence (RoadSim 12-21): the band played a room this size here too recently to be sure of filling it again.</summary>
        PlayedHereLately,
    }

    public sealed class BookingAnswer
    {
        public bool Accepted;
        public Booking Booking;
        public BookingRefusal Reason;
        /// <summary>The expected crowd on the requested date (null when refused before the forecast).</summary>
        public Crowd Forecast;
        /// <summary>The attendance the venue wanted to see.</summary>
        public int PeopleNeeded;
        public Breakdown Breakdown;
        /// <summary>MONEY T128: the three figures (null when refused before the forecast).</summary>
        public GigEstimate Estimate;
    }

    public sealed class CancelResult
    {
        public Booking Booking;
        public bool Late;
        public int Cost;
        public double BuzzLost;
        public GameDate RefuseUntil;
    }

    public sealed partial class Career
    {
        /// <summary>Dates in the venue's lead window that are free for the venue and for the band (no gig, no studio session).</summary>
        public List<GameDate> BookingDates(CareerState state, string venueId)
        {
            var venue = Venue(venueId);
            double busy = Tuning.Tiers.BusyNightChance[venue.Tier - 1];
            var result = new List<GameDate>();
            // Abroad, the papers have to come through first: the window starts once they could, and keeps its length.
            int papers = World.Papers(venue, state.Today)?.LeadDays ?? 0;
            int from = state.Today.Day + Math.Max(World.LeadDaysMin(venue), papers);
            int to = state.Today.Day + World.LeadDaysMax(venue) + papers;
            for (int day = from; day <= to; day++)
                if (DateFree(state, venueId, busy, day)) result.Add(new GameDate(day));

            return result;
        }

        /// <summary>Free for the venue and for the band: not a busy night there, no gig, no studio, not closed, not away on tour.</summary>
        private bool DateFree(CareerState state, string venueId, double busy, int day)
        {
            if (Rng.For(state.Seed, "busy", venueId, day).NextDouble() < busy) return false;
            if (state.Bookings.Any(b => b.Status == BookingStatus.Booked && b.Date.Day == day)) return false;
            if (InStudio(state, new GameDate(day))) return false;
            if (state.VenueClosures.Count > 0 && VenueClosures.ClosedOn(state, venueId, new GameDate(day))) return false;
            if (OnTour(state, new GameDate(day))) return false;
            return true;
        }

        /// <summary>True on a day the band is away on a booked tour (its dates, the days off between them).</summary>
        public bool OnTour(CareerState state, GameDate date) =>
            state.Tours.Count > 0 && state.Tours.Any(t => t.Covers(date) && state.Bookings.Any(b => b.TourId == t.Id && b.Status == BookingStatus.Booked));

        /// <summary>
        /// Asks a venue for a date. Studio days are refused before anyone is asked ("You're in the studio."), with no inbox
        /// message; every other answer comes from the venue and is posted. <paramref name="promoterBacked"/> (T143, any venue
        /// but a flat-fee pub): a promoter carries the costs for a smaller share, so a band that has the crowd but not the
        /// money can still play; the venue's answer is the same either way.
        /// </summary>
        /// <param name="setMinutes">A shorter set than the slot, asked for at booking (one of <see cref="SetLengths"/>). Null = the full slot.</param>
        public Outcome<BookingAnswer> RequestBooking(CareerState state, string venueId, GameDate date, bool promoterBacked = false, int? setMinutes = null,
            int? releaseShowFor = null)
            => RequestBooking(state, venueId, date, promoterBacked, setMinutes, releaseShowFor, null);

        /// <param name="tour">A tour date: any free date (no lead window), its own travel, and no message of its own.</param>
        private Outcome<BookingAnswer> RequestBooking(CareerState state, string venueId, GameDate date, bool promoterBacked, int? setMinutes,
            int? releaseShowFor, TourDate tour)
        {
            var venue = Venue(venueId);
            if (promoterBacked && World.DealKind(venue) == DealKinds.Flat) throw new ArgumentException("a pub pays a flat fee: no promoter needed", nameof(promoterBacked));
            var next = state.Clone();
            var answer = Judge(next, venue, date, promoterBacked, releaseShowFor, tour);
            if (answer.Reason == BookingRefusal.InTheStudio) return new Outcome<BookingAnswer>(next, answer);

            if (answer.Accepted && !answer.Estimate.Affordable)
            {
                answer.Accepted = false;
                answer.Reason = BookingRefusal.CantCoverCosts;
                answer.Breakdown.Add("costs", answer.Estimate.MaxLoss, "available " + Money.Available(next));
                return new Outcome<BookingAnswer>(next, answer);
            }

            if (answer.Accepted)
            {
                var booking = new Booking { Id = next.TakeId(), VenueId = venueId, Date = date, BookedOn = next.Today, Status = BookingStatus.Booked, Deal = answer.Estimate.Deal };
                if (releaseShowFor.HasValue)
                {
                    booking.ReleaseShowFor = releaseShowFor;
                    booking.Turnout = ReleaseShowTurnout;
                }

                int slot = SlotMinutes(next, venue, date);
                if (setMinutes.HasValue && setMinutes.Value > 0 && setMinutes.Value < slot) booking.SetMinutes = setMinutes.Value;
                next.Bookings.Add(booking);
                Money.Reserve(next, LedgerKinds.GigCosts, answer.Estimate.Reserved, booking: booking.Id); // MONEY T127: the gig's costs, set aside
                answer.Booking = booking;
            }

            answer.Breakdown.Value = answer.Accepted ? 1 : 0;
            if (tour == null)
            {
                var reply = Words.BookingAnswer(World, next, venue, date, answer);
                Post(next, "booking", reply.Title, reply.Body);
            }

            var copy = new BookingAnswer
            {
                Accepted = answer.Accepted, Booking = answer.Booking, Reason = answer.Reason,
                Forecast = answer.Forecast, PeopleNeeded = answer.PeopleNeeded, Breakdown = answer.Breakdown, Estimate = answer.Estimate,
            };
            return new Outcome<BookingAnswer>(next, copy);
        }

        /// <summary>What a tour date brings to a booking request.</summary>
        private sealed class TourDate
        {
            public int Travel;
            /// <summary>T170: the tour's production: its nightly cost goes on the night's costs.</summary>
            public TourProduction Production;
        }

        /// <summary>The venue's answer to a request, without booking anything or changing <paramref name="state"/>.</summary>
        private BookingAnswer Judge(CareerState state, VenueDef venue, GameDate date, bool promoterBacked, int? releaseShowFor, TourDate tour)
        {
            string venueId = venue.Id;
            var next = state;
            var answer = new BookingAnswer { Breakdown = new Breakdown("Booking request", 0, venueId + " on day " + date.Day) };
            if (InStudio(next, date))
            {
                answer.Reason = BookingRefusal.InTheStudio;
                answer.Breakdown.Add("studio day", 1);
                return answer;
            }

            var rel = next.Venues.TryGetValue(venueId, out var r) ? r : null;

            if (rel != null && rel.RefuseUntil.HasValue && rel.RefuseUntil.Value > next.Today)
            {
                answer.Reason = BookingRefusal.CancelledOnUs;
                answer.Breakdown.Add("refusing until", rel.RefuseUntil.Value.Day);
            }
            else if (tour != null ? !DateFree(state, venueId, Tuning.Tiers.BusyNightChance[venue.Tier - 1], date.Day) : !BookingDates(state, venueId).Contains(date))
            {
                answer.Reason = BookingRefusal.DateUnavailable;
            }
            else
            {
                double share = World.AcceptShare(venue);
                // PACKED T97: a promoter whose room the band sold out asks for a little less next time.
                if (rel != null && rel.SoldOuts > 0) share = Math.Max(0, share - Math.Min(Tuning.Atmosphere.SoldOutAcceptCap, Tuning.Atmosphere.SoldOutAcceptBonus * rel.SoldOuts));
                bool wary = rel != null && rel.WaryUntil.HasValue && rel.WaryUntil.Value > next.Today;
                bool damaged = next.LiveRepDamagedUntil.HasValue && date < next.LiveRepDamagedUntil.Value;
                double repPenalty = damaged ? Tuning.Resolution.RepAcceptPenalty : 0;
                double penalty = (wary ? Tuning.Resolution.BadGigAcceptPenalty : 0) + repPenalty;
                var forecast = Attendance.Compute(World, state, venue, date, true);
                answer.Forecast = forecast;
                answer.Estimate = Deals.Estimate(World, next, OnTheRoad(promoterBacked ? Deals.Promoted(World, next, venue) : Deals.For(World, next, venue), venue, tour, date, next.Today), forecast);
                // T143: the promoter-backed figures beside the band's own, so a refusal for money shows the way it can still happen.
                if (!promoterBacked && World.DealKind(venue) != DealKinds.Flat) answer.Estimate.Promoter = Deals.Estimate(World, next, OnTheRoad(Deals.Promoted(World, next, venue), venue, tour, date, next.Today), forecast);
                double played = PlayedHereLately(next, venue, date);
                double doubt = 1 + Tuning.PromoterConfidence.Wariness[Tuning.PromoterConfidence.Band(venue.Capacity)] * played;
                double baseNeed = share * venue.Capacity;
                double need = (share + penalty) * venue.Capacity;
                answer.PeopleNeeded = (int) Math.Ceiling(need - 1e-9);
                answer.Breakdown.Add("forecast attendance", forecast.Attendance);
                answer.Breakdown.Add("accept share", share);
                answer.Breakdown.Add("wary penalty", penalty - repPenalty);
                answer.Breakdown.Add("live reputation penalty", repPenalty);
                answer.Breakdown.Add("played here lately", played, "rooms this size or bigger in this city, recent ones most");
                answer.Breakdown.Add("promoter doubt", doubt, "the whole demand is divided by this");
                answer.Breakdown.Add("people needed", need);
                double expected = releaseShowFor.HasValue ? forecast.Attendance * ReleaseShowTurnout : forecast.Attendance;
                bool sure = doubt <= 1 || forecast.Demand / doubt >= need;
                if (expected >= need && sure)
                {
                    answer.Accepted = true;
                }
                else
                {
                    if (expected >= need) answer.Reason = BookingRefusal.PlayedHereLately;
                    else if (forecast.Attendance >= baseNeed) answer.Reason = wary ? BookingRefusal.BadLastShow : BookingRefusal.BadReputation;
                    else answer.Reason = BookingRefusal.NotEnoughDraw;
                }
            }

            return answer;
        }

        /// <summary>
        /// Promoter confidence: the band's gigs in this venue's city, in rooms at least SimilarRoom times its size, within its rest
        /// period before <paramref name="date"/>, recent ones most (1 down to 0). Booked dates count too.
        /// </summary>
        private double PlayedHereLately(CareerState s, VenueDef venue, GameDate date)
        {
            var t = Tuning.PromoterConfidence;
            double rest = t.RestDays[t.Band(venue.Capacity)];
            var city = World.Where(venue);
            double Weight(string venueId, GameDate d)
            {
                int age = date.Day - d.Day;
                if (age <= 0 || age >= rest) return 0;
                var v = World.City.Find(venueId);
                if (v == null || v.Capacity < venue.Capacity * t.SimilarRoom || World.Where(v) != city) return 0;
                return 1 - age / rest;
            }

            return s.Gigs.Sum(g => Weight(g.VenueId, g.Date))
                   + s.Bookings.Where(b => b.Status == BookingStatus.Booked).Sum(b => Weight(b.VenueId, b.Date));
        }

        /// <summary>
        /// A tour date's deal carries that date's own travel in place of a there-and-back trip (and the tour's papers, worked out
        /// country by country); a single date abroad carries its papers.
        /// </summary>
        private VenueDeal OnTheRoad(VenueDeal deal, VenueDef venue, TourDate tour, GameDate date, GameDate today)
        {
            if (deal == null) return null;
            if (tour != null) deal.Costs += tour.Travel - World.TravelCost(venue, today) + ProductionCost(tour.Production, venue.Capacity);
            else deal.Costs += World.PapersCost(venue, date);
            return deal;
        }

        public Outcome<CancelResult> CancelBooking(CareerState state, int bookingId)
        {
            var next = state.Clone();
            var booking = next.Bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking == null) throw new ArgumentException("no booking " + bookingId, nameof(bookingId));
            if (booking.Status != BookingStatus.Booked) throw new InvalidOperationException("booking " + bookingId + " is not booked");

            var venue = Venue(booking.VenueId);
            var result = new CancelResult { Booking = booking, Late = next.Today >= booking.Date };
            int cooldown = Tuning.Booking.CancelCooldownDays;
            Money.Release(next, booking.Id); // MONEY T127: the reservation comes back, minus any charge below
            if (result.Late)
            {
                result.Cost = (int) Math.Round(Tuning.Booking.LateCancelShare * (booking.Deal?.Costs ?? World.GigCost(venue)), MidpointRounding.AwayFromZero);
                result.Cost = Money.Bill(next, LedgerKinds.Cancellation, result.Cost, booking: booking.Id);
                double before = next.Buzz;
                next.Buzz = Math.Max(0, next.Buzz - Tuning.Booking.LateCancelBuzz);
                result.BuzzLost = before - next.Buzz;
                cooldown = Tuning.Booking.LateCancelCooldownDays;
            }

            booking.Status = BookingStatus.Cancelled;
            EventLetDowns.BookingCancelled(next, booking.Id); // S4 T64-lite: a gig from an offer, cancelled, is a let-down with whoever offered it
            var rel = next.VenueWith(booking.VenueId);
            var until = next.Today.AddDays(cooldown);
            if (!rel.RefuseUntil.HasValue || until > rel.RefuseUntil.Value) rel.RefuseUntil = until;
            rel.RefuseReason = "cancelled";
            result.RefuseUntil = rel.RefuseUntil.Value;

            var note = Words.Cancellation(World, next, venue, booking.Id, result.Late, result.Cost, until);
            Post(next, "cancel", note.Title, note.Body);
            return new Outcome<CancelResult>(next, result);
        }
    }
}
