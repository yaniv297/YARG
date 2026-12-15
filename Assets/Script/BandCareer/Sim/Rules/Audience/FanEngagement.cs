using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// FANS-devotion T89, run every Monday: engaged fans drift to dormant when nothing reaches them, dormant fans wake when
    /// something does, and dormant fans move on for good (lost) very slowly, devoted hardly ever. What reaches fans follows
    /// reach: a gig in the week reaches London fans; the band's records being played (new or old) reach fans everywhere in
    /// proportion to the plays. Never punishes taking time over an album: drift is slow and old records keep fans engaged.
    /// </summary>
    internal static class FanEngagement
    {
        public static void Run(World world, CareerState s, Breakdown bd = null)
        {
            var t = world.Tuning.Fans;
            var today = s.Today;
            // PACKED T97: turned-away keenness fades.
            double fade = Math.Pow(0.5, 1 / Math.Max(0.1, world.Tuning.Atmosphere.TurnedAwayWeeks));
            foreach (var sc in s.TurnedAway.Keys.ToList()) { s.TurnedAway[sc] *= fade; if (s.TurnedAway[sc] < 0.5) s.TurnedAway.Remove(sc); }
            WordOfMouth.Week(world, s); // T136
            bool gigThisWeek = s.Gigs.Any(g => g.Date.Day > today.Day - 7 && g.Date.Day <= today.Day);
            foreach (var sceneId in s.Fans.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList())
            {
                var f = s.Fans[sceneId];
                if (f == null || f.Everywhere + f.AllDormant <= 0) continue;
                double plays = s.Recordings.Sum(r => r.Scenes != null && r.Scenes.TryGetValue(sceneId, out var a) ? a.LastListens : 0)
                               + s.Releases.Sum(r => r.Album?.Scenes != null && r.Album.Scenes.TryGetValue(sceneId, out var a) ? a.LastListens : 0);
                double listened = Math.Min(1, plays / Math.Max(1, f.Everywhere) * t.ListenReach);
                double london = 1 - (1 - listened) * (1 - (gigThisWeek ? t.GigReach : 0));
                double elsewhere = listened;
                var rng = Rng.For(s.Seed, "fan-engagement", sceneId, today.Day);

                Tier(ref f.Casual, ref f.CasualDormant, ref f.Lost, london, t.CasualDormantWeeks, t.CasualLostWeeks, t, ref rng);
                Tier(ref f.Established, ref f.EstablishedDormant, ref f.Lost, london, t.EstablishedDormantWeeks, t.EstablishedLostWeeks, t, ref rng);
                Tier(ref f.Devoted, ref f.DevotedDormant, ref f.Lost, london, t.DevotedDormantWeeks, t.DevotedLostWeeks, t, ref rng);
                Tier(ref f.ElsewhereCasual, ref f.ElsewhereCasualDormant, ref f.ElsewhereLost, elsewhere, t.CasualDormantWeeks, t.CasualLostWeeks, t, ref rng);
                Tier(ref f.ElsewhereEstablished, ref f.ElsewhereEstablishedDormant, ref f.ElsewhereLost, elsewhere, t.EstablishedDormantWeeks, t.EstablishedLostWeeks, t, ref rng);
                Tier(ref f.ElsewhereDevoted, ref f.ElsewhereDevotedDormant, ref f.ElsewhereLost, elsewhere, t.DevotedDormantWeeks, t.DevotedLostWeeks, t, ref rng);
                Eras.Cap(f); // T91: lost fans leave their eras too
                bd?.Add(sceneId, f.AllDormant, "reached in London " + london.ToString("0.00") + ", elsewhere " + elsewhere.ToString("0.00"));
            }
        }

        /// <summary>Weekly hazard for a half-life in weeks.</summary>
        private static double Hazard(double halfLifeWeeks) => halfLifeWeeks <= 0 ? 1 : 1 - Math.Pow(0.5, 1 / halfLifeWeeks);

        private static int Whole(double x, ref Rng rng) => Math.Max(0, (int) Math.Floor(x + rng.NextDouble()));

        private static void Tier(ref int engaged, ref int dormant, ref int lost, double reached, double dormantWeeks, double lostWeeks, FansTuning t, ref Rng rng)
        {
            int toDormant = Math.Min(engaged, Whole(engaged * Hazard(dormantWeeks) * (1 - reached), ref rng));
            int toEngaged = Math.Min(dormant, Whole(dormant * reached * t.Reawaken, ref rng));
            int toLost = Math.Min(dormant - toEngaged, Whole(dormant * Hazard(lostWeeks), ref rng));
            engaged += toEngaged - toDormant;
            dormant += toDormant - toEngaged - toLost;
            lost += toLost;
        }
    }
}
