using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>Touring abroad, step one (2026-12-20): Europe by van, seas only where there's sea.</summary>
    public class AbroadTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static World LiveWorld()
        {
            var dir = Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", "cities");
            var others = Directory.GetFiles(dir, "*.json").Where(f => Path.GetFileName(f) != "london.json").Select(File.ReadAllText).ToList();
            var w = WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"), null,
                Enumerable.Empty<LibrarySong>(), Live("publications.json"), null, null, Live("real_artists.json"), null, null, others);
            w.SetFestivals(FestivalFile.Parse(Live("festivals.json")));
            w.Borders = BordersData.Parse(Live("borders.json"));
            w.Flights = FlightData.Parse(Live("flights.json"));
            return w;
        }

        private static CityDef C(World w, string id) => w.AllCities.Single(c => c.Id == id);

        [Test]
        public void TheMainlandIsOneSeaAwayAndItsBordersAreJustRoads()
        {
            var w = LiveWorld();
            Assert.That(w.AllCities.Count(c => w.LandOf(c) == "europe"), Is.GreaterThanOrEqualTo(11));
            Assert.That(w.LandOf(C(w, "belfast")), Is.EqualTo("ireland"));
            Assert.That(w.Seas(w.City, C(w, "paris")), Is.EqualTo(1));
            Assert.That(w.Seas(C(w, "paris"), C(w, "brussels")), Is.EqualTo(0), "no sea between France and Belgium");
            Assert.That(w.Seas(C(w, "belfast"), C(w, "dublin")), Is.EqualTo(0));
            Assert.That(w.Seas(C(w, "dublin"), C(w, "paris")), Is.EqualTo(2));
            Assert.That(w.Seas(w.City, C(w, "manchester")), Is.EqualTo(0));

            int Cost(string id) => w.TravelCost(C(w, id).Venues[0]);
            Assert.That(Cost("brussels"), Is.GreaterThan(Cost("bristol")), "the Channel costs");
            Assert.That(Cost("madrid"), Is.GreaterThan(Cost("berlin")));
            Assert.That(Cost("madrid"), Is.GreaterThan(Cost("paris") * 2), "two days' drive each way");

            Assert.That(Attendance.TravelShare(w, C(w, "manchester")), Is.EqualTo(1));
            Assert.That(Attendance.TravelShare(w, C(w, "paris")), Is.LessThan(1));
            Assert.That(Attendance.TravelShare(w, C(w, "madrid")), Is.LessThan(Attendance.TravelShare(w, C(w, "paris"))));
        }

        [Test]
        public void EveryFestivalIsNearACityInItsOwnCountryWhenThereIsOne()
        {
            var w = LiveWorld();
            foreach (var f in w.Festivals.Where(f => w.AllCities.Any(c => (c.Country ?? "GB") == f.Country)))
                Assert.That(C(w, f.CityId).Country ?? "GB", Is.EqualTo(f.Country), f.Id);
        }

        [Test]
        public void FestivalsRunInTheYearsTheyReallyRan()
        {
            var w = LiveWorld();
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, new GameDate(0), Enumerable.Empty<LibrarySong>());
            Assert.That(w.Festivals.Count(f => f.Country != "GB" && f.Country != "IE"), Is.GreaterThan(100), "the mainland's festivals are in");
            Assert.That(w.Festival("t-in-the-park").Runs(2016), Is.True);
            Assert.That(w.Festival("t-in-the-park").Runs(2017), Is.False);
            Assert.That(c.NextEdition(s, "monsters-of-rock"), Is.Null, "over before 2001");
            Assert.That(c.NextEdition(s, "download"), Is.Null, "2003 is too far off to have heard of it in 2001");
            Assert.That(c.CantApply(s, "monsters-of-rock"), Is.EqualTo("It isn't running any more."));

            var later = s.Clone();
            later.Today = new GameDate(400); // February 2002
            Assert.That(c.NextEdition(later, "download")?.Year, Is.EqualTo(2003));

            var gap = s.Clone();
            gap.Today = new GameDate((int) (new System.DateTime(2012, 2, 1) - new System.DateTime(2001, 1, 1)).TotalDays);
            Assert.That(c.NextEdition(gap, "sonisphere-uk")?.Year, Is.EqualTo(2014), "back after two years off");
        }

        [Test]
        public void AFestivalAbroadIsPaidForToItsOwnField()
        {
            var w = LiveWorld();
            var f = w.Festival("nova-rock");
            Assert.That(f.CityId, Is.Not.Null);
            int field = w.TravelCost(f.Stages[0].Venue);
            Assert.That(field, Is.GreaterThan(w.TravelCost(C(w, "prague").Venues[0])), "Burgenland is further than Prague");
            Assert.That(w.Abroad(f.Site), Is.True);
            Assert.That(World.CountryName(f.Country), Is.EqualTo("Austria"));
        }

        [Test]
        public void AFestivalAbroadCountsTheFansOverThereMoreThanThoseAtHome()
        {
            var w = LiveWorld();
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, new GameDate(0), Enumerable.Empty<LibrarySong>());
            foreach (var scene in w.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = 300, Devoted = 40 };
            var hellfest = w.Festival("hellfest");
            double alone = c.FestivalReach(s, hellfest);

            var europe = s.Clone();
            europe.FansAway["paris"] = w.Scenes.ToDictionary(x => x.Id, x => 300.0);
            var home = s.Clone();
            home.FansAway["manchester"] = w.Scenes.ToDictionary(x => x.Id, x => 300.0);
            Assert.That(c.FestivalReach(europe, hellfest) - alone, Is.GreaterThan(2 * (c.FestivalReach(home, hellfest) - alone)));
            Assert.That(c.FestivalReach(home, w.Festival("download")), Is.GreaterThan(c.FestivalReach(home, hellfest)), "the same metal crowd, but at home");
        }

        private static GameDate On(int year, int month, int day) => new GameDate((int) (new System.DateTime(year, month, day) - new System.DateTime(2001, 1, 1)).TotalDays);

        [Test]
        public void ThePapersFollowTheYears()
        {
            var w = LiveWorld();
            var paris = C(w, "paris").Venues[0];
            var prague = C(w, "prague").Venues[0];
            Assert.That(w.Papers(C(w, "manchester").Venues[0], On(2022, 6, 1)), Is.Null, "none at home");
            Assert.That(w.Papers(paris, On(2010, 6, 1)), Is.Null, "nothing to do in the EU before Brexit");
            Assert.That(w.Papers(prague, On(2002, 6, 1)), Is.Null, "the Czech Republic let short artistic visits in");
            var vienna = w.Borders.Rule("AT", new System.DateTime(2022, 6, 1));
            Assert.That(vienna.WorkPermit && vienna.LeadDays > 0 && World.PapersCost(vienna) > 0, "Austria after Brexit");
            var hungary = w.Borders.Rule("HU", new System.DateTime(2002, 6, 1));
            Assert.That(World.PapersCost(hungary), Is.EqualTo(World.UnknownPermitCost), "a permit with no known fee");

            Assert.That(w.Borders.Currency("FR", new System.DateTime(2001, 6, 1)).Code, Is.EqualTo("FRF"));
            Assert.That(w.Borders.Currency("FR", new System.DateTime(2002, 6, 1)).Code, Is.EqualTo("EUR"));
            Assert.That(w.Borders.Rate("FR", 2002), Is.InRange(1.4, 1.8));
            Assert.That(w.Borders.Rate("FR", 2029), Is.EqualTo(w.Borders.Rate("FR", 2025)), "the last rate carries on");
        }

        [Test]
        public void AFestivalAbroadAfterBrexitCarriesItsPapers()
        {
            var w = LiveWorld();
            var f = w.Festivals.First(x => x.Country == "AT");
            var stage = f.Stages[0].Venue;
            var day = On(2022, 6, 18);
            Assert.That(w.PapersCost(stage, day), Is.GreaterThan(0));
            Assert.That(w.PapersCost(stage, On(2015, 6, 18)), Is.EqualTo(0));
        }

        [Test]
        public void SpainsPapersHoldUpATourBookedTooSoonIn2021()
        {
            var w = LiveWorld();
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, On(2021, 3, 1), Enumerable.Empty<LibrarySong>());
            foreach (var scene in w.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = 300, Devoted = 40 };
            string[] route = { "barcelona", "madrid" };
            foreach (var id in route) s.FansAway[id] = w.Scenes.ToDictionary(x => x.Id, x => 300.0);
            s.Funds = 20000;
            var soon = c.PlanTour(s, s.Today.AddDays(Career.TourLeadMin + 1), route, false);
            Assert.That(soon.Stops[0].Problem, Does.StartWith("The papers for Spain take"));
            Assert.That(soon.Stops[0].Papers, Is.GreaterThan(0));
            Assert.That(soon.Stops[1].Papers, Is.EqualTo(0), "paid once a country");
            var later = c.PlanTour(s, s.Today.AddDays(60), route, false);
            Assert.That(later.Stops[0].Problem, Is.Null.Or.Not.StartWith("The papers"));
            Assert.That(later.Papers, Is.EqualTo(soon.Stops[0].Papers));

            var dates = c.BookingDates(s, C(w, "madrid").Venues[0].Id);
            int lead = w.Borders.Rule("ES", s.Today.Calendar).LeadDays;
            Assert.That(dates.All(d => d.DaysSince(s.Today) >= lead), "a single date abroad waits for the papers too");
        }

        [Test]
        public void AmericaIsraelAndIcelandAreAFlightAway()
        {
            var w = LiveWorld();
            var ny = C(w, "new-york");
            Assert.That(w.AirLand(ny) && w.AirLand(C(w, "tel-aviv")), Is.True);
            Assert.That(w.AirLand(C(w, "paris")) || w.AirLand(C(w, "dublin")), Is.False);
            Assert.That(w.FlyBetween(w.City, ny) && !w.FlyBetween(ny, C(w, "boston")), Is.True);

            int Trip(string id, int year) => w.TravelCost(C(w, id).Venues[0], On(year, 6, 1));
            Assert.That(Trip("new-york", 2005), Is.GreaterThan(2 * Trip("madrid", 2005)), "five return flights and hired gear");
            Assert.That(Trip("new-york", 2025), Is.GreaterThan(Trip("new-york", 2005)), "dearer flights and bag fees");
            Assert.That(Trip("omaha", 2010), Is.GreaterThan(Trip("new-york", 2010)), "no direct flight");
            Assert.That(Attendance.TravelShare(w, ny), Is.LessThan(Attendance.TravelShare(w, C(w, "madrid"))), "few fans fly");

            var airwaves = w.Festivals.FirstOrDefault(f => f.Country == "IS");
            Assert.That(airwaves, Is.Not.Null, "Iceland's festivals are in");
            Assert.That(w.TravelCost(airwaves.Stages[0].Venue, On(2010, 6, 1)), Is.GreaterThan(World.FlyingParty * w.Fare(airwaves.Site, 2010)), "priced by the flights to Reykjavik");
        }

        [Test]
        public void ATourOfAmericaFliesInAndOutAndWaitsForTheVisas()
        {
            var w = LiveWorld();
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, On(2010, 1, 4), Enumerable.Empty<LibrarySong>());
            foreach (var scene in w.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = 300, Devoted = 40 };
            string[] route = { "new-york", "philadelphia", "washington-dc", "boston" };
            foreach (var id in route) s.FansAway[id] = w.Scenes.ToDictionary(x => x.Id, x => 300.0);
            s.Funds = 50000;
            int lead = w.Borders.Rule("US", s.Today.Calendar).LeadDays;
            Assert.That(lead, Is.GreaterThan(Career.TourLeadMin));
            Assert.That(Career.TourLeadMax, Is.GreaterThan(lead), "there's a start date after the visas");

            var soon = c.PlanTour(s, s.Today.AddDays(Career.TourLeadMin + 1), route, false);
            Assert.That(soon.Stops[0].Problem, Does.StartWith("The papers for the United States take"));
            var plan = c.PlanTour(s, s.Today.AddDays(lead + 7), route, false);
            Assert.That(plan.Stops[0].Papers, Is.GreaterThan(0));
            Assert.That(plan.Stops[0].Travel, Is.GreaterThan(plan.Stops[1].Travel), "the flight in");
            Assert.That(plan.Stops[3].Travel, Is.GreaterThan(plan.Stops[2].Travel), "the flight home");
            Assert.That(plan.Stops.All(x => x.Venue != null), string.Join("; ", plan.Stops.Select(x => x.Problem)));
        }

        [Test]
        public void NoAmericanActAsksABandNobodyThereHasHeard()
        {
            var w = LiveWorld();
            w.RoadLines = RoadOfferLines.Parse(Live("road_offers.json"));
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, new GameDate(365 * 8), Enumerable.Empty<LibrarySong>());
            foreach (var scene in w.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = scene.Id == "indie" ? 2500 : 200, Devoted = 300 };
            var pub = w.City.Venues.OrderBy(v => v.Capacity).First();
            for (int i = 0; i < 30; i++) s.Gigs.Add(new GigRecord { Id = 1000 + i, VenueId = pub.Id, Date = new GameDate(365 * 8 - 100 + i), Attendance = 50, Capacity = pub.Capacity });
            foreach (var a in w.RealArtists.Where(a => a.Scene == "indie"))
                s.MusicWorld.Artists[a.Key] = new WorldArtist { Active = true, Heat = 0.5 };
            for (int i = 0; i < 300; i++)
            {
                s = s.Clone();
                s.Today = s.Today.AddDays(7);
                c.RoadWeek(s);
                foreach (var o in s.RoadOffers.Where(o => o.IsOpen && !c.OfferAbroad(o))) o.Status = OfferStatus.Declined;
            }

            Assert.That(s.RoadOffers.Where(o => o.Kind == RoadOfferKinds.Support && c.OfferAbroad(o)), Is.Empty, "big in London, unknown in America");
        }

        [Test]
        public void AnAmericanActTakesTheBandOnItsTourOverThere()
        {
            var w = LiveWorld();
            w.RoadLines = RoadOfferLines.Parse(Live("road_offers.json"));
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, new GameDate(365 * 8), Enumerable.Empty<LibrarySong>());
            // T171: its records have won it fans away from London, some of them in America.
            foreach (var scene in w.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = scene.Id == "indie" ? 2500 : 200, Devoted = 300, ElsewhereCasual = scene.Id == "indie" ? 3000 : 0 };
            var pub = w.City.Venues.OrderBy(v => v.Capacity).First();
            for (int i = 0; i < 30; i++) s.Gigs.Add(new GigRecord { Id = 1000 + i, VenueId = pub.Id, Date = new GameDate(365 * 8 - 100 + i), Attendance = 50, Capacity = pub.Capacity });
            foreach (var a in w.RealArtists.Where(a => a.Scene == "indie"))
                s.MusicWorld.Artists[a.Key] = new WorldArtist { Active = true, Heat = 0.5 };
            s.Funds = 20000;
            Assert.That(w.City.Elsewhere.Where(x => x.Country == "US").Sum(x => c.FansKnownIn(s, x)), Is.GreaterThanOrEqualTo(Career.SupportAbroadMinThere));

            RoadOffer offer = null;
            for (int i = 0; i < 300 && offer == null; i++)
            {
                s = s.Clone();
                s.Today = s.Today.AddDays(7);
                c.RoadWeek(s);
                foreach (var o in s.RoadOffers.Where(o => o.IsOpen && (o.Kind != RoadOfferKinds.Support || !c.OfferAbroad(o)))) o.Status = OfferStatus.Declined;
                offer = s.RoadOffers.FirstOrDefault(o => o.IsOpen && o.Kind == RoadOfferKinds.Support && c.OfferAbroad(o));
            }

            Assert.That(offer, Is.Not.Null, "an American act asked");
            var act = w.RealArtist(offer.ArtistKey);
            Assert.That(act.KnownIn, Has.Some.EqualTo("us").Or.Some.EqualTo("worldwide"));
            Assert.That(offer.Dates.Count, Is.InRange(5, 8));
            Assert.That(offer.Dates.All(d => w.CountryOf(w.City.Find(d.VenueId)) == "US"));
            var rule = w.Papers(w.City.Find(offer.Dates[0].VenueId), offer.Dates[0].Date);
            Assert.That(rule?.WorkPermit, Is.True, "visas");
            Assert.That(offer.Dates[0].Date.DaysSince(offer.Closes), Is.GreaterThanOrEqualTo(rule.LeadDays), "time for the visas after saying yes");
            var said = s.Inbox.Single(m => m.RoadOfferId == offer.Id);
            Assert.That(said.Title + said.Body, Does.Not.Contain("{"));
            Assert.That(said.Body, Does.Contain(act.Name).And.Contain("visas"));

            // Cheaper than going alone: no hired gear, and the act pays something.
            int travel = offer.Dates.Sum(d => d.Travel), fee = offer.Dates.Sum(d => d.Fee);
            Assert.That(fee, Is.GreaterThan(0));
            Assert.That(travel - fee, Is.LessThan(12000));

            var accepted = c.AcceptRoadOffer(s, offer.Id);
            Assert.That(accepted.Value.Accepted, accepted.Value.Problem);
            var dates = accepted.State.Bookings.Where(b => b.TourId == accepted.Value.Tour.Id).ToList();
            Assert.That(dates.All(b => b.Supporting == offer.ArtistKey));
            var venue = w.City.Find(dates[0].VenueId);
            var full = Attendance.Compute(w, accepted.State, venue, dates[0].Date, true);
            Assert.That(full.Attendance, Is.GreaterThanOrEqualTo((int) (venue.Capacity * 0.85)), "their crowd over there");
        }

        [Test]
        public void ATourCanCrossTheChannel()
        {
            var w = LiveWorld();
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, new GameDate(0), Enumerable.Empty<LibrarySong>());
            foreach (var scene in w.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = 300, Devoted = 40 };
            string[] route = { "paris", "brussels", "amsterdam", "berlin" };
            foreach (var id in route) s.FansAway[id] = w.Scenes.ToDictionary(x => x.Id, x => 150.0);
            s.Funds = 20000;
            var plan = c.PlanTour(s, s.Today.AddDays(Career.TourLeadMin + 2), route, false);
            Assert.That(plan.Stops.All(x => x.Venue != null), string.Join("; ", plan.Stops.Select(x => x.Problem)));
            Assert.That(plan.Stops[0].Travel, Is.GreaterThan(plan.Stops[1].Travel), "the first date crosses the Channel");
            Assert.That(plan.Stops[3].DayOffBefore, "Amsterdam to Berlin is a long drive");
            Assert.That(c.BookTour(s, plan.Start, route, false).Value.Booked);
        }
    }
}
