using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>Live standing by place (2026-12-21).</summary>
    public class LiveStandingTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static World LiveWorld()
        {
            var dir = Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", "cities");
            var others = Directory.GetFiles(dir, "*.json").Where(f => Path.GetFileName(f) != "london.json").Select(File.ReadAllText).ToList();
            return WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"), null,
                Enumerable.Empty<LibrarySong>(), Live("publications.json"), null, null, null, null, null, others);
        }

        private static CityDef C(World w, string id) => w.AllCities.Single(c => c.Id == id);

        [Test]
        public void AGreatNightLiftsItsCityMostNearbyCitiesALittleAndFarOnesHardlyAtAll()
        {
            var w = LiveWorld();
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, new GameDate(0), Enumerable.Empty<LibrarySong>());
            var mcr = C(w, "manchester").Venues.OrderBy(v => v.Capacity).First();
            var before = Attendance.Compute(w, s, mcr, s.Today.AddDays(30), true).Attendance;
            for (int i = 0; i < 3; i++) c.MoveLiveStanding(s, mcr, 0.8, 1, true, false);

            double here = Career.LiveStanding(s, "manchester"), leeds = Career.LiveStanding(s, "leeds"), paris = Career.LiveStanding(s, "paris");
            Assert.That(here, Is.GreaterThan(0.4));
            Assert.That(leeds, Is.GreaterThan(0).And.LessThan(here));
            Assert.That(paris, Is.LessThan(leeds));
            Assert.That(Career.LiveStandingWords(here), Is.Not.Null);
            Assert.That(Attendance.Compute(w, s, mcr, s.Today.AddDays(30), true).Attendance, Is.GreaterThanOrEqualTo(before));

            // A bad night hurts its own city only.
            c.MoveLiveStanding(s, mcr, -0.8, 0.2, false, false);
            Assert.That(Career.LiveStanding(s, "manchester"), Is.LessThan(here));
            Assert.That(Career.LiveStanding(s, "leeds"), Is.EqualTo(leeds));

            // It fades without gigs.
            for (int i = 0; i < 300; i++)
            {
                s = s.Clone();
                s.Today = s.Today.AddDays(7);
                c.RoadWeek(s);
            }

            Assert.That(Career.LiveStanding(s, "leeds"), Is.EqualTo(0));
        }
    }
}
