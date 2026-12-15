using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>FANS-devotion T89: engagement, dormancy and reach.</summary>
    public class FanEngagementTests
    {
        private static CareerState WithFans(Career c)
        {
            var s = TestWorld.NewBand(c);
            s.Fans["punk"] = new SceneFans
            {
                Casual = 2000, Established = 600, Devoted = 200,
                ElsewhereCasual = 4000, ElsewhereEstablished = 1200, ElsewhereDevoted = 400,
            };
            return s;
        }

        private static CareerState Until(Career c, CareerState s, int day)
        {
            for (int i = 0; i < 5000 && s.Today.Day < day; i++) s = c.Continue(s).State;
            return s;
        }

        private static double LostShare(SceneFans f, System.Func<SceneFans, int> tierNow, int start) => 1 - tierNow(f) / (double) start;

        [Test]
        public void EighteenMonthsBetweenReleasesLosesAlmostNobody()
        {
            var c = TestWorld.Career();
            var s = Until(c, WithFans(c), 7 * 78);
            var f = s.Fans["punk"];
            Assert.That(f.AllDevoted, Is.GreaterThan(0.97 * 600), "devoted fans are still fans");
            Assert.That(f.AllEstablished, Is.GreaterThan(0.85 * 1800), "established fans mostly still fans");
            Assert.That(f.Casual + f.CasualDormant + f.ElsewhereCasual + f.ElsewhereCasualDormant, Is.GreaterThan(0.7 * 6000), "only some casual fans moved on");
        }

        [Test]
        public void TenSilentYearsLeaveMostDevotedFansAttachedButFewCasualOnes()
        {
            var c = TestWorld.Career();
            var s = Until(c, WithFans(c), 7 * 52 * 10);
            var f = s.Fans["punk"];
            int casual = f.Casual + f.CasualDormant + f.ElsewhereCasual + f.ElsewhereCasualDormant;
            Assert.That(f.AllDevoted, Is.GreaterThan(0.75 * 600), "a substantial majority of devoted fans remain attached");
            Assert.That(casual, Is.LessThan(0.35 * 6000), "most casual fans have moved on");
            Assert.That(f.AllDormant, Is.GreaterThan(f.Everywhere / 2), "and the ones left are mostly dormant: a comeback has someone to wake");
            Assert.That(f.Lost + f.ElsewhereLost, Is.GreaterThan(0));
        }

        [Test]
        public void ALondonGigWakesLondonFansOnly()
        {
            int[] Run(bool gigs)
            {
                var c = TestWorld.Career();
                var s = TestWorld.NewBand(c);
                s.Fans["punk"] = new SceneFans { CasualDormant = 3000, ElsewhereCasualDormant = 3000 };
                for (int week = 0; week < 8; week++)
                {
                    int monday = s.Today.Day + 7 - s.Today.Day % 7;
                    if (gigs) s.Gigs.Add(new GigRecord { Id = 9000 + week, VenueId = "punk-pub", Date = new GameDate(monday - 2), SongKeys = { "loud" } });
                    s = Until(c, s, monday + 1);
                }

                return new[] { s.Fans["punk"].Casual, s.Fans["punk"].ElsewhereCasual };
            }

            var quiet = Run(false);
            var touring = Run(true);
            Assert.That(touring[0], Is.GreaterThan(quiet[0] + 300), "London fans heard about the gigs and woke up");
            Assert.That(touring[1], Is.EqualTo(quiet[1]), "fans elsewhere never heard about a London gig");
        }
    }
}
