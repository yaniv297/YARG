using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>MONEY T126 + T130: recording demands and the three studio levels, chosen per song.</summary>
    public class StudioLevelTests
    {
        private readonly Career _c = TestWorld.Career();

        private static SongProfile Song(int demands, double complexity) =>
            new SongProfile { Key = "x", Values = new Dictionary<string, double> { ["complexity"] = complexity, ["dynamics"] = complexity }, RecordingDemands = demands };

        private CareerState Band(int funds)
        {
            var s = TestWorld.NewBand(_c);
            s = _c.RecordRehearsal(s, s.Repertoire.Keys.Select(k => new RawSlotResult { SongKey = k, BestHumanPercent = 1, BestHumanFullCombo = true })).State;
            s.Ledger.Add(new LedgerEntry { Kind = "test", Amount = funds - s.Funds, Date = s.Today });
            s.Funds = funds;
            return s;
        }

        [Test]
        public void DemandsAreReadFromTheFileAndAnUnratedSongIsAStandardBand()
        {
            var rated = WorldLoader.RatedSongs("{ \"songs\": [ { \"key\": \"a\", \"genre\": \"rock\", \"recordingDemands\": 5 }, { \"key\": \"b\", \"genre\": \"rock\" } ] }");
            var catalog = new SongCatalog(new[] { "complexity" }, rated);
            Assert.That(catalog.RatedProfile("a").RecordingDemands, Is.EqualTo(5));
            Assert.That(catalog.RatedProfile("b").RecordingDemands, Is.EqualTo(2), "never its genre's average");
        }

        [Test]
        public void CostFollowsTheLevelAndTheDemands()
        {
            var t = _c.Tuning.Money;
            Assert.That(new[] { StudioLevel.Home, StudioLevel.Basic, StudioLevel.Professional }.Select(l => StudioMoney.Cost(t, Song(2, 5), l)), Is.EqualTo(new[] { 30, 150, 500 }));
            Assert.That(StudioMoney.Cost(t, Song(1, 5), StudioLevel.Basic), Is.EqualTo(105));
            Assert.That(StudioMoney.Cost(t, Song(5, 5), StudioLevel.Professional), Is.EqualTo(1250));
        }

        [Test]
        public void ABetterStudioHelpsADemandingSongMoreAndStaysSmall()
        {
            var t = _c.Tuning.Money;
            double simple = StudioMoney.Lift(t, Song(1, 2), StudioLevel.Professional), big = StudioMoney.Lift(t, Song(5, 9), StudioLevel.Professional);
            Assert.That(big, Is.GreaterThan(5 * simple));
            Assert.That(big, Is.LessThanOrEqualTo(_c.Tuning.Release.TakeFc), "never worth more than a full combo take");
            Assert.That(StudioMoney.Lift(t, Song(5, 9), StudioLevel.Basic), Is.Zero);
            Assert.That(StudioMoney.ShortcomingChance(t, Song(5, 9), StudioLevel.Home), Is.InRange(0.2, 0.4));
            Assert.That(StudioMoney.ShortcomingChance(t, Song(5, 9), StudioLevel.Professional), Is.Zero);
            Assert.That(StudioMoney.ShortcomingChance(t, Song(2, 10), StudioLevel.Home), Is.Zero, "an unrated song never falls short");
        }

        [Test]
        public void OneSessionMixesLevelsAndEveryCostSaysWhoPaid()
        {
            var s = Band(1000);
            var o = _c.RecordSingle(s, "loud", "quiet", levels: new Dictionary<string, StudioLevel> { ["loud"] = StudioLevel.Professional, ["quiet"] = StudioLevel.Home });
            Assert.That(o.Value.Cost, Is.EqualTo(530));
            Assert.That(o.Value.Recordings.Select(r => r.Studio), Is.EqualTo(new[] { StudioLevel.Professional, StudioLevel.Home }));
            foreach (var r in o.Value.Recordings)
            {
                var line = o.State.Ledger.Single(e => e.RecordingId == r.Id);
                Assert.That(line.Amount, Is.EqualTo(-r.RecordingCost));
                Assert.That(new[] { line.PaidBy, r.PaidBy }, Is.All.EqualTo(Payers.Band));
                Assert.That(r.Producer, Is.Null);
            }
        }

        [Test]
        public void ABandThatCantAffordTheStudioCanStillRecordAtHome()
        {
            var s = Band(40);
            Assert.Throws<InvalidOperationException>(() => _c.RecordSingle(s, "loud"));
            var home = _c.RecordSingle(s, "loud", levels: Career.AllAt(new[] { "loud" }, StudioLevel.Home));
            Assert.That(home.State.Funds, Is.EqualTo(10));
        }
    }
}
