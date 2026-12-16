using System;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>MONEY T132: milestones told once, a monthly summary that adds up, and gig reports that say what the money was.</summary>
    public class MilestoneTests
    {
        private static CareerState Weeks(Career c, CareerState s, int weeks)
        {
            for (int i = 0; i < weeks; i++) s = c.Continue(s).State;
            return s;
        }

        private static void Pay(CareerState s, string kind, int pounds)
        {
            s.Ledger.Add(new LedgerEntry { Id = 100000 + s.Ledger.Count, Date = s.Today, Kind = kind, Amount = pounds });
            s.Funds += pounds;
        }

        private static Message[] News(CareerState s) => s.Inbox.Where(m => m.Kind == "money").ToArray();

        private static (Career, CareerState, Release) WithSingle(int fans)
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c, 42, TestWorld.Loud, TestWorld.Hook);
            s = c.RecordRehearsal(s, s.Repertoire.Keys.Select(k => new RawSlotResult { SongKey = k, BestHumanPercent = 1, BestHumanFullCombo = true })).State;
            s.Fans["punk"] = new SceneFans { Devoted = fans / 4, Established = fans };
            Pay(s, LedgerKinds.Event, 2000);
            var rec = c.RecordSingle(s, "loud", null);
            var rel = c.ScheduleSingle(rec.State, rec.Value.Recordings[0].Id, null, c.EarliestRelease(rec.State, rec.Value.Recordings[0].Id));
            return (c, c.Promote(rel.State, rec.Value.Recordings[0].Id, PromotionKind.Press, 100).State, rel.Value);
        }

        [Test]
        public void ASinglePayingForItselfIsToldOnceAndOnlyOnce()
        {
            var (c, s, rel) = WithSingle(4000);
            var m = c.ReleaseMoney(s, rel.Id);
            Assert.That(m.Promotion, Is.EqualTo(100));
            Assert.That(m.Recording, Is.GreaterThan(0));
            Assert.That(m.Net, Is.EqualTo(-m.Cost), "nothing earned yet");
            bool told = false;
            for (int i = 0; i < 60; i++)
            {
                s = c.Continue(s).State;
                bool paid = c.ReleaseMoney(s, rel.Id).Net >= 0;
                bool now = s.Milestones.Contains(MilestoneKinds.Single);
                Assert.That(now && !told && !paid, Is.False, "never before it has paid for itself");
                told |= now;
            }

            Assert.That(told, Is.True);
            Assert.That(s.Milestones, Is.Unique);
            Assert.That(News(s).Length, Is.EqualTo(s.Milestones.Count));
            Assert.That(News(s).All(x => x.Id < 0 && !x.Title.Contains("{") && !x.Body.Contains("{")), Is.True);
            Assert.That(s.Inbox.Select(x => x.Id), Is.Unique);
        }

        [Test]
        public void ASingleNobodyBuysTellsNothing()
        {
            var (c, s, _) = WithSingle(0);
            Assert.That(Weeks(c, s, 20).Milestones, Has.No.Member(MilestoneKinds.Single));
        }

        [Test]
        public void AYearOfRecordMoneyBuysAnAlbumThenAProfessionalOneThenBeatsTheJobs()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            Pay(s, LedgerKinds.DirectSales, 1499);
            Assert.That(Weeks(c, s, 1).Milestones, Is.Empty);
            Pay(s, LedgerKinds.DirectSales, 1);
            s = Weeks(c, s, 1);
            Assert.That(s.Milestones, Is.EqualTo(new[] { MilestoneKinds.BasicAlbum }));
            Pay(s, LedgerKinds.Streaming, 3500);
            s = Weeks(c, s, 1);
            Assert.That(s.Milestones.Last(), Is.EqualTo(MilestoneKinds.ProAlbum));
            Pay(s, LedgerKinds.Merch, 1240);
            s = Weeks(c, s, 2);
            Assert.That(s.Milestones.Last(), Is.EqualTo(MilestoneKinds.BeatsJobs));
            Assert.That(News(Weeks(c, s, 5)).Length, Is.EqualTo(3));
        }

        [Test]
        public void TheMonthsAddUpToTheLedger()
        {
            var (c, s, _) = WithSingle(3000);
            s = Weeks(c, s, 30);
            var months = c.MoneyHistory(s);
            Assert.That(months.Count, Is.GreaterThanOrEqualTo(6));
            Assert.That(months.Last().Closing, Is.EqualTo(s.Funds));
            foreach (var m in months) Assert.That(m.In.Sum(x => x.Value) - m.Out.Sum(x => x.Value), Is.EqualTo(m.Net));
            for (int i = 1; i < months.Count; i++) Assert.That(months[i].Opening, Is.EqualTo(months[i - 1].Closing));
            Assert.That(months.Sum(m => m.Out.Where(x => x.Key == LedgerKinds.Promotion).Sum(x => x.Value)), Is.EqualTo(100));
        }

        [Test]
        public void TicketMoneyIsNotCalledAFeeAndMerchIsMentioned()
        {
            foreach (var pool in new[] { MoneyWordTemplates.DoorProfit, MoneyWordTemplates.DoorLoss, MoneyWordTemplates.DoorEven, MoneyWordTemplates.PromoterPaid })
                Assert.That(pool.Any(x => x.Replace("{fee}", "").Contains("fee")), Is.False);
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            var r = new GigResult
            {
                Record = new GigRecord { Id = 77, VenueId = "punk-pub", Date = s.Today }, Crowd = new Crowd { Capacity = 60, Demand = 30, Segments = { new CrowdSegment { SceneId = "punk", Count = 30 } } }, Fee = 120, Costs = 70, Merch = 4321, DealKind = DealKinds.Door, GatePassed = true,
            };
            string body = Words.GigReport(c.World, s, r).Body;
            Assert.That(body, Does.Contain("4321"));
            Assert.That(body, Does.Not.Contain(" fee"));
            r.Merch = 0;
            Assert.That(Words.GigReport(c.World, s, r).Body, Does.Not.Contain("T-shirts"));
        }
    }
}
