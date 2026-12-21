using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>One date on a planned tour.</summary>
    public sealed class TourStop
    {
        public CityDef City;
        public GameDate Date;
        /// <summary>The drive from the last city (from home for the first date).</summary>
        public double DriveKm;
        /// <summary>A day off before this date (after four in a row, or after a long drive).</summary>
        public bool DayOffBefore;
        /// <summary>This date's travel: the drive, the beds since the last date, the drive home on the last.</summary>
        public int Travel;
        /// <summary>The papers for this country, paid at the tour's first date in it (touring abroad).</summary>
        public int Papers;
        /// <summary>That country's rule, at its first date; null elsewhere.</summary>
        public BorderRule PapersRule;
        /// <summary>The venue the band would play, or null when nowhere will have it that night.</summary>
        public VenueDef Venue;
        /// <summary>That venue's answer, with the money.</summary>
        public BookingAnswer Answer;
        /// <summary>Every venue in the city that would say yes that night, the chosen one first.</summary>
        public List<VenueDef> Choices = new List<VenueDef>();
        /// <summary>Why this date can't be booked, or null.</summary>
        public string Problem;
    }

    /// <summary>A tour worked out from a start date and the cities in order. Changes nothing until it is booked.</summary>
    public sealed class TourPlan
    {
        public GameDate Start;
        public GameDate Last;
        public bool Promoter;
        public List<TourStop> Stops = new List<TourStop>();
        public int Travel;
        /// <summary>Every country's papers on the tour.</summary>
        public int Papers;
        public int Expected;
        public int MaxLoss;
        public int ExpectedCrowd;
        /// <summary>T170: the tour's likely range, crowd and money (a tour's nights in one country tend to miss together).</summary>
        public int CrowdLow, CrowdHigh, ExpectedLow, ExpectedHigh;
        /// <summary>T170: the production chosen, and what it adds to the tour's costs (in Expected and MaxLoss already).</summary>
        public TourProduction Production;
        public int ProductionCost;
        public int Available;
        /// <summary>Why the tour as a whole can't be booked (money, a date in the way), or null.</summary>
        public string Problem;

        public int DaysAway => Stops.Count == 0 ? 0 : Last.DaysSince(Start) + 1;
        public bool Bookable => Problem == null && Stops.Count >= Career.TourMinDates && Stops.All(s => s.Problem == null);
    }

    public sealed class TourResult
    {
        public bool Booked;
        public Tour Tour;
        public TourPlan Plan;
        public string Problem;
    }

    /// <summary>
    /// The road, step two (2026-12-20): a tour of other cities booked as a whole. The player picks a start date and the cities
    /// in order; the game finds the venue in each city that would have the band, puts the dates on consecutive nights with a day
    /// off after four in a row or after a long drive, and charges the travel leg by leg. Every date is an ordinary gig on the
    /// night. While the band is away it can't play at home or go into the studio.
    /// </summary>
    public sealed partial class Career
    {
        public const int TourMinDates = 2, TourMaxDates = 14, TourRun = 4, TourLeadMin = 21, TourLeadMax = 180;

        /// <summary>The days a tour could start on.</summary>
        public List<GameDate> TourStarts(CareerState state) =>
            Enumerable.Range(TourLeadMin, TourLeadMax - TourLeadMin + 1).Select(d => state.Today.AddDays(d)).ToList();

        /// <summary>
        /// Works out a tour. <paramref name="venueAt"/> picks a venue for a date (by its place in the tour) among those that would
        /// say yes; otherwise the one expecting the biggest crowd.
        /// </summary>
        public TourPlan PlanTour(CareerState state, GameDate start, IList<string> cityIds, bool promoter, IDictionary<int, string> venueAt = null, TourProduction production = TourProduction.Van)
        {
            var plan = new TourPlan { Start = start, Last = start, Promoter = promoter, Available = Math.Max(0, Money.Available(state)) };
            CityDef prev = null;
            var prevDate = start;
            int run = 0;
            var countries = new HashSet<string>();
            for (int i = 0; i < cityIds.Count; i++)
            {
                var city = World.City.Elsewhere.FirstOrDefault(c => c.Id == cityIds[i]);
                if (city == null) throw new ArgumentException("no city " + cityIds[i], nameof(cityIds));
                var stop = new TourStop { City = city, DriveKm = World.RoadKm(prev ?? World.City, city) };
                if (i == 0) stop.Date = start;
                else
                {
                    stop.DayOffBefore = run >= TourRun || stop.DriveKm > World.LongDriveKm;
                    if (stop.DayOffBefore) run = 0;
                    stop.Date = prevDate.AddDays(stop.DayOffBefore ? 2 : 1);
                }

                run++;
                bool last = i == cityIds.Count - 1;
                int nights = (i == 0 ? 0 : stop.Date.DaysSince(prevDate)) + (last ? 1 : 0);
                stop.Travel = World.TourLeg(prev, city, nights, last, state.Today);
                if (city.Venues.Count > 0 && countries.Add(city.Country ?? World.City.Country ?? "GB"))
                {
                    stop.PapersRule = World.Papers(city.Venues[0], stop.Date);
                    stop.Papers = World.PapersCost(stop.PapersRule);
                }

                Choose(state, stop, promoter, venueAt != null && venueAt.TryGetValue(i, out var v) ? v : null, production);
                int lead = stop.PapersRule?.LeadDays ?? 0;
                if (stop.Problem == null && lead > 0 && stop.Date.DaysSince(state.Today) < lead)
                    stop.Problem = "The papers for " + World.CountryName(city.Country) + " take " + lead + " days to come through.";
                plan.Stops.Add(stop);
                prev = city;
                prevDate = stop.Date;
            }

            plan.Last = prevDate;
            plan.Travel = plan.Stops.Sum(s => s.Travel);
            plan.Papers = plan.Stops.Sum(s => s.Papers);
            var judged = plan.Stops.Where(s => s.Answer?.Estimate != null).ToList();
            plan.Expected = judged.Sum(s => s.Answer.Estimate.Expected);
            plan.MaxLoss = judged.Sum(s => s.Answer.Estimate.MaxLoss);
            plan.Production = production;
            plan.ProductionCost = judged.Sum(s => ProductionCost(production, s.Venue.Capacity));
            plan.ExpectedCrowd = judged.Sum(s => s.Answer.Estimate.ExpectedAttendance);
            plan.CrowdLow = judged.Sum(s => s.Answer.Estimate.AttendanceLow);
            plan.CrowdHigh = judged.Sum(s => s.Answer.Estimate.AttendanceHigh);
            plan.ExpectedLow = judged.Sum(s => s.Answer.Estimate.ExpectedLow);
            plan.ExpectedHigh = judged.Sum(s => s.Answer.Estimate.ExpectedHigh);
            plan.Problem = TourProblem(state, plan);
            return plan;
        }

        private void Choose(CareerState state, TourStop stop, bool promoter, string wanted, TourProduction production)
        {
            var tour = new TourDate { Travel = stop.Travel + stop.Papers, Production = production };
            var yes = new List<(VenueDef venue, BookingAnswer answer)>();
            bool anyFree = false;
            foreach (var venue in stop.City.Venues)
            {
                bool backed = promoter && World.DealKind(venue) != DealKinds.Flat;
                var answer = Judge(state, venue, stop.Date, backed, null, tour);
                if (answer.Reason != BookingRefusal.DateUnavailable && answer.Reason != BookingRefusal.InTheStudio) anyFree = true;
                if (answer.Accepted) yes.Add((venue, answer));
            }

            var order = yes.OrderByDescending(x => x.answer.Estimate.ExpectedAttendance).ThenByDescending(x => x.answer.Estimate.Expected)
                .ThenBy(x => x.venue.Id, StringComparer.Ordinal).ToList();
            var pick = order.FirstOrDefault(x => x.venue.Id == wanted);
            if (pick.venue == null && order.Count > 0) pick = order[0];
            if (pick.venue == null)
            {
                stop.Problem = anyFree ? "Nowhere in " + stop.City.Name + " will have you that night yet." : "Nowhere in " + stop.City.Name + " has that night free.";
                return;
            }

            stop.Venue = pick.venue;
            stop.Answer = pick.answer;
            stop.Choices = new[] { pick.venue }.Concat(order.Select(x => x.venue).Where(v => v != pick.venue)).ToList();
        }

        private string TourProblem(CareerState state, TourPlan plan)
        {
            if (plan.Stops.Count == 0) return null;
            if (plan.Start.Day < state.Today.Day + TourLeadMin) return "A tour needs booking at least three weeks ahead.";
            for (var d = plan.Start; d <= plan.Last; d = d.AddDays(1))
            {
                if (state.Bookings.Any(b => b.Status == BookingStatus.Booked && b.Date == d)) return "You already have a gig on " + d.Spoken(state.Today) + ".";
                if (InStudio(state, d)) return "You're in the studio on " + d.Spoken(state.Today) + ".";
                if (OnTour(state, d)) return "You're already on tour on " + d.Spoken(state.Today) + ".";
            }

            // Each date's costs are set aside as it is booked: the money has to be there for all of them.
            int available = plan.Available;
            foreach (var s in plan.Stops.Where(s => s.Answer?.Estimate != null))
            {
                var e = s.Answer.Estimate;
                if (e.Deal.Kind != DealKinds.Flat && available < e.Deal.Costs) return "There isn't the money to cover every date's costs.";
                available -= Math.Min(e.Deal.Costs, available);
            }

            return null;
        }

        /// <summary>T170: a night's production cost on tour, by the room's size: nothing in the van; a crew; a full production.</summary>
        public static int ProductionCost(TourProduction p, int capacity) =>
            p == TourProduction.Crew ? (int) Math.Round((CrewNight + CrewPerSeat * capacity) / 5) * 5
            : p == TourProduction.Full ? (int) Math.Round((FullNight + FullPerSeat * capacity) / 5) * 5 : 0;

        public const double CrewNight = 250, CrewPerSeat = 0.25, FullNight = 800, FullPerSeat = 0.9;

        /// <summary>The production of the tour this gig belongs to; null for a gig that's not on one of the band's own tours.</summary>
        public static TourProduction? ProductionOf(CareerState s, string venueId, GameDate date)
        {
            var b = s.Bookings.FirstOrDefault(x => x.VenueId == venueId && x.Date == date && x.TourId.HasValue);
            return b == null ? null : s.Tours.FirstOrDefault(x => x.Id == b.TourId.Value)?.Production;
        }

        /// <summary>
        /// T170: what the production does for a song on stage, by the room's size. The van is intimate in a small room and thin in
        /// a big one; a crew sounds better everywhere and steadies an off night; a full production lifts a big room and can
        /// swamp a small one. Off nights: the share of a bad swing a crew or full production keeps from the crowd.
        /// </summary>
        public static double ProductionLift(TourProduction p, int capacity)
        {
            switch (p)
            {
                case TourProduction.Crew: return 0.02;
                case TourProduction.Full: return capacity >= 1500 ? 0.07 : capacity >= 800 ? 0.035 : capacity <= 400 ? -0.02 : 0;
                default: return capacity <= 400 ? 0.03 : capacity >= 1500 ? -0.04 : capacity >= 800 ? -0.015 : 0;
            }
        }

        public static double ProductionSteadies(TourProduction p) => p == TourProduction.Van ? 0 : 0.5;

        /// <summary>Books every date of the tour, or none of them.</summary>
        public Outcome<TourResult> BookTour(CareerState state, GameDate start, IList<string> cityIds, bool promoter, IDictionary<int, string> venueAt = null, TourProduction production = TourProduction.Van)
        {
            var plan = PlanTour(state, start, cityIds, promoter, venueAt, production);
            var result = new TourResult { Plan = plan };
            if (!plan.Bookable)
            {
                result.Problem = plan.Problem ?? plan.Stops.Select(s => s.Problem).FirstOrDefault(p => p != null) ?? "A tour needs at least two dates.";
                return new Outcome<TourResult>(state.Clone(), result);
            }

            var next = state;
            var bookings = new List<Booking>();
            foreach (var stop in plan.Stops)
            {
                bool backed = promoter && World.DealKind(stop.Venue) != DealKinds.Flat;
                var o = RequestBooking(next, stop.Venue.Id, stop.Date, backed, null, null, new TourDate { Travel = stop.Travel + stop.Papers, Production = production });
                if (!o.Value.Accepted)
                {
                    result.Problem = stop.City.Name + " fell through, so nothing is booked.";
                    return new Outcome<TourResult>(state.Clone(), result);
                }

                next = o.State;
                bookings.Add(o.Value.Booking);
            }

            var tour = new Tour
            {
                Id = next.TakeId(), First = plan.Start, Last = plan.Last, BookedOn = next.Today,
                Name = "The " + plan.Start.Calendar.ToString("MMMM", CultureInfo.InvariantCulture) + " tour",
                Expected = plan.Expected, Forecast = new Dictionary<int, int>(), Production = production,
            };
            for (int i = 0; i < bookings.Count; i++) tour.Forecast[bookings[i].Id] = plan.Stops[i].Answer?.Estimate?.ExpectedAttendance ?? 0;
            foreach (var b in bookings)
            {
                next.Bookings.First(x => x.Id == b.Id).TourId = tour.Id;
                tour.BookingIds.Add(b.Id);
            }

            next.Tours.Add(tour);
            string dates = string.Join("\n", plan.Stops.Select(s => s.Date.Calendar.ToString("dddd d MMMM", CultureInfo.InvariantCulture) + ": " + s.City.Name + ", " + s.Venue.Name));
            Post(next, "booking", tour.Name + " is booked",
                plan.Stops.Count + " dates around the country, away from " + plan.Start.Spoken(next.Today) + " to " + plan.Last.Spoken(next.Today)
                + ". Each date's costs are set aside now.\n\n" + dates);
            result.Booked = true;
            result.Tour = tour;
            return new Outcome<TourResult>(next, result);
        }

        /// <summary>After a tour's last date: one message on how it went. Called after each gig and each day.</summary>
        public void TourEnds(CareerState next)
        {
            if (next.Tours.Count == 0) return;
            foreach (var tour in next.Tours.Where(t => !t.Summed))
            {
                if (next.Bookings.Any(b => b.TourId == tour.Id && b.Status == BookingStatus.Booked)) continue;
                tour.Summed = true;
                var sum = TourSummary(next, tour.Id);
                if (sum.Nights.Count == 0) continue;
                string cur = World.City.Currency ?? "";
                int money = sum.Money;
                var bestCity = sum.Nights.OrderByDescending(n => n.Gig.Attendance / (double) Math.Max(1, n.Gig.Capacity)).First().City;
                string body = sum.Nights.Count + " nights played to " + sum.Crowd.ToString("N0", CultureInfo.InvariantCulture) + " people in all"
                              + (sum.SoldOut > 0 ? ", " + sum.SoldOut + " of them sold out" : "") + ". "
                              + (sum.Fans > 0 ? sum.Fans.ToString("N0", CultureInfo.InvariantCulture) + " new fans, and they live where you played. " : "")
                              + "The best night was " + bestCity.Name + ". "
                              + (sum.Surprise != null && sum.Surprise.City != bestCity ? sum.Surprise.City.Name + " turned out more than anyone expected. " : "")
                              + (sum.Standout != null && next.Repertoire.TryGetValue(sum.Standout, out var song) ? song.Song.Title + " went down best, night after night. " : "")
                              + (money >= 0 ? "You came home " + cur + money.ToString("N0", CultureInfo.InvariantCulture) + " up after every cost."
                                  : "It cost you " + cur + (-money).ToString("N0", CultureInfo.InvariantCulture) + " after everything came in.");
                Post(next, "tour", tour.Name + " is over", body).TourId = tour.Id;
            }
        }
    }
}
