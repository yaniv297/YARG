using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>Slot outcomes and the reward gate (S1-rules 4.3).</summary>
    public static class PerformanceRules
    {
        public static SlotOutcome Classify(RawSlotResult raw)
        {
            if (raw == null) throw new System.ArgumentNullException(nameof(raw));
            if (!raw.Started) return SlotOutcome.NotReached;
            if (raw.Skipped) return SlotOutcome.Skipped;
            // Bots only: the crowd heard it, but it counts for nothing.
            if (!raw.AnyHuman) return SlotOutcome.Slowed;
            if (raw.Speed < 1.0) return SlotOutcome.Slowed;
            if (raw.RealFail) return SlotOutcome.Rough;
            return SlotOutcome.Performed;
        }

        public static bool CountsForMastery(SlotOutcome outcome) => outcome == SlotOutcome.Performed;

        public static bool CountsForDebut(SlotOutcome outcome) =>
            outcome == SlotOutcome.Performed || outcome == SlotOutcome.Rough;

        /// <summary>True only if the gig was not cut short and at least one slot was Performed or Rough.</summary>
        public static bool RewardGate(IEnumerable<SlotOutcome> outcomes, bool cutShort)
        {
            if (cutShort || outcomes == null) return false;
            return outcomes.Any(CountsForDebut);
        }
    }
}
