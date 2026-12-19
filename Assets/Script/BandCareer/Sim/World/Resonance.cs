using System;

namespace BandCareer.Sim
{
    /// <summary>
    /// A song's hidden, save-specific modifiers, drawn from the band seed (nothing stored, so songs adopted later
    /// are covered and reloading never rerolls). Live resonance is in reaction points (S1-rules 4.6); recorded
    /// resonance is in appeal points (S2), correlated with live but not the same.
    /// </summary>
    public static class Resonance
    {
        public static double Live(ulong seed, string songKey, ResonanceTuning t)
        {
            var rng = Rng.For(seed, "resonance", "live", songKey);
            return Draw(ref rng, t);
        }

        /// <summary>A song's luck is only a head start: it wears off as the band plays it, and what they do with it takes over.</summary>
        public static double LiveNow(ulong seed, string songKey, int plays, ReceptionTuning t) =>
            Live(seed, songKey, t.Resonance) * t.LuckFadePlays / (t.LuckFadePlays + plays);

        /// <summary>
        /// ρ × live + √(1−ρ²) × an independent draw from the same spread. Great live songs are more likely than not
        /// to be good records, never certain to be.
        /// </summary>
        public static double Recorded(ulong seed, string songKey, ResonanceTuning t, double correlation)
        {
            var rng = Rng.For(seed, "resonance", "recorded", songKey);
            double own = Draw(ref rng, t);
            double rho = Math.Max(-1, Math.Min(1, correlation));
            return rho * Live(seed, songKey, t) + Math.Sqrt(1 - rho * rho) * own;
        }

        /// <summary>
        /// An EP's or album's hidden resonance (S3), drawn once per release from the seed and keyed on the release and its
        /// tracklist, so a different tracklist is a different record. Narrower than a song's (album.resonance).
        /// </summary>
        public static double Album(ulong seed, Release release, ResonanceTuning t)
        {
            var rng = Rng.For(seed, "resonance", "album", release.Id, string.Join(",", release.Tracks));
            return Draw(ref rng, t);
        }

        private static double Draw(ref Rng rng, ResonanceTuning t)
        {
            double band = rng.NextDouble();
            double magnitude;
            if (band < t.SmallShare) magnitude = rng.Range(0, t.Small);
            else if (band < t.SmallShare + t.MediumShare) magnitude = rng.Range(t.Small, t.Medium);
            else magnitude = rng.Range(t.Medium, t.Large);
            return rng.Chance(0.5) ? magnitude : -magnitude;
        }
    }
}
