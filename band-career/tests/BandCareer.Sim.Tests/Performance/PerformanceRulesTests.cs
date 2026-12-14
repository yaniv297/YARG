using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class PerformanceRulesTests
    {
        private static RawSlotResult Raw() => new RawSlotResult { SongKey = "loud", BestHumanPercent = 0.9 };

        [Test] public void ANormalFullPlayIsPerformed() =>
            Assert.That(PerformanceRules.Classify(Raw()), Is.EqualTo(SlotOutcome.Performed));

        [Test] public void ARealFailThenNoFailIsRough()
        {
            var r = Raw(); r.RealFail = true;
            Assert.That(PerformanceRules.Classify(r), Is.EqualTo(SlotOutcome.Rough));
        }

        [Test] public void BelowFullSpeedIsSlowed()
        {
            var r = Raw(); r.Speed = 0.9;
            Assert.That(PerformanceRules.Classify(r), Is.EqualTo(SlotOutcome.Slowed));
        }

        [Test] public void FasterThanNormalSpeedStillPerformed()
        {
            var r = Raw(); r.Speed = 1.2;
            Assert.That(PerformanceRules.Classify(r), Is.EqualTo(SlotOutcome.Performed));
        }

        [Test] public void SkippedFromPauseIsSkipped()
        {
            var r = Raw(); r.Skipped = true; r.ReachedEnd = false;
            Assert.That(PerformanceRules.Classify(r), Is.EqualTo(SlotOutcome.Skipped));
        }

        [Test] public void AfterAQuitTheSongIsNotReached()
        {
            var r = Raw(); r.Started = false; r.ReachedEnd = false;
            Assert.That(PerformanceRules.Classify(r), Is.EqualTo(SlotOutcome.NotReached));
        }

        [Test] public void BotsOnlyIsHeardButCountsForNothing()
        {
            var r = Raw(); r.AnyHuman = false;
            var o = PerformanceRules.Classify(r);
            Assert.That(o, Is.EqualTo(SlotOutcome.Slowed));
            Assert.That(PerformanceRules.CountsForMastery(o), Is.False);
            Assert.That(PerformanceRules.CountsForDebut(o), Is.False);
        }

        [Test] public void SlowedAndRoughTogetherIsSlowed()
        {
            var r = Raw(); r.RealFail = true; r.Speed = 0.8;
            Assert.That(PerformanceRules.Classify(r), Is.EqualTo(SlotOutcome.Slowed));
        }

        [TestCase(SlotOutcome.Performed, true, true)]
        [TestCase(SlotOutcome.Rough, false, true)]
        [TestCase(SlotOutcome.Slowed, false, false)]
        [TestCase(SlotOutcome.Skipped, false, false)]
        [TestCase(SlotOutcome.NotReached, false, false)]
        [TestCase(SlotOutcome.Simulated, false, false)]
        public void MasteryAndDebutFollowTheOutcomeTable(SlotOutcome o, bool mastery, bool debut)
        {
            Assert.That(PerformanceRules.CountsForMastery(o), Is.EqualTo(mastery));
            Assert.That(PerformanceRules.CountsForDebut(o), Is.EqualTo(debut));
        }

        [Test] public void GatePassesWithOnePerformedSlot() =>
            Assert.That(PerformanceRules.RewardGate(new[] { SlotOutcome.Skipped, SlotOutcome.Performed }, false), Is.True);

        [Test] public void GatePassesWithOnlyARoughSlot() =>
            Assert.That(PerformanceRules.RewardGate(new[] { SlotOutcome.Rough }, false), Is.True);

        [Test] public void GateFailsWhenCutShortEvenWithPerformedSlots() =>
            Assert.That(PerformanceRules.RewardGate(new[] { SlotOutcome.Performed }, true), Is.False);

        [Test] public void GateFailsWhenNothingWasPerformedOrRough() =>
            Assert.That(PerformanceRules.RewardGate(new[] { SlotOutcome.Slowed, SlotOutcome.Skipped, SlotOutcome.Simulated, SlotOutcome.NotReached }, false), Is.False);

        [Test] public void GateFailsForAnEmptySet() =>
            Assert.That(PerformanceRules.RewardGate(new SlotOutcome[0], false), Is.False);
    }
}
