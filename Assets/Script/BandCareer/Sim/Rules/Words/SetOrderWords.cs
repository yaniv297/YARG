using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    public static partial class Words
    {
        /// <summary>A scene counts for the setlist hint when it is at least this share of the venue's usual crowd.</summary>
        public const double HintSceneShare = 0.3;

        /// <summary>
        /// V4: at most one short line for the setlist screen about the planned order, for the venue's usual crowd: a run that
        /// would tire it, a closer that isn't its kind of ending, or a quiet opener for a crowd that likes it loud. Words only,
        /// never how the gig will go. Null when there's nothing worth saying (or under three songs).
        /// </summary>
        public static string SetOrderHint(World world, CareerState state, Booking booking, IReadOnlyList<string> songKeys)
        {
            if (booking?.VenueId == null || songKeys == null || songKeys.Count < 3) return null;
            var venue = world.City.Venues.FirstOrDefault(v => v.Id == booking.VenueId);
            var t = world.Tuning.Reception.SetOrder;
            var scenes = SetOrder.Shares(venue).Where(kv => kv.Value >= HintSceneShare).OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal)
                .Select(kv => world.Scenes.FirstOrDefault(s => s.Id == kv.Key)).Where(s => s?.Pacing != null).ToList();
            if (scenes.Count == 0) return null;
            var profiles = songKeys.Select(k => SetOrder.ProfileOf(world, state, k)).ToList();

            // a run that would tire one of its crowds
            foreach (var scene in scenes)
            {
                var kind = scene.Pacing.TiresOfRun;
                int run = 0, longest = 0;
                foreach (var p in profiles)
                {
                    run = SetOrder.Is(t, p, kind) ? run + 1 : 0;
                    longest = Math.Max(longest, run);
                }

                if (longest > scene.Pacing.TiresAfter)
                    return Fill((kind == SetOrder.Loud ? SetOrderWordTemplates.HintTiredLoud : SetOrderWordTemplates.HintTiredQuiet)[0], scene: SceneName(world, scene.Id));
            }

            // a closer that isn't the main crowd's kind of ending
            var main = scenes[0];
            var taste = main.Pacing.Closer;
            if (taste != null && taste.Count > 0 && SetOrder.CloserFit(world, new Dictionary<string, double> { [main.Id] = 1 }, profiles[profiles.Count - 1]) < 0.45)
            {
                string top = taste.OrderByDescending(a => a.Value).ThenBy(a => a.Key, StringComparer.Ordinal).First().Key;
                var pool = top == "sing_along" || top == "catchiness" ? SetOrderWordTemplates.HintCloserSingAlong
                    : top == "intimacy" || top == "emotional_intensity" ? SetOrderWordTemplates.HintCloserHeartfelt
                    : top == "energy" ? SetOrderWordTemplates.HintCloserLoud
                    : SetOrderWordTemplates.HintCloserEpic;
                return Fill(pool[0], scene: SceneName(world, main.Id));
            }

            // a quiet opener for a crowd that likes it loud
            if (main.Pacing.EnjoysRun == SetOrder.Loud && SetOrder.Is(t, profiles[0], SetOrder.Quiet)) return SetOrderWordTemplates.HintQuietOpener[0];
            return null;
        }
    }
}
