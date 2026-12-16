using System;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// MONEY T143 (DECISIONS "Records and money reviewed": money never blocks an audience already earned): a promoter-backed
    /// gig carries no cost for the band and pays a smaller share; self-promoted stays the riskier, better-paid choice.
    /// </summary>
    public class PromoterTests
    {
        private readonly Career _c = TestWorld.Career();

        private CareerState Band(int funds, int casual)
        {
            var s = TestWorld.NewBand(_c);
            s.Ledger.Add(new LedgerEntry { Kind = "test", Amount = funds - s.Funds, Date = s.Today });
            s.Funds = funds;
            s.Fans["pop"] = new SceneFans { Casual = casual };
            return s;
        }

        /// <summary>A booking on tomorrow's date with this deal and the reservation it gets, played.</summary>
        private Outcome<GigResult> Play(CareerState s, string venue, bool promoter, bool cutShort = false)
        {
            var date = s.Today.AddDays(1);
            var est = _c.EstimateGig(s, venue, date);
            if (promoter) est = est.Promoter;
            s = s.Clone();
            s.Bookings.Add(new Booking { Id = 5000, VenueId = venue, Date = date, BookedOn = s.Today, Deal = est.Deal });
            s.Commitments.Add(new Commitment { Id = 5001, Kind = LedgerKinds.GigCosts, Amount = est.Reserved, BookingId = 5000, Date = s.Today });
            s = _c.Continue(s).State;
            var plan = new GigPlan { BookingId = 5000 };
            plan.Slots.Add(new SlotPlan { SongKey = "hook", Mode = SlotMode.Play });
            var played = _c.PlayGig(s, plan, cutShort ? new RawSlotResult[0] : new[] { new RawSlotResult { SongKey = "hook", BestHumanPercent = 0.95 } }, cutShort);
            Assert.That(played.State.Funds, Is.EqualTo(played.State.Ledger.Sum(e => e.Amount)), "funds are the ledger");
            return played;
        }

        [Test]
        public void ABrokeBandWithTheCrowdPlaysTheHallWithAPromoter()
        {
            var s = Band(0, 6000);
            var date = _c.BookingDates(s, "big-hall").First();
            var own = _c.RequestBooking(s, "big-hall", date);
            Assert.That(own.Value.Reason, Is.EqualTo(BookingRefusal.CantCoverCosts));
            Assert.That(own.Value.Estimate.Promoter, Is.Not.Null, "the refusal shows the promoter's figures");
            Assert.That(own.Value.Estimate.Promoter.Affordable, Is.True);

            var backed = _c.RequestBooking(s, "big-hall", date, promoterBacked: true);
            Assert.That(backed.Value.Accepted, Is.True);
            Assert.That(backed.Value.Booking.Deal.Kind, Is.EqualTo(DealKinds.Promoter));
            Assert.That(backed.State.Commitments.Sum(c => c.Amount), Is.Zero, "nothing to set aside");
            Assert.That(backed.Value.Estimate.MaxLoss, Is.Zero);
        }

        [Test]
        public void ThePromoterNeverLosesTheBandMoneyAndSelfPromotedPaysMoreWhenItFills()
        {
            var packedOwn = Play(Band(30000, 6000), "big-hall", false).Value;
            var packedBacked = Play(Band(30000, 6000), "big-hall", true).Value;
            Assert.That(packedOwn.Crowd.SoldOut, Is.True);
            Assert.That(packedOwn.Earned, Is.GreaterThan(packedBacked.Earned), "self-promoted pays more in a full house");
            Assert.That(packedBacked.Earned, Is.GreaterThan(0));

            var thinOwn = Play(Band(30000, 0), "big-hall", false).Value;
            var thinBacked = Play(Band(30000, 0), "big-hall", true).Value;
            Assert.That(thinOwn.Earned, Is.LessThan(0), "self-promoted loses in a half-empty room");
            Assert.That(thinBacked.Earned, Is.GreaterThanOrEqualTo(0), "the promoter carries that loss");

            var off = Play(Band(0, 6000), "big-hall", true, cutShort: true);
            Assert.That(off.Value.Earned, Is.Zero, "a promoter-backed night called off costs the band nothing");
        }

        [Test]
        public void TheDealNeverChangesWhoComesOrWhatTheyThink()
        {
            var own = Play(Band(30000, 3000), "big-hall", false);
            var backed = Play(Band(30000, 3000), "big-hall", true);
            Assert.That(backed.Value.Crowd.Attendance, Is.EqualTo(own.Value.Crowd.Attendance));
            Assert.That(backed.Value.Reaction, Is.EqualTo(own.Value.Reaction));
            Assert.That(backed.State.Fans["pop"].Total, Is.EqualTo(own.State.Fans["pop"].Total));
            Assert.That(backed.Value.Merch, Is.EqualTo(own.Value.Merch), "merch is the band's either way");
        }

        [Test]
        public void TheBandsShareIsOneNumberAndThePubNeedsNoPromoter()
        {
            var t = new Tuning();
            t.Money.PromoterShare = 0.1;
            var better = TestWorld.Career(t);
            var s = Band(0, 6000);
            var date = s.Today.AddDays(1);
            var usual = _c.EstimateGig(s, "big-hall", date).Promoter;
            var improved = better.EstimateGig(s, "big-hall", date).Promoter;
            Assert.That(usual.Deal.Share, Is.EqualTo(_c.Tuning.Money.PromoterShare));
            Assert.That(improved.Deal.Share, Is.EqualTo(0.1));
            Assert.That(improved.Expected, Is.GreaterThan(usual.Expected));

            Assert.That(_c.EstimateGig(s, "pop-bar", date).Promoter, Is.Null);
            Assert.Throws<ArgumentException>(() => _c.RequestBooking(s, "pop-bar", _c.BookingDates(s, "pop-bar").First(), promoterBacked: true));
        }
    }
}
