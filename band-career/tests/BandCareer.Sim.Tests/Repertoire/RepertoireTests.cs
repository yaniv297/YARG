using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class RepertoireTests
    {
        private static readonly Tuning T = new Tuning();
        private static readonly GameDate D = new GameDate(10);

        private static SongPerformance Perf(double pct, bool fc = false, SlotOutcome o = SlotOutcome.Performed) =>
            new SongPerformance { SongKey = "loud", Outcome = o, Percent = pct, FullCombo = fc };

        private static RepertoireEntry Entry() => new RepertoireEntry { Song = TestWorld.Loud, AdoptedOn = new GameDate(0) };

        [TestCase(1.0, true, 100)]
        [TestCase(0.99, false, 65)]
        [TestCase(0.96, false, 50)]
        [TestCase(0.91, false, 34)]
        [TestCase(0.85, false, 20)]
        [TestCase(0.5, false, 10)]
        public void PerformedEarnsMasteryByPercentAndFullCombo(double pct, bool fc, int points)
        {
            var e = Entry();
            Assert.That(RepertoireRules.ApplyManual(e, Perf(pct, fc), D, T, true), Is.EqualTo(points));
            Assert.That(e.MasteryPoints, Is.EqualTo(points));
        }

        [TestCase(SlotOutcome.Rough)]
        [TestCase(SlotOutcome.Slowed)]
        [TestCase(SlotOutcome.Skipped)]
        [TestCase(SlotOutcome.NotReached)]
        [TestCase(SlotOutcome.Simulated)]
        public void OtherOutcomesEarnNoMasteryAndNoRecentResult(SlotOutcome o)
        {
            var e = Entry();
            RepertoireRules.ApplyManual(e, Perf(0.99, true, o), D, T, true);
            Assert.That(e.MasteryPoints, Is.EqualTo(0));
            Assert.That(e.Recent, Is.Empty);
            Assert.That(e.FcCount, Is.EqualTo(0));
            Assert.That(e.BestPercent, Is.EqualTo(0));
        }

        [Test] public void RecentKeepsOnlyTheWindowNewestLast()
        {
            var e = Entry();
            int window = T.Reception.Simulated.AbilityWindow;
            for (int i = 0; i < window + 3; i++) RepertoireRules.ApplyManual(e, Perf(0.5 + i * 0.01), D, T, false);
            Assert.That(e.Recent.Count, Is.EqualTo(window));
            Assert.That(e.Recent.Last().Percent, Is.EqualTo(0.5 + (window + 2) * 0.01).Within(1e-9));
            Assert.That(e.Recent.First().Percent, Is.EqualTo(0.5 + 3 * 0.01).Within(1e-9));
        }

        [Test] public void BestPercentFcCountAndTimesPlayedAccumulate()
        {
            var e = Entry();
            RepertoireRules.ApplyManual(e, Perf(0.9), D, T, false);
            RepertoireRules.ApplyManual(e, Perf(1.0, true), D, T, false);
            RepertoireRules.ApplyManual(e, Perf(0.7), D, T, false);
            Assert.That(e.BestPercent, Is.EqualTo(1.0));
            Assert.That(e.FcCount, Is.EqualTo(1));
            Assert.That(e.TimesPlayed, Is.EqualTo(3));
        }

        [Test] public void DebutIsSetAtAGigForPerformedOrRough()
        {
            var a = Entry(); RepertoireRules.ApplyManual(a, Perf(0.9), D, T, true);
            var b = Entry(); RepertoireRules.ApplyManual(b, Perf(0.9, false, SlotOutcome.Rough), D, T, true);
            Assert.That(a.DebutOn, Is.EqualTo(D));
            Assert.That(b.DebutOn, Is.EqualTo(D));
        }

        [Test] public void NoDebutOutsideAGigOrForSlowedPlays()
        {
            var a = Entry(); RepertoireRules.ApplyManual(a, Perf(0.9), D, T, false);
            var b = Entry(); RepertoireRules.ApplyManual(b, Perf(0.9, false, SlotOutcome.Slowed), D, T, true);
            Assert.That(a.Debuted, Is.False);
            Assert.That(b.Debuted, Is.False);
        }

        [Test] public void DebutKeepsTheFirstDate()
        {
            var e = Entry();
            RepertoireRules.ApplyManual(e, Perf(0.9), D, T, true);
            RepertoireRules.ApplyManual(e, Perf(0.9), D.AddDays(7), T, true);
            Assert.That(e.DebutOn, Is.EqualTo(D));
        }

        [Test] public void MasteredStaysMasteredForever()
        {
            var e = Entry();
            RepertoireRules.ApplyManual(e, Perf(1.0, true), D, T, false);
            Assert.That(RepertoireRules.IsMastered(e, T), Is.True);
            for (int i = 0; i < 6; i++) RepertoireRules.ApplyManual(e, Perf(0.1), D, T, false);
            RepertoireRules.ApplyManual(e, Perf(0.1, false, SlotOutcome.Rough), D, T, false);
            Assert.That(RepertoireRules.IsMastered(e, T), Is.True);
        }

        [Test] public void MasteredNeedsTheThresholdFromTuning()
        {
            var e = Entry();
            for (int i = 0; i < 2; i++) RepertoireRules.ApplyManual(e, Perf(0.5), D, T, false);
            Assert.That(RepertoireRules.IsMastered(e, T), Is.False);
            var low = new Tuning(); low.Mastery.MasteredAt = 20;
            Assert.That(RepertoireRules.IsMastered(e, low), Is.True);
        }

        [Test] public void EligibleNeedsBothMasteryAndDebut()
        {
            var e = Entry();
            RepertoireRules.ApplyManual(e, Perf(1.0, true), D, T, false);
            Assert.That(RepertoireRules.IsEligible(e, T), Is.False);
            RepertoireRules.ApplyManual(e, Perf(0.9), D, T, true);
            Assert.That(RepertoireRules.IsEligible(e, T), Is.True);
            var onlyDebut = Entry();
            RepertoireRules.ApplyManual(onlyDebut, Perf(0.5), D, T, true);
            Assert.That(RepertoireRules.IsEligible(onlyDebut, T), Is.False);
        }

        [Test] public void NoAdoptionLimitAndSongsNeverLeave()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            for (int i = 0; i < 60; i++) s = c.Adopt(s, TestWorld.Lib("extra" + i, "A", "T" + i, "rock", 200)).State;
            Assert.That(s.Repertoire.Count, Is.EqualTo(63));
            var r = c.RecordRehearsal(s, new[] { new RawSlotResult { SongKey = "loud", BestHumanPercent = 0.5 } });
            Assert.That(r.State.Repertoire.Count, Is.EqualTo(63));
        }
    }

    public class RehearsalTests
    {
        private static RawSlotResult Play(string key, double pct, bool fc = false) =>
            new RawSlotResult { SongKey = key, BestHumanPercent = pct, BestHumanFullCombo = fc };

        [Test] public void RehearsalGivesMasteryButNeverADebutOrTime()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            var r = c.RecordRehearsal(s, new[] { Play("loud", 1.0, true) });
            var e = r.State.Repertoire["loud"];
            Assert.That(e.MasteryPoints, Is.EqualTo(c.Tuning.Mastery.Fc));
            Assert.That(e.Debuted, Is.False);
            Assert.That(r.State.Today, Is.EqualTo(s.Today));
            Assert.That(r.Value.Songs.Single().Mastered, Is.True);
            Assert.That(r.Value.Songs.Single().PointsGained, Is.EqualTo(c.Tuning.Mastery.Fc));
            Assert.That(r.Value.Songs.Single().Outcome, Is.EqualTo(SlotOutcome.Performed));
        }

        [Test] public void RehearsalNeverChangesTheStateItWasGiven()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            var before = s.ToJson();
            c.RecordRehearsal(s, new[] { Play("loud", 1.0, true) });
            Assert.That(s.ToJson(), Is.EqualTo(before));
        }

        [Test] public void OnlyPerformedRehearsalPlaysEarnMastery()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            var slow = Play("loud", 1.0, true); slow.Speed = 0.8;
            var rough = Play("quiet", 0.95); rough.RealFail = true;
            var bot = Play("hook", 1.0, true); bot.AnyHuman = false;
            var r = c.RecordRehearsal(s, new[] { slow, rough, bot });
            Assert.That(r.State.Repertoire.Values.Sum(e => e.MasteryPoints), Is.EqualTo(0));
            Assert.That(r.Value.Songs.Select(l => l.PointsGained), Is.All.EqualTo(0));
            Assert.That(r.State.Repertoire["loud"].Recent, Is.Empty);
        }

        [Test] public void RehearsalSummaryHasOneLinePerPlay()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            var r = c.RecordRehearsal(s, new[] { Play("loud", 0.99), Play("loud", 0.99) });
            Assert.That(r.Value.Songs.Count, Is.EqualTo(2));
            Assert.That(r.Value.Songs[1].Mastered, Is.True);
            Assert.That(r.State.Repertoire["loud"].MasteryPoints, Is.EqualTo(130));
        }

        [Test] public void RehearsingASongNotInTheRepertoireIsAnErrorAndChangesNothing()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            Assert.Throws<System.ArgumentException>(() =>
                c.RecordRehearsal(s, new[] { Play("loud", 0.9), Play("twisty", 0.9) }));
            Assert.That(s.Repertoire["loud"].MasteryPoints, Is.EqualTo(0));
        }
    }
}
