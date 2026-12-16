using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>MONEY T129: streaming, direct sales and catalogue income, through Continue.</summary>
    public class RecordIncomeTests
    {
        private readonly Career _c = TestWorld.Career();

        private static CareerState Band(Career c)
        {
            var s = TestWorld.NewBand(c);
            s.Fans["punk"] = new SceneFans { Casual = 200, Established = 100, Devoted = 40 };
            return s;
        }

        /// <summary>A single out today, with the listeners it has.</summary>
        private static Release Single(CareerState s, int id, double fansHeard, double publicHeard, double engaged, double core, int agoDays = 0)
        {
            var date = s.Today.AddDays(1 - agoDays);
            var rec = new Recording { Id = id, SongKey = "loud", RecordedOn = date, ReleasedOn = date, FirstReleaseId = id + 1, AppearsOn = { id + 1 } };
            rec.Scenes["punk"] = new RecordingAudience { FansHeard = fansHeard, PublicAware = publicHeard, Engaged = engaged, Core = core };
            var rel = new Release { Id = id + 1, Kind = ReleaseKind.Single, Title = "Single " + id, Date = date, ASide = id, Reported = true };
            s.Recordings.Add(rec);
            s.Releases.Add(rel);
            return rel;
        }

        private static Release Of(CareerState s, int id) => s.Releases.Single(r => r.Id == id);

        private static double Paid(CareerState s, string kind) => s.Ledger.Where(e => e.Kind == kind).Sum(e => e.Amount);

        [Test]
        public void EveryListenPaysAndOldRecordsKeepEarning()
        {
            var s = Band(_c);
            Single(s, 7000, 300, 5000, 600, 400);
            long before = 0;
            int firstYear = 0;
            for (int year = 1; year <= 4; year++)
            {
                for (int i = 0; i < 52; i++) s = _c.Continue(s).State;
                var inc = Of(s, 7001).Income;
                long listens = s.Recordings.Single().TotalListens;
                Assert.That(inc.Streaming + inc.StreamingOwed, Is.EqualTo(listens * _c.Tuning.Money.PerListen).Within(0.01), "every listen, counted once");
                Assert.That(listens, Is.GreaterThan(before), "still played in year " + year);
                before = listens;
                int lastYear = Money.CatalogueIncome(s);
                if (year == 1) firstYear = lastYear;
                Assert.That(lastYear, Is.GreaterThan(0), "still earning in year " + year);
                Assert.That(lastYear, Is.LessThanOrEqualTo(firstYear));
            }

            Assert.That(s.Funds, Is.EqualTo(s.Ledger.Sum(e => e.Amount)));
        }

        [Test]
        public void SalesSpikeAtReleaseAndContinueForGood()
        {
            var s = Band(_c);
            Single(s, 7000, 300, 5000, 600, 400);
            var weekly = new List<double>();
            for (int i = 0; i < 260; i++)
            {
                s = _c.Continue(s).State;
                weekly.Add(Of(s, 7001).Income?.LastCopies ?? 0);
            }

            double first = weekly.Take(8).Average(), later = weekly.Skip(26).Take(26).Average();
            Assert.That(first, Is.GreaterThan(5 * later), "strongest in the first weeks");
            Assert.That(weekly.Skip(208).Sum(), Is.GreaterThan(0), "someone still buys it in year five");

            // New fans in year five buy the old record.
            var grown = s.Clone();
            grown.Fans["punk"].Devoted += 500;
            double with = 0, without = 0;
            for (int i = 0; i < 52; i++)
            {
                grown = _c.Continue(grown).State;
                s = _c.Continue(s).State;
                with += Of(grown, 7001).Income.LastCopies;
                without += Of(s, 7001).Income.LastCopies;
            }

            Assert.That(with, Is.GreaterThan(3 * without + 10));
        }

        [Test]
        public void ABelovedRecordSellsMorePerListenerThanOnePeopleMerelyStream()
        {
            var s = Band(_c);
            Single(s, 7000, 300, 2000, 500, 500); // the same people heard it; these kept it
            Single(s, 7100, 300, 2000, 300, 10);
            for (int i = 0; i < 26; i++) s = _c.Continue(s).State;
            double PerListener(int id)
            {
                var a = s.Recordings.Single(r => r.Id == id).Scenes.Values;
                return Of(s, id + 1).Income.Copies / a.Sum(x => x.FansHeard + x.PublicAware);
            }

            Assert.That(PerListener(7000), Is.GreaterThan(1.5 * PerListener(7100)));
        }

        [Test]
        public void ARealAlbumSellsToTheDeeperFansAndTheLedgerPointsAtIt()
        {
            var c = AlbumWorld.Career();
            CareerState Out(int devoted)
            {
                var s = AlbumWorld.Band(c, "m1", "m2", "m3", "m4", "m5", "m6", "m7", "m8");
                s.Funds = 20000;
                foreach (var scene in c.World.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = 300 - devoted, Devoted = devoted };
                var (with, id) = AlbumWorld.Album(c, s, ReleaseKind.Album, "m1", "m2", "m3", "m4", "m5", "m6", "m7", "m8");
                s = c.FinalizeProject(with, id, with.Today.AddDays(35)).State;
                for (int i = 0; i < 30; i++) s = c.Continue(s).State;
                return s;
            }

            var deep = Out(150);
            var shallow = Out(10);
            var album = deep.Releases.Single();
            Assert.That(album.Income.Copies, Is.GreaterThan(1.5 * shallow.Releases.Single().Income.Copies));
            Assert.That(deep.Ledger.Where(e => e.ReleaseId == album.Id && (e.Kind == LedgerKinds.Streaming || e.Kind == LedgerKinds.DirectSales)).Sum(e => e.Amount),
                Is.EqualTo(album.Income.Total));
            Assert.That(album.Income.Sales, Is.GreaterThan(0));
        }

        [Test]
        public void ABigBackCatalogueIsTwoLinesAMonthAndEachReleaseKeepsItsTotal()
        {
            var s = Band(_c);
            for (int i = 0; i < 40; i++) Single(s, 7000 + 10 * i, 300, 3000, 200, 300, agoDays: 800 + i);
            for (int i = 0; i < 52; i++) s = _c.Continue(s).State;
            var lines = s.Ledger.Where(e => e.Kind == LedgerKinds.Streaming || e.Kind == LedgerKinds.DirectSales).ToList();
            Assert.That(lines.Count, Is.LessThanOrEqualTo(24));
            Assert.That(lines.All(e => e.ReleaseId == null));
            Assert.That(s.Releases.Sum(r => r.Income.Total), Is.EqualTo(lines.Sum(e => e.Amount)), "nothing lost between the lines");
            Assert.That(s.Releases.All(r => r.Income.Total > 0));
            // They were out before records earned anything (an older save): no windfall for the years gone by.
            Assert.That(s.Releases[0].Income.Copies, Is.LessThan(0.3 * s.Releases[0].Income.Owners));
        }

        [Test]
        public void ASingleOffARecordAlreadyOutIsntSoldTwice()
        {
            var s = Band(_c);
            Single(s, 7000, 300, 5000, 600, 400);
            s.Releases.Add(new Release { Id = 7500, Kind = ReleaseKind.Single, Title = "Again", Date = s.Today.AddDays(30), ASide = 7000, Reported = true });
            for (int i = 0; i < 20; i++) s = _c.Continue(s).State;
            Assert.That(Of(s, 7500).Income.Copies, Is.Zero);
            Assert.That(Of(s, 7500).Income.Streaming, Is.Zero, "its listens count for the release it first came out on");
        }
    }
}
