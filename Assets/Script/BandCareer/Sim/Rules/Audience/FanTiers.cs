using System;

namespace BandCareer.Sim
{
    /// <summary>
    /// FANS-devotion T90: what each tier does with records. A scene's fans hear a new release, dig into older records and
    /// talk about what they like according to their mix of casual, established and devoted fans (dormant ones at a fraction).
    /// Devotion raises how much fans listen and talk; it never changes how much anyone likes a record.
    /// </summary>
    internal static class FanTiers
    {
        /// <summary>The follow-rate factor for a scene's fans: weighted by tier, dormant fans at dormantFollow of their tier.</summary>
        public static double Follow(Tuning tuning, CareerState s, string sceneId, bool deep)
        {
            var t = tuning.Fans;
            if (s.Fans == null || !s.Fans.TryGetValue(sceneId, out var f) || f == null || f.Everywhere <= 0) return 1;
            double c = deep ? t.DeepCasual : t.FollowCasual, e = deep ? t.DeepEstablished : t.FollowEstablished, d = deep ? t.DeepDevoted : t.FollowDevoted;
            double casual = f.Casual + f.ElsewhereCasual, est = f.Established + f.ElsewhereEstablished, dev = f.Devoted + f.ElsewhereDevoted;
            double casualD = f.CasualDormant + f.ElsewhereCasualDormant, estD = f.EstablishedDormant + f.ElsewhereEstablishedDormant,
                devD = f.DevotedDormant + f.ElsewhereDevotedDormant;
            double weighted = casual * c + est * e + dev * d + t.DormantFollow * (casualD * c + estD * e + devD * d);
            return weighted / f.Everywhere;
        }

        /// <summary>The word-of-mouth factor for a scene's fans who took to a record (engaged fans by tier; the public is 1).</summary>
        public static double Talk(Tuning tuning, CareerState s, string sceneId)
        {
            var t = tuning.Fans;
            if (s.Fans == null || !s.Fans.TryGetValue(sceneId, out var f) || f == null) return 1;
            double casual = f.Casual + f.ElsewhereCasual, est = f.Established + f.ElsewhereEstablished, dev = f.Devoted + f.ElsewhereDevoted;
            double n = casual + est + dev;
            return n <= 0 ? 1 : (casual + est * t.TalkEstablished + dev * t.TalkDevoted) / n;
        }

        /// <summary>A scene's weight for word of mouth spilling in: its size times how compatible the record is there.</summary>
        public static double SpillWeight(Tuning tuning, double worldSize, double appeal) =>
            worldSize * Math.Max(tuning.Fans.SpillCompatFloor, appeal - tuning.Release.LikeMid + 0.15);
    }
}
