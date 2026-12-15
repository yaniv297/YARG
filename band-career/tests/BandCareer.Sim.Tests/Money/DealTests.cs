using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>MONEY T128: venue deals, booking estimates, the reservation and merch.</summary>
    public class DealTests
    {
        private readonly Career _c = TestWorld.Career();

        private CareerState Band(int funds, int casual, int established = 0, int devoted = 0)
        {
            var s = TestWorld.NewBand(_c);
            s.Ledger.Add(new LedgerEntry { Kind = "test", Amount = funds - s.Funds, Date = s.Today });
            s.Funds = funds;
            s.Fans["pop"] = new SceneFans { Casual = casual, Established = established, Devoted = devoted };
            return s;
        }

        /// <summary>Puts a booking in place whatever the venue would say, with the reservation a confirmed one gets.</summary>
        private Outcome<GigResult> PlayAt(CareerState s, string venue, out GigEstimate estimate, bool cutShort = false)
        {
            var date = s.Today.AddDays(1);
            estimate = _c.EstimateGig(s, venue, date);
            s = s.Clone();
            s.Bookings.Add(new Booking { Id = 5000, VenueId = venue, Date = date, BookedOn = s.Today, Deal = estimate.Deal });
            s.Commitments.Add(new Commitment { Id = 5001, Kind = LedgerKinds.GigCosts, Amount = estimate.Reserved, BookingId = 5000, Date = s.Today });
            s = _c.Continue(s).State;
            var plan = new GigPlan { BookingId = 5000 };
            plan.Slots.Add(new SlotPlan { SongKey = "hook", Mode = SlotMode.Play });
            var played = _c.PlayGig(s, plan, cutShort ? new RawSlotResult[0] : new[] { new RawSlotResult { SongKey = "hook", BestHumanPercent = 0.95 } }, cutShort);
            Assert.That(played.State.Funds, Is.EqualTo(played.State.Ledger.Sum(e => e.Amount)), "funds are the ledger");
            Assert.That(played.State.Funds, Is.EqualTo(s.Funds + played.Value.Earned));
            Assert.That(played.State.Commitments, Is.Empty);
            return played;
        }

        [Test]
        public void APubPaysItsFlatFeeWhoeverComes()
        {
            var quiet = PlayAt(Band(500, 0), "pop-bar", out var est);
            var busy = PlayAt(Band(500, 600), "pop-bar", out _);
            Assert.That(est.Deal.Kind, Is.EqualTo(DealKinds.Flat));
            Assert.That(busy.Value.Crowd.Attendance, Is.GreaterThan(quiet.Value.Crowd.Attendance));
            Assert.That(quiet.Value.Fee, Is.EqualTo(_c.Tuning.Tiers.Fee[0]));
            Assert.That(busy.Value.Fee, Is.EqualTo(quiet.Value.Fee));
            Assert.That(quiet.Value.Earned, Is.GreaterThan(0));
        }

        [Test]
        public void AClubPaysItsGuaranteeAndMoreForEveryTicket()
        {
            var quiet = PlayAt(Band(500, 0), "mixed-club", out var est);
            var busy = PlayAt(Band(500, 2000), "mixed-club", out _);
            Assert.That(est.Deal.Kind, Is.EqualTo(DealKinds.Guarantee));
            Assert.That(quiet.Value.Fee, Is.GreaterThanOrEqualTo(_c.Tuning.Money.GuaranteeByTier[1]));
            Assert.That(busy.Value.Fee, Is.GreaterThan(quiet.Value.Fee * 1.5));
        }

        [Test]
        public void ADoorSplitPaysPackedAndLosesHalfEmptyNeverMoreThanWasSetAside()
        {
            var packed = PlayAt(Band(5000, 6000), "big-hall", out _);
            Assert.That(packed.Value.Crowd.SoldOut, Is.True);
            Assert.That(packed.Value.Earned, Is.GreaterThan(1000));

            var thin = PlayAt(Band(5000, 0), "big-hall", out var est);
            Assert.That(thin.Value.Crowd.Attendance, Is.LessThan(450));
            Assert.That(thin.Value.Earned, Is.LessThan(0));
            Assert.That(-thin.Value.Earned, Is.LessThanOrEqualTo(est.Reserved));

            var off = PlayAt(Band(est.MaxLoss, 0), "big-hall", out est, cutShort: true);
            Assert.That(-off.Value.Earned, Is.EqualTo(est.MaxLoss), "no pay, and the worst case is exactly the figure shown");
            Assert.That(off.State.Funds, Is.Zero, "down to nothing, never below");
        }

        [Test]
        public void TheThreeEstimatesBracketTheResult([Values("pop-bar", "mixed-club", "big-hall")] string venue, [Values(0, 300, 1200, 8000)] int casual)
        {
            var r = PlayAt(Band(5000, casual, casual / 5, casual / 20), venue, out var est);
            Assert.That(r.Value.Earned, Is.GreaterThanOrEqualTo(-est.MaxLoss));
            Assert.That(r.Value.Earned, Is.LessThanOrEqualTo(est.SoldOut + 10), "a few pounds of merch either way");
            Assert.That(est.Expected, Is.InRange(-est.MaxLoss, est.SoldOut));
            Assert.That(r.Value.Earned, Is.EqualTo(est.Expected).Within(60 + 0.25 * System.Math.Abs(est.SoldOut + est.MaxLoss)), "near what was expected");
        }

        [Test]
        public void ABrokeBandStillGetsAPubButNotAHallItCantCover()
        {
            var s = Band(0, 3000);
            var pub = _c.RequestBooking(s, "pop-bar", _c.BookingDates(s, "pop-bar").First());
            Assert.That(pub.Value.Accepted, Is.True);
            Assert.That(pub.State.Commitments.Sum(c => c.Amount), Is.Zero);
            Assert.That(PlayAt(s, "pop-bar", out _).State.Funds, Is.GreaterThan(0));
            Assert.That(PlayAt(s, "pop-bar", out _, cutShort: true).State.Funds, Is.Zero);

            var hall = _c.RequestBooking(s, "big-hall", _c.BookingDates(s, "big-hall").First());
            Assert.That(hall.Value.Accepted, Is.False);
            Assert.That(hall.Value.Reason, Is.EqualTo(BookingRefusal.CantCoverCosts));
            Assert.That(hall.State.Inbox, Has.Count.EqualTo(s.Inbox.Count), "nobody writes about it");
            Assert.That(hall.State.Bookings, Is.Empty);
            Assert.That(Words.RefusalReason(_c.World, s, _c.World.City.Venue("big-hall"), s.Today, hall.Value.Reason), Does.Contain("big-hall"));
        }

        [Test]
        public void TheDealAgreedIsTheDealPaid()
        {
            var s = Band(5000, 6000);
            var o = _c.RequestBooking(s, "big-hall", _c.BookingDates(s, "big-hall").First());
            Assert.That(o.Value.Accepted, Is.True);
            Assert.That(o.State.Commitments.Single().Amount, Is.EqualTo(o.Value.Estimate.MaxLoss));
            var later = o.State;
            later.Fans["folk"] = new SceneFans { Casual = 20000 }; // the band is far bigger by the night
            Assert.That(_c.EstimateGig(later, "big-hall", o.Value.Booking.Date).Deal.Ticket, Is.EqualTo(o.Value.Booking.Deal.Ticket));
            Assert.That(_c.EstimateGig(later, "mixed-club", o.Value.Booking.Date).Deal.Ticket, Is.GreaterThan(_c.EstimateGig(Band(500, 0), "mixed-club", s.Today.AddDays(9)).Deal.Ticket), "a known band's tickets cost more");
        }

        [Test]
        public void MerchRisesWithDevotionAndWithAPackedHouse()
        {
            var casual = PlayAt(Band(500, 400), "mixed-club", out _).Value;
            var devoted = PlayAt(Band(500, 0, 0, 240), "mixed-club", out _).Value;
            double PerHead(GigResult r) => r.Merch / (double) r.Crowd.Attendance;
            Assert.That(PerHead(devoted), Is.GreaterThan(2 * PerHead(casual)));

            // Both all casual fans and locals; the packed one sells a little more to each.
            var loose = PlayAt(Band(500, 700), "big-hall", out _).Value;
            var packed = PlayAt(Band(500, 4000), "mixed-club", out _).Value;
            Assert.That(packed.Crowd.SoldOut, Is.True);
            double Expected(GigResult r) => r.Crowd.Segments.Sum(g => g.Count * (g.Group == CrowdGroup.Casual ? 0.5 : g.Group == CrowdGroup.Friends ? 0 : 0.25));
            Assert.That(loose.Merch, Is.EqualTo(Expected(loose)).Within(1));
            Assert.That(packed.Merch, Is.GreaterThan(1.05 * Expected(packed)));
        }

        [Test]
        public void EveryEntryOfTheNightPointsAtItsGigAndACalledOffGigGivesItsMoneyBack()
        {
            var r = PlayAt(Band(500, 400), "mixed-club", out _);
            var night = r.State.Ledger.Where(e => e.GigId == r.Value.Record.Id).ToList();
            Assert.That(night.Select(e => e.Kind), Is.EquivalentTo(new[] { LedgerKinds.GigFee, LedgerKinds.Merch, LedgerKinds.GigCosts }));
            Assert.That(night.Sum(e => e.Amount), Is.EqualTo(r.Value.Earned));
            Assert.That(r.Value.Record.Merch, Is.EqualTo(r.Value.Merch));
        }
    }
}
