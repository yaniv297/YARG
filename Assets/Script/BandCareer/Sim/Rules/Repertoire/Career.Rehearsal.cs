using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    public sealed class RehearsalLine
    {
        public string SongKey;
        public SlotOutcome Outcome;
        public int PointsGained;
        public bool Mastered;
    }

    public sealed class RehearsalSummary
    {
        public List<RehearsalLine> Songs = new List<RehearsalLine>();
    }

    public sealed partial class Career
    {
        /// <summary>
        /// Manual plays outside a gig: mastery only. No in-game time, no debut. A song that isn't in the
        /// repertoire is an error (ArgumentException, and nothing changes).
        /// </summary>
        public Outcome<RehearsalSummary> RecordRehearsal(CareerState state, IEnumerable<RawSlotResult> results)
        {
            var list = (results ?? Enumerable.Empty<RawSlotResult>()).ToList();
            foreach (var r in list)
            {
                if (!state.Repertoire.ContainsKey(r.SongKey))
                    throw new ArgumentException("song not in the repertoire: " + r.SongKey, nameof(results));
            }

            var next = state.Clone();
            var summary = new RehearsalSummary();
            foreach (var raw in list)
            {
                var entry = next.Repertoire[raw.SongKey];
                var perf = new SongPerformance
                {
                    SongKey = raw.SongKey,
                    Outcome = PerformanceRules.Classify(raw),
                    Percent = raw.BestHumanPercent,
                    FullCombo = raw.BestHumanFullCombo,
                    GoldStars = raw.BestHumanGoldStars,
                };
                int gained = RepertoireRules.ApplyManual(entry, perf, next.Today, Tuning, false);
                summary.Songs.Add(new RehearsalLine
                {
                    SongKey = raw.SongKey,
                    Outcome = perf.Outcome,
                    PointsGained = gained,
                    Mastered = RepertoireRules.IsMastered(entry, Tuning),
                });
            }

            return new Outcome<RehearsalSummary>(next, summary);
        }
    }
}
