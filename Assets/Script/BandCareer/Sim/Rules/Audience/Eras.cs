using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// FANS-devotion T91: which eras a scene's fans are attached to. Overlapping counts per era id: a fan joins the era they
    /// discovered the band in, and a later era by taking to a record from it. Never added together as people, and never
    /// more than the fans there are. Era 0 = before the band's first recognised era.
    /// </summary>
    internal static class Eras
    {
        public static int Current(CareerState s)
        {
            var eras = s.Identity?.Eras;
            if (eras == null || eras.Count == 0) return 0;
            var open = eras.LastOrDefault(e => e.End == null) ?? eras[eras.Count - 1];
            return open.Id;
        }

        /// <summary>New fans discovered the band in the current era.</summary>
        public static void Discovered(CareerState s, string sceneId, int n)
        {
            if (n <= 0 || !s.Fans.TryGetValue(sceneId, out var f)) return;
            Join(f, Current(s), n);
        }

        /// <summary>Existing fans who took to a release from the current era become attached to it too (share of them).</summary>
        public static void TookTo(World world, CareerState s, string sceneId, double fans)
        {
            if (fans <= 0 || !s.Fans.TryGetValue(sceneId, out var f)) return;
            Join(f, Current(s), (int) Math.Floor(fans * world.Tuning.Fans.EraJoinShare));
        }

        public static void Cap(SceneFans f)
        {
            if (f.EraAttachment == null) return;
            int max = f.Everywhere;
            foreach (var k in f.EraAttachment.Keys.ToList())
                if (f.EraAttachment[k] > max) f.EraAttachment[k] = max;
        }

        private static void Join(SceneFans f, int era, int n)
        {
            f.EraAttachment ??= new System.Collections.Generic.Dictionary<int, int>();
            f.EraAttachment[era] = Math.Min(f.Everywhere, (f.EraAttachment.TryGetValue(era, out var v) ? v : 0) + n);
        }
    }
}
