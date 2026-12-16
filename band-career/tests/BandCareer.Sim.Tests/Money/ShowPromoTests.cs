using System;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>MONEY T145: money spent on a show brings people who don't know the band yet. Exposure, never appeal.</summary>
    public class ShowPromoTests
    {
        private static (Career, CareerState, int) Booked(int funds = 100000)
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            s.Funds = funds;
            s.Fans["punk"] = new SceneFans { Devoted = 10, Established = 10, Casual = 60 };
            var b = new Booking { Id = 9001, VenueId = "punk-pub", Date = s.Today.AddDays(20), BookedOn = s.Today, Status = BookingStatus.Booked };
            s.Bookings.Add(b);
            return (c, s, b.Id);
        }

        private static double New(Crowd crowd) => crowd.Breakdown.Find("Word of mouth").Value;

        [Test]
        public void MoneyBringsNewcomersAndEachPoundDoesALittleLess()
        {
            var (c, s, id) = Booked();
            double none = New(c.ShowPromoForecast(s, id, 0)), some = New(c.ShowPromoForecast(s, id, 500)), more = New(c.ShowPromoForecast(s, id, 1000)), lots = New(c.ShowPromoForecast(s, id, 20000));
            Assert.That(some, Is.GreaterThan(none + 5));
            Assert.That(more - some, Is.GreaterThan(0).And.LessThan(some - none));
            Assert.That(lots, Is.GreaterThan(more * 3), "no cap");
        }

        [Test]
        public void MostlyNewPeopleNotTheFans()
        {
            var (c, s, id) = Booked();
            Crowd before = c.ShowPromoForecast(s, id, 0), after = c.ShowPromoForecast(s, id, 2000);
            double fans = after.Breakdown.Find("Fans").Value - before.Breakdown.Find("Fans").Value;
            Assert.That(fans, Is.GreaterThan(0), "a few who'd have missed it");
            Assert.That(New(after) - New(before), Is.GreaterThan(fans * 2));
        }

        [Test]
        public void ItIsPaidOnceAndNeverWithMoneyTheBandDoesNotHave()
        {
            var (c, s, id) = Booked();
            var next = c.PromoteShow(c.PromoteShow(s, id, 300), id, 200);
            Assert.That(next.Funds, Is.EqualTo(s.Funds - 500));
            Assert.That(next.Bookings.Single(b => b.Id == id).PromoSpend, Is.EqualTo(500));
            Assert.That(next.Ledger.Where(l => l.Kind == LedgerKinds.Promotion).All(l => l.BookingId == id && l.PaidBy == Payers.Band));
            Assert.That(s.Bookings.Single(b => b.Id == id).PromoSpend, Is.EqualTo(0), "the old state is untouched");
            var (c2, poor, id2) = Booked(100);
            Assert.Throws<InvalidOperationException>(() => c2.PromoteShow(poor, id2, 500));
        }

        [Test]
        public void TheSameCityHearsTheSecondCampaignLess()
        {
            var (c, s, id) = Booked();
            double first = New(c.ShowPromoForecast(s, id, 1000));
            s.Bookings.Add(new Booking { Id = 9002, VenueId = "pop-bar", Date = s.Today.AddDays(13), BookedOn = s.Today, Status = BookingStatus.Booked, PromoSpend = 1000 });
            Assert.That(New(c.ShowPromoForecast(s, id, 1000)), Is.LessThan(first * 0.9));
        }
    }
}
