using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>T137: someone who has just discovered the band is keener than a casual fan of two years.</summary>
    public class KeenFansTests
    {
        private static int Casuals(Career c, CareerState s, int days) =>
            Attendance.Compute(c.World, s, c.World.City.Venue("punk-pub"), s.Today.AddDays(days), true).Count(CrowdGroup.Casual);

        private static CareerState Band(Career c, double keen)
        {
            var s = TestWorld.NewBand(c);
            s.Fans["punk"] = new SceneFans { Casual = 60 };
            if (keen > 0) s.Keen["punk"] = keen;
            return s;
        }

        [Test]
        public void NewFansComeMoreReadilyThanLongTimeCasualOnes()
        {
            var c = TestWorld.Career();
            Assert.That(Casuals(c, Band(c, 60), 2), Is.GreaterThan(Casuals(c, Band(c, 0), 2) * 1.4));
        }

        [Test]
        public void TheyStayKeenForWeeksThenSettle()
        {
            var c = TestWorld.Career();
            var s = Band(c, 60);
            int plain = Casuals(c, Band(c, 0), 2), now = Casuals(c, s, 2), month = Casuals(c, s, 30), year = Casuals(c, s, 365);
            Assert.That(month, Is.LessThan(now).And.GreaterThan((now + plain) / 2), "a month later most are still keen");
            Assert.That(year, Is.EqualTo(plain).Within(1));
        }

        [Test]
        public void NeverMoreKeenFansThanCasualFans()
        {
            var c = TestWorld.Career();
            Assert.That(Casuals(c, Band(c, 5000), 2), Is.EqualTo(Casuals(c, Band(c, 60), 2)));
        }

        [Test]
        public void FansWonAtAGigAreKeen()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            s = c.RequestBooking(s, "punk-pub", c.BookingDates(s, "punk-pub").First()).State;
            for (int i = 0; i < 80 && c.GigToday(s) == null; i++) s = c.Continue(s).State;
            var plan = new GigPlan { BookingId = c.GigToday(s).Id };
            plan.Slots.Add(new SlotPlan { SongKey = "loud", Mode = SlotMode.Play });
            var o = c.PlayGig(s, plan, new[] { new RawSlotResult { SongKey = "loud", BestHumanPercent = 1, BestHumanFullCombo = true } }, false);
            int won = o.Value.Fans.Single(f => f.SceneId == "punk").NewCasual;
            Assert.That(won, Is.GreaterThan(0));
            Assert.That(o.State.Keen["punk"], Is.EqualTo(won).Within(0.001));
        }
    }
}
