using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Picks an archetype's subjects, slot by slot, seeded: weighted by each selector, leaning away from subjects used by recent
    /// events (events.recentSubjectFactor), and never pairing a real artist with a song, recording or record they originally recorded
    /// (<see cref="OriginalArtist"/>). When a later slot finds nothing, earlier picks are tried again without the failed choice, so
    /// a valid set is found whenever one exists. No valid set = the archetype isn't eligible this time.
    /// </summary>
    public static class EventSubjects
    {
        /// <summary>Most draws one pick may take before giving up (keeps a pathological archetype cheap).</summary>
        private const int MaxDraws = 200;

        /// <summary>The picked subjects by slot, or null when no valid set exists.</summary>
        public static Dictionary<string, EventSubject> Pick(EventContext ctx, IReadOnlyList<SubjectSpec> specs, ref Rng rng)
        {
            var chosen = new Dictionary<string, EventSubject>();
            int draws = 0;
            return Fill(ctx, specs, 0, chosen, ref rng, ref draws) ? chosen : null;
        }

        /// <summary>The candidates for one slot after the pairing rule and the lean away from recent subjects (the designer view).</summary>
        public static List<SubjectCandidate> Candidates(EventContext ctx, SubjectSpec spec, IReadOnlyDictionary<string, EventSubject> chosen)
        {
            var list = new List<SubjectCandidate>();
            foreach (var c in spec.Pick(ctx, chosen))
            {
                if (c == null || c.Subject == null || !(c.Weight > 0)) continue;
                if (chosen.Values.Any(x => x.Key == c.Subject.Key)) continue;
                if (chosen.Values.Any(x => OriginalArtist.Clash(ctx, c.Subject, x))) continue;
                double w = c.Weight * (ctx.UsedRecently(c.Subject) ? ctx.Tuning.Events.RecentSubjectFactor : 1);
                if (w > 0) list.Add(new SubjectCandidate(c.Subject, w));
            }

            return list;
        }

        private static bool Fill(EventContext ctx, IReadOnlyList<SubjectSpec> specs, int i, Dictionary<string, EventSubject> chosen, ref Rng rng, ref int draws)
        {
            if (i >= specs.Count) return true;
            var spec = specs[i];
            var pool = Candidates(ctx, spec, chosen);
            while (pool.Count > 0 && draws < MaxDraws)
            {
                draws++;
                int k = Draw(pool, ref rng);
                chosen[spec.Slot] = pool[k].Subject;
                if (Fill(ctx, specs, i + 1, chosen, ref rng, ref draws)) return true;
                chosen.Remove(spec.Slot);
                pool.RemoveAt(k);
            }

            return false;
        }

        /// <summary>A weighted index into the pool.</summary>
        internal static int Draw(IReadOnlyList<SubjectCandidate> pool, ref Rng rng)
        {
            double sum = pool.Sum(c => c.Weight);
            double x = rng.NextDouble() * sum;
            for (int j = 0; j < pool.Count; j++)
            {
                x -= pool[j].Weight;
                if (x < 0) return j;
            }

            return pool.Count - 1;
        }
    }

    /// <summary>An archetype that can happen now: its subjects, the variants that fit, and its weight with boosters applied.</summary>
    public sealed class EventCandidate
    {
        public EventArchetype Archetype;
        public Dictionary<string, EventSubject> Subjects;
        public List<VariantDef> Variants = new List<VariantDef>();
        /// <summary>Weight times every true booster's factor.</summary>
        public double Weight;
        /// <summary>The boosters that were true (the designer view).</summary>
        public List<BoosterDef> Boosted = new List<BoosterDef>();
    }

    /// <summary>
    /// Whether an archetype can happen now (specs/S4-events.md "Conditions, subjects and boosters"): its conditions hold, every
    /// subject slot finds a valid subject, and at least one variant fits. Boosters only multiply the weight of an archetype that is
    /// already eligible. Cooldowns, one-time and the frequency bands are the engine's (T57).
    /// </summary>
    public static class EventEligibility
    {
        /// <summary>The candidate, or null when the archetype isn't eligible.</summary>
        public static EventCandidate Check(EventContext ctx, EventArchetype a, ref Rng rng)
        {
            ctx.Archetype = a;
            if (!a.Conditions.Evaluate(ctx)) return null;
            var subjects = EventSubjects.Pick(ctx, a.Subjects, ref rng);
            if (subjects == null) return null;
            var variants = a.Variants.Where(v => v.Conditions.Evaluate(ctx)).ToList();
            if (a.Variants.Count > 0 && variants.Count == 0) return null;
            var c = new EventCandidate { Archetype = a, Subjects = subjects, Variants = variants, Weight = a.Weight };
            foreach (var b in a.Boosters)
            {
                if (!b.When.Evaluate(ctx)) continue;
                c.Weight *= b.Factor;
                c.Boosted.Add(b);
            }

            return c;
        }
    }
}
