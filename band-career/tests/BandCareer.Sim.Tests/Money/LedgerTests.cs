using System;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>MONEY T127: the ledger, commitments and day jobs.</summary>
    public class LedgerTests
    {
        private static RawSlotResult Take(string key) => new RawSlotResult { SongKey = key, BestHumanPercent = 1.0, BestHumanFullCombo = true };

        [Test]
        public void FundsAlwaysEqualTheLedgerAndDayJobsArriveEveryMonday()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            Assert.That(s.Ledger.Single().Kind, Is.EqualTo(LedgerKinds.Start));
            int start = s.Funds;
            for (int i = 0; i < 60 && s.Today.Day < 28; i++) s = c.Continue(s).State;
            int mondays = s.Ledger.Count(e => e.Kind == LedgerKinds.DayJobs);
            Assert.That(mondays, Is.EqualTo(4), "four Mondays in four weeks");
            Assert.That(s.Funds, Is.EqualTo(start + 4 * c.Tuning.Money.DayJobsPerWeek));
            Assert.That(s.Funds, Is.EqualTo(s.Ledger.Sum(e => e.Amount)));
        }

        [Test]
        public void ABookingSetsItsCostsAsideAndAPurchaseCantUseThem()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            s = c.RecordRehearsal(s, s.Repertoire.Keys.Select(Take)).State;
            var venue = c.World.City.Venue("mixed-club");
            s.Fans["punk"] = new SceneFans { Established = 400 };
            var booked = c.RequestBooking(s, "mixed-club", c.BookingDates(s, "mixed-club").Last());
            Assert.That(booked.Value.Accepted, Is.True);
            s = booked.State;
            int reserved = c.World.GigCost(venue);
            Assert.That(Money.Available(s), Is.EqualTo(s.Funds - reserved));
            // Funds that would cover a recording, but not once the booking's costs are set aside: refused.
            int target = reserved + c.Tuning.Release.RecordingCost - 1; // covers a recording alone, not after the reservation
            s.Ledger.Add(new LedgerEntry { Kind = "test", Amount = target - s.Funds, Date = s.Today });
            s.Funds = target;
            Assert.That(s.Funds, Is.GreaterThanOrEqualTo(c.Tuning.Release.RecordingCost));
            Assert.Throws<InvalidOperationException>(() => c.RecordSingle(s, "loud"), "money set aside can't be spent");
        }

        [Test]
        public void CancellingGivesTheReservationBackAndPlayingSettlesIt()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            s.Fans["punk"] = new SceneFans { Established = 400 };
            var b = c.RequestBooking(s, "punk-pub", c.BookingDates(s, "punk-pub").Last());
            s = b.State;
            int funds = s.Funds;
            var cancelled = c.CancelBooking(s, b.Value.Booking.Id).State;
            Assert.That(cancelled.Commitments, Is.Empty);
            Assert.That(Money.Available(cancelled), Is.EqualTo(funds - cancelled.Ledger.Where(e => e.Kind == LedgerKinds.Cancellation).Sum(e => -e.Amount)),
                "the reservation comes back, minus any cancellation charge");

            for (int i = 0; i < 60 && c.GigToday(s) == null; i++) s = c.Continue(s).State;
            var plan = new GigPlan { BookingId = c.GigToday(s).Id };
            plan.Slots.Add(new SlotPlan { SongKey = "loud", Mode = SlotMode.Play });
            var played = c.PlayGig(s, plan, new[] { new RawSlotResult { SongKey = "loud", BestHumanPercent = 0.95 } }, false).State;
            Assert.That(played.Commitments, Is.Empty, "the gig settles its reservation");
            Assert.That(played.Ledger.Count(e => e.BookingId == b.Value.Booking.Id && (e.Kind == LedgerKinds.GigFee || e.Kind == LedgerKinds.GigCosts)), Is.EqualTo(2));
            Assert.That(played.Funds, Is.EqualTo(played.Ledger.Sum(e => e.Amount)));
        }
    }
}
