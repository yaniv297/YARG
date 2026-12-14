using System;

namespace BandCareer.Sim
{
    /// <summary>
    /// Compatibility: how likely a scene's people are to enjoy a song if they hear it, −1..+1. Hidden; never shown
    /// to the player. Compatibility is not appeal: it opens the door, and resonance, familiarity and the performance
    /// decide how a song actually goes down (Reception).
    /// Scenes with reference songs use the hybrid taste (World/Taste.cs); scenes without (test worlds) use the
    /// legacy additive Likes: Σ weight × (value − 5)/5 ÷ Σ|weight|.
    /// </summary>
    public static class Fit
    {
        public static double Of(SongProfile song, SceneDef scene)
        {
            if (scene.Taste != null) return scene.Taste.Fit(song);
            return Additive(song, scene);
        }

        /// <summary>The parts of a fit, for the designer view and GigSim.</summary>
        public static Breakdown Explain(SongProfile song, SceneDef scene)
        {
            if (scene.Taste != null) return scene.Taste.Explain(song);
            return new Breakdown("fit " + scene.Id, Additive(song, scene), "additive likes");
        }

        private static double Additive(SongProfile song, SceneDef scene)
        {
            double sum = 0, weights = 0;
            foreach (var like in scene.Likes)
            {
                sum += like.Value * (song[like.Key] - SongCatalog.Neutral) / SongCatalog.Neutral;
                weights += Math.Abs(like.Value);
            }

            return weights <= 0 ? 0 : Math.Max(-1, Math.Min(1, sum / weights));
        }
    }
}
