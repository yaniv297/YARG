using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>The road, step two (2026-12-20): a tour booked as a whole.</summary>
    public class TourTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static World LiveWorld()
        {
            var dir = Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", "cities");
            var others = Directory.GetFiles(dir, "*.json").Where(f => Path.GetFileName(f) != "london.json").Select(File.ReadAllText).ToList();
            return WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"), null,
                Enumerable.Empty<LibrarySong>(), Live("publications.json"), null, null, null, null, null, others);
        }

        private static readonly string[] Route = { "manchester", "leeds", "sheffield", "nottingham", "birmingham", "glasgow" };

        private static (World w, Career c, CareerState s) Band(int funds)
        {
            var w = LiveWorld();
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, new GameDate(0), Enumerable.Empty<LibrarySong>());
            foreach (var scene in w.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = 300, Devoted = 40 };
            foreach (var city in Route) s.FansAway[city] = w.Scenes.ToDictionary(x => x.Id, x => 120.0);
            s.Funds = funds;
            return (w, c, s);
        }

        [Test]
        public void ATourRunsFourNightsThenTakesADayOffAndRestsAfterALongDrive()
        {
            var (w, c, s) = Band(20000);
            var start = s.Today.AddDays(Career.TourLeadMin + 2);
            var plan = c.PlanTour(s, start, Route, false);

            Assert.That(plan.Stops.Select(x => x.Date.DaysSince(start)), Is.EqualTo(new[] { 0, 1, 2, 3, 5, 7 }),
                "four in a row, a day off, then a day off before the long drive to Glasgow");
            Assert.That(plan.Stops[4].DayOffBefore && plan.Stops[5].DayOffBefore);
            Assert.That(plan.Stops.Take(4).All(x => !x.DayOffBefore));
            Assert.That(plan.Stops.All(x => x.Venue != null), string.Join("; ", plan.Stops.Select(x => x.Problem)));
            Assert.That(plan.Stops.All(x => x.Venue.CityId == x.City.Id));
            Assert.That(plan.Stops[5].Travel, Is.GreaterThan(plan.Stops[1].Travel), "the last date drives home");
            Assert.That(plan.Travel, Is.LessThan(Route.Sum(id => w.TravelCost(w.AllCities.Single(x => x.Id == id).Venues[0]))),
                "touring is cheaper than going there and back for each date");
            Assert.That(plan.Bookable, plan.Problem);
        }

        [Test]
        public void BookingATourBooksEveryDateAndKeepsTheBandAway()
        {
            var (w, c, s) = Band(20000);
            var start = s.Today.AddDays(Career.TourLeadMin + 2);
            var o = c.BookTour(s, start, Route, false);
            Assert.That(o.Value.Booked, o.Value.Problem);
            var t = o.State.Tours.Single();
            Assert.That(o.State.Bookings.Count(b => b.TourId == t.Id), Is.EqualTo(Route.Length));
            Assert.That(t.First, Is.EqualTo(start));
            Assert.That(t.Last, Is.EqualTo(start.AddDays(7)));
            Assert.That(s.Bookings, Is.Empty, "the state asked about is unchanged");

            // A day off on tour is still a day away: no gig at home, no studio.
            var dayOff = start.AddDays(4);
            Assert.That(c.OnTour(o.State, dayOff));
            var home = w.City.Venues.OrderBy(v => v.Capacity).First();
            Assert.That(c.BookingDates(o.State, home.Id).Any(d => t.Covers(d)), Is.False);
            var stateAtTour = o.State.Clone();
            stateAtTour.Today = start.AddDays(-1);
            Assert.That(Studio.Check(stateAtTour, 3).Free, Is.False);

            // Booking it again: already on tour.
            Assert.That(c.BookTour(o.State, start, Route, false).Value.Booked, Is.False);
        }

        [Test]
        public void AFinishedTourSumsUpItsNightsTheSurpriseAndTheStandoutSong()
        {
            var (w, c, s) = Band(20000);
            var start = s.Today.AddDays(Career.TourLeadMin + 2);
            var o = c.BookTour(s, start, Route, false);
            Assert.That(o.Value.Booked, o.Value.Problem);
            s = o.State;
            var t = s.Tours.Single();
            Assert.That(t.Expected, Is.EqualTo(o.Value.Plan.Expected));
            Assert.That(t.Forecast.Count, Is.EqualTo(Route.Length));

            // An earlier gig in Manchester: not a first.
            var mcr = w.AllCities.Single(x => x.Id == "manchester").Venues[0];
            s.Gigs.Add(new GigRecord { Id = 9000, VenueId = mcr.Id, Date = s.Today, Attendance = 50, Capacity = mcr.Capacity });

            var dates = s.Bookings.Where(b => b.TourId == t.Id).OrderBy(b => b.Date.Day).ToList();
            for (int i = 0; i < dates.Count; i++)
            {
                var b = dates[i];
                var v = w.City.Find(b.VenueId);
                int forecast = t.Forecast[b.Id];
                bool leeds = i == 1;
                s.Gigs.Add(new GigRecord
                {
                    Id = 9100 + i, BookingId = b.Id, VenueId = v.Id, Date = b.Date, Capacity = v.Capacity, Fee = 300, Costs = 100, Merch = 50,
                    Attendance = leeds ? System.Math.Max(forecast * 2, forecast + 40) : forecast, NewFans = 10,
                    SongKeys = new List<string> { "a", "b", i % 2 == 0 ? "c" : "d" },
                    SongReactions = new List<double> { 0.5, 0.8, i == 0 ? 0.99 : 0.3 },
                });
                b.Status = BookingStatus.Played;
            }

            var sum = c.TourSummary(s, t.Id);
            Assert.That(sum.Nights.Count, Is.EqualTo(Route.Length));
            Assert.That(sum.Money, Is.EqualTo(Route.Length * 250));
            Assert.That(sum.Fans, Is.EqualTo(Route.Length * 10));
            Assert.That(sum.Surprise?.City.Id, Is.EqualTo("leeds"));
            Assert.That(sum.Standout, Is.EqualTo("b"), "c's one great night isn't a tour's worth");
            Assert.That(sum.FirstCities.Select(x => x.Id), Does.Not.Contain("manchester").And.Contain("glasgow"));
            Assert.That(sum.FirstCountries, Is.Empty, "all at home");

            var next = s.Clone();
            next.Today = t.Last.AddDays(1);
            c.TourEnds(next);
            var m = next.Inbox.Single(x => x.TourId == t.Id);
            Assert.That(m.Body, Does.Contain("Leeds"));
            Assert.That(c.PastTours(next).Single().Id, Is.EqualTo(t.Id));
        }

        [Test]
        public void ATourTheBandCantPayForIsNotBookedAtAll()
        {
            var (w, c, s) = Band(0);
            var start = s.Today.AddDays(Career.TourLeadMin + 2);
            var plan = c.PlanTour(s, start, Route, false);
            var o = c.BookTour(s, start, Route, false);
            if (plan.Stops.All(x => x.Venue != null && x.Answer.Estimate.Deal.Kind == DealKinds.Flat)) Assert.Inconclusive("every date is a pub");
            Assert.That(o.Value.Booked, Is.False);
            Assert.That(o.State.Bookings, Is.Empty);
            Assert.That(o.State.Tours, Is.Empty);
        }
    }
}
