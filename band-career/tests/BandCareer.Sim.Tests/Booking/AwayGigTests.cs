using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>The road, first step (2026-12-20): gigs in other cities. Home stays exactly as it was.</summary>
    public class AwayGigTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static World LiveWorld() =>
            WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"), null,
                Enumerable.Empty<LibrarySong>(), Live("publications.json"), null, null, null, null, null,
                new[] { Live("cities/manchester.json"), Live("cities/glasgow.json"), Live("cities/dublin.json") });

        [Test]
        public void AwayVenuesAreFoundCostTravelAndDrawFewerOfTheBandsFans()
        {
            var w = LiveWorld();
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, new GameDate(0), Enumerable.Empty<LibrarySong>());
            foreach (var scene in w.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = 300, Devoted = 40 };

            var manchester = w.AllCities.Single(x => x.Id == "manchester");
            var away = manchester.Venues.Where(v => v.Capacity >= 150 && v.Capacity <= 400).OrderBy(v => v.Capacity).First();
            var home = w.City.Venues.OrderBy(v => System.Math.Abs(v.Capacity - away.Capacity)).First();
            Assert.That(w.City.Venue(away.Id), Is.SameAs(away), "a venue anywhere is found from home");
            Assert.That(w.IsAway(away) && !w.IsAway(home));

            Assert.That(w.RoadKm(manchester), Is.InRange(250, 400));
            Assert.That(w.TravelCost(away), Is.GreaterThan(100));
            Assert.That(w.TravelCost(w.LeadDaysMin(away) > 0 ? w.City.Find(home.Id) : home), Is.EqualTo(0));
            var dublin = w.AllCities.Single(x => x.Id == "dublin").Venues[0];
            Assert.That(w.TravelCost(dublin), Is.GreaterThan(w.TravelCost(away)), "another country costs a crossing");
            Assert.That(w.LeadDaysMin(away), Is.EqualTo(w.Tuning.Tiers.LeadDaysMin[away.Tier - 1] + World.AwayLeadDays));

            var there = Attendance.Compute(w, s, away, new GameDate(30), true);
            var here = Attendance.Compute(w, s, home, new GameDate(30), true);
            Assert.That(there.Demand, Is.LessThan(here.Demand), "the band's fans are at home");
            Assert.That(there.Demand, Is.GreaterThan(0), "the regulars and a few keen fans come");

            // Fans who live in Manchester come to a gig there, and no longer to one in London.
            s.FansAway["manchester"] = w.Scenes.ToDictionary(x => x.Id, x => 150.0);
            Assert.That(Attendance.Compute(w, s, away, new GameDate(30), true).Demand, Is.GreaterThan(there.Demand));
            Assert.That(Attendance.Compute(w, s, home, new GameDate(30), true).Demand, Is.LessThan(here.Demand));
        }
    }
}
