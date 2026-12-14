using System;

namespace BandCareer.Sim
{
    public sealed partial class Career
    {
        /// <summary>
        /// A song's current popularity, 0..100 (S2-singles "Popularity"): how many people care about it right now, on a log
        /// scale. Not recognition (who has heard it) and not the fans' attachment (how much they care, per scene), though
        /// both feed it. A released song uses its recording's weekly figure (engaged listeners, the lasting core and London
        /// fans who like it live); an unreleased one only the live side: fans who know it × their attachment, when positive.
        /// A released song never reads lower than its live side alone, so a live favourite doesn't drop to 0 in the days
        /// between its release and the first Monday that counts it.
        /// </summary>
        public double Popularity(CareerState state, string songKey)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            double live = Math.Min(100, Tuning.Release.PopularityPerDecade * Math.Log10(1 + Listening.LiveCare(state, songKey)));
            var rec = Reception.ReleasedRecording(state, songKey);
            return rec == null ? live : Math.Max(rec.Popularity, live);
        }
    }
}
