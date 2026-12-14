namespace BandCareer.Sim
{
    /// <summary>
    /// A song's hidden, save-specific modifiers, drawn from the band seed (nothing stored, so songs adopted later
    /// are covered and reloading never rerolls). Live resonance is in reaction points (S1-rules 4.6).
    /// </summary>
    public static class Resonance
    {
        public static double Live(ulong seed, string songKey, ResonanceTuning t)
        {
            var rng = Rng.For(seed, "resonance", "live", songKey);
            double band = rng.NextDouble();
            double magnitude;
            if (band < t.SmallShare) magnitude = rng.Range(0, t.Small);
            else if (band < t.SmallShare + t.MediumShare) magnitude = rng.Range(t.Small, t.Medium);
            else magnitude = rng.Range(t.Medium, t.Large);
            return rng.Chance(0.5) ? magnitude : -magnitude;
        }
    }
}
