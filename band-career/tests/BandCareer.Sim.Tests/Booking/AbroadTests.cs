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
        public void EveryFestivalIsNearACityInItsOwnCountry()
        {
            var w = LiveWorld();
            foreach (var f in w.Festivals)
                Assert.That(C(w, f.CityId).Country ?? "GB", Is.EqualTo(f.Country), f.Id);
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
