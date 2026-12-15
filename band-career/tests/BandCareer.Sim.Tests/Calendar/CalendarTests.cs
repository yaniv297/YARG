using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class CalendarTests
    {
        private static CareerState WithGig(CareerState s, int day, BookingStatus status = BookingStatus.Booked, int id = 1)
        {
            s.Bookings.Add(new Booking { Id = id, VenueId = "punk-pub", Date = new GameDate(day), BookedOn = s.Today, Status = status });
            return s;
        }

        [Test] public void WithNoGigContinueRunsTheMaxDaysAndReportsAWeekPassed()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            var r = c.Continue(s);
            Assert.That(r.Value.DaysAdvanced, Is.EqualTo(c.Tuning.Calendar.ContinueMaxDays));
            Assert.That(r.Value.Reason, Is.EqualTo(StopReason.WeekPassed));
            Assert.That(r.Value.BookingId, Is.Null);
            Assert.That(r.State.Today.Day, Is.EqualTo(s.Today.Day + c.Tuning.Calendar.ContinueMaxDays));
        }

        [Test] public void ContinueDoesNotChangeTheStateItWasGiven()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            var before = s.ToJson();
            c.Continue(s);
            Assert.That(s.ToJson(), Is.EqualTo(before));
        }

        [Test] public void ContinueStopsOnTheFirstGigDay()
        {
            var c = TestWorld.Career();
            var s = WithGig(TestWorld.NewBand(c), 3, id: 7);
            var r = c.Continue(s);
            Assert.That(r.Value.Reason, Is.EqualTo(StopReason.GigDay));
            Assert.That(r.Value.DaysAdvanced, Is.EqualTo(3));
            Assert.That(r.Value.BookingId, Is.EqualTo(7));
            Assert.That(r.State.Today.Day, Is.EqualTo(3));
            Assert.That(c.GigToday(r.State).Id, Is.EqualTo(7));
        }

        [Test] public void ContinueCanNeverPassABookedGig()
        {
            var c = TestWorld.Career();
            var s = WithGig(WithGig(TestWorld.NewBand(c), 2, id: 1), 5, id: 2);
            var r = c.Continue(s);
            Assert.That(r.State.Today.Day, Is.EqualTo(2));
            var again = c.Continue(r.State);
            Assert.That(again.State.Today.Day, Is.EqualTo(2));
        }

        [Test] public void OnAGigDayContinueDoesNotMove()
        {
            var c = TestWorld.Career();
            var s = WithGig(TestWorld.NewBand(c), 0, id: 4);
            var r = c.Continue(s);
            Assert.That(r.Value.DaysAdvanced, Is.EqualTo(0));
            Assert.That(r.Value.Reason, Is.EqualTo(StopReason.GigToday));
            Assert.That(r.Value.BookingId, Is.EqualTo(4));
            Assert.That(r.State.Today, Is.EqualTo(s.Today));
        }

        [Test] public void GigWithinTheWeekLimitStopsEarlyButOneBeyondItDoesNot()
        {
            var c = TestWorld.Career();
            int max = c.Tuning.Calendar.ContinueMaxDays;
            var far = c.Continue(WithGig(TestWorld.NewBand(c), max + 3));
            Assert.That(far.Value.Reason, Is.EqualTo(StopReason.WeekPassed));
            var exact = c.Continue(WithGig(TestWorld.NewBand(c), max));
            Assert.That(exact.Value.Reason, Is.EqualTo(StopReason.GigDay));
        }

        [Test] public void PlayedAndCancelledGigsDoNotStopContinue()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            WithGig(s, 2, BookingStatus.Played, 1);
            WithGig(s, 3, BookingStatus.Cancelled, 2);
            Assert.That(c.Continue(s).Value.Reason, Is.EqualTo(StopReason.WeekPassed));
            Assert.That(c.GigToday(s), Is.Null);
        }

        [Test] public void BuzzFadesOnMondaysOnlyAndFansNeverChange()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            s.Buzz = 0.8;
            s.FansIn("punk").Devoted = 12;
            s.FansIn("punk").Casual = 30;
            // day 0 is a Monday; a 7-day Continue crosses exactly one Monday (day 7)
            var r = c.Continue(s);
            Assert.That(r.State.Buzz, Is.EqualTo(0.8 * c.Tuning.Calendar.BuzzWeeklyDecay).Within(1e-9));
            Assert.That(r.State.Fans["punk"].Total + r.State.Fans["punk"].Lost, Is.EqualTo(42), "no fan appears or vanishes (some may go dormant, FANS T89)");
        }

        [Test] public void BuzzDoesNotFadeWhenNoMondayIsCrossed()
        {
            var c = TestWorld.Career();
            var s = WithGig(TestWorld.NewBand(c), 3);
            s.Buzz = 0.8;
            var r = c.Continue(s);
            Assert.That(r.State.Buzz, Is.EqualTo(0.8));
        }

        [Test] public void BuzzFadesOnTheMondayItStopsOn()
        {
            var c = TestWorld.Career();
            var s = WithGig(TestWorld.NewBand(c), 7);
            s.Buzz = 0.5;
            Assert.That(c.Continue(s).State.Buzz, Is.EqualTo(0.5 * c.Tuning.Calendar.BuzzWeeklyDecay).Within(1e-9));
        }
    }
}
