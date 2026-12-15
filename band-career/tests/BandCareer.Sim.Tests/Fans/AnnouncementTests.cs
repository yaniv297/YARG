using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>FANS-devotion T92: announcements, anticipation and comebacks.</summary>
    public class AnnouncementTests
    {
        /// <summary>A band last seen on stage five years ago: its fans are dormant; its best record peaked at this popularity.</summary>
        private static CareerState Away(Career c, SceneFans fans, double peakPopularity, int years = 5)
        {
            var s = TestWorld.NewBand(c);
            s.Today = new GameDate(364 * (years + 1));
            s.LastGigDate = new GameDate(364);
            s.Fans["punk"] = fans;
            s.Recordings.Add(new Recording { Id = s.TakeId(), SongKey = "loud", PeakPopularity = peakPopularity });
            return s;
        }

        private static SceneFans Beloved() => new SceneFans { DevotedDormant = 800, EstablishedDormant = 400, CasualDormant = 200 };
        private static SceneFans Forgotten() => new SceneFans { CasualDormant = 1400 };

        [Test]
        public void ABelovedBandBackAfterFiveYearsWakesFarMoreThanAForgottenOne()
        {
            var c = TestWorld.Career();
            var beloved = c.Announce(Away(c, Beloved(), 80), AnnouncementKind.Tour);
            var forgotten = c.Announce(Away(c, Forgotten(), 10), AnnouncementKind.Tour);
            TestContext.WriteLine($"beloved woke {beloved.Value.Woken} (pent-up {beloved.Value.Announcement.PentUp:0.00}); forgotten woke {forgotten.Value.Woken} (pent-up {forgotten.Value.Announcement.PentUp:0.00})");
            Assert.That(beloved.Value.Announcement.PentUp, Is.GreaterThan(0.2));
            Assert.That(forgotten.Value.Announcement.PentUp, Is.LessThan(0.02), "absence alone builds no anticipation");
            Assert.That(beloved.Value.Woken, Is.GreaterThan(5 * forgotten.Value.Woken + 50));
            Assert.That(beloved.State.Inbox.Last().Kind, Is.EqualTo("announcement"));
        }

        [Test]
        public void ARepeatAnnouncementAddsNothing()
        {
            var c = TestWorld.Career();
            var first = c.Announce(Away(c, Beloved(), 80), AnnouncementKind.Tour);
            var again = c.Announce(first.State, AnnouncementKind.Tour);
            Assert.That(again.Value.New, Is.False);
            Assert.That(again.State, Is.SameAs(first.State), "nothing changes");
        }

        [Test]
        public void AnAnnouncementWithNothingBehindItExpires()
        {
            var c = TestWorld.Career();
            var s = c.Announce(Away(c, Beloved(), 80), AnnouncementKind.Tour).State;
            int end = s.Today.Day + c.Tuning.Fans.AnnounceExpireDays + 14;
            for (int i = 0; i < 400 && s.Today.Day < end; i++) s = c.Continue(s).State;
            Assert.That(s.Announcements.Single().Expired, Is.True);
        }

        [Test]
        public void AnAnnouncedComebackTourRaisesTicketDemand()
        {
            var c = TestWorld.Career();
            var before = Away(c, Beloved(), 80);
            var after = c.Announce(before, AnnouncementKind.Tour).State;
            var venue = c.World.City.Venues.OrderByDescending(v => v.Capacity).First();
            var date = before.Today.AddDays(21);
            int demandBefore = Attendance.Compute(c.World, before, venue, date, true).Demand;
            int demandAfter = Attendance.Compute(c.World, after, venue, date, true).Demand;
            Assert.That(demandAfter, Is.GreaterThan(demandBefore * 1.3), "woken fans plus the comeback's pull");
        }
    }
}
