using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>Mastery, recent results and debut of a repertoire entry (S1-rules 4.2).</summary>
    public static class RepertoireRules
    {
        /// <summary>Mastery earned by one slot: only Performed earns, by percent and full combo.</summary>
        public static int PointsFor(SlotOutcome outcome, double percent, bool fullCombo, MasteryTuning t, bool goldStars = false)
        {
            if (outcome != SlotOutcome.Performed) return 0;
            if (fullCombo) return t.Fc;
            // Gold stars are enough (Yaniv, 2026-12-17: "a gold star, which is already high, should be enough to master it").
            if (goldStars) return Math.Max(t.GoldStars, t.P98);
            if (percent >= 0.98) return t.P98;
            if (percent >= 0.95) return t.P95;
            if (percent >= 0.90) return t.P90;
            if (percent >= 0.80) return t.P80;
            return t.Below;
        }

        /// <summary>
        /// Records one manual slot on the entry (the caller owns the copy it passes) and returns the mastery
        /// points gained. Recent and best/FC only take Performed results; the debut only comes at a gig.
        /// </summary>
        public static int ApplyManual(RepertoireEntry entry, SongPerformance perf, GameDate date, Tuning tuning, bool atGig)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            if (perf == null) throw new ArgumentNullException(nameof(perf));

            int gained = PointsFor(perf.Outcome, perf.Percent, perf.FullCombo, tuning.Mastery, perf.GoldStars);
            entry.MasteryPoints += gained;

            if (perf.Outcome == SlotOutcome.Performed)
            {
                entry.Recent.Add(new ManualResult { Percent = perf.Percent, FullCombo = perf.FullCombo, Date = date });
                int window = tuning.Reception.Simulated.AbilityWindow;
                if (entry.Recent.Count > window) entry.Recent.RemoveRange(0, entry.Recent.Count - window);
                if (perf.Percent > entry.BestPercent) entry.BestPercent = perf.Percent;
                if (perf.FullCombo) entry.FcCount++;
            }

            // Played for real, even if slowed or rough; skipped, unreached and simulated slots are not plays.
            if (perf.Outcome == SlotOutcome.Performed || perf.Outcome == SlotOutcome.Rough || perf.Outcome == SlotOutcome.Slowed)
            {
                entry.TimesPlayed++;
            }

            if (atGig && !entry.DebutOn.HasValue && PerformanceRules.CountsForDebut(perf.Outcome))
            {
                entry.DebutOn = date;
            }

            return gained;
        }

        public static bool IsMastered(RepertoireEntry entry, Tuning tuning) => entry.MasteryPoints >= tuning.Mastery.MasteredAt;

        public static bool IsEligible(RepertoireEntry entry, Tuning tuning) => IsMastered(entry, tuning) && entry.Debuted;
    }
}
