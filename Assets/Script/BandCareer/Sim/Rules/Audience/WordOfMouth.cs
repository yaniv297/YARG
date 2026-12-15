using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// EARLY (T136): who hears about the band from people who were there. Two pools of people per scene, kept on the state:
    /// friends of fans (TalkFriends) and curious newcomers (TalkCurious). A gig draws on both and adds to both.
    /// </summary>
    internal static class WordOfMouth
    {
        /// <summary>How many of a pool come to one gig: the share who come, less at a venue that doesn't suit the scene.</summary>
        public static double ComeShare(World world, VenueDef venue, string sceneId)
        {
            double floor = world.Tuning.Attendance.CasFloor;
            return Math.Min(1, world.Tuning.Talk.Come * (floor + (1 - floor) * venue.Affinity(sceneId)));
        }

        /// <summary>The pool as it will be on <paramref name="date"/>: the weekly fades, and the gigs booked before it.</summary>
        public static double Expected(World world, CareerState s, Dictionary<string, double> pool, string sceneId, GameDate date, bool forecast)
        {
            if (pool == null || !pool.TryGetValue(sceneId, out var n) || n <= 0) return 0;
            if (!forecast) return n;
            for (int d = s.Today.Day + 1; d <= date.Day; d++)
                if (new GameDate(d).IsMonday) n *= Fade(world);
            foreach (var b in s.Bookings)
            {
                if (b.Status != BookingStatus.Booked || !(b.Date < date)) continue;
                var v = world.City.Venues.FirstOrDefault(x => x.Id == b.VenueId);
                if (v != null) n *= 1 - ComeShare(world, v, sceneId);
            }

            return n;
        }

        public static void Week(World world, CareerState s)
        {
            foreach (var pool in new[] { s.TalkFriends, s.TalkCurious })
                foreach (var k in pool.Keys.ToList())
                {
                    pool[k] *= Fade(world);
                    if (pool[k] < 0.1) pool.Remove(k);
                }
        }

        /// <summary>After a gig: the ones who came are no longer waiting to come, and tonight's crowd starts talking.</summary>
        public static void AfterGig(World world, CareerState next, VenueDef venue, Crowd crowd, GigResult result,
            Func<string, CrowdGroup, double?> reactionOf, Breakdown bd)
        {
            var t = world.Tuning.Talk;
            var part = bd.Add("Word of mouth", 0);
            foreach (var pool in new[] { next.TalkFriends, next.TalkCurious })
                foreach (var k in pool.Keys.ToList()) pool[k] *= 1 - ComeShare(world, venue, k);
            if (!result.GatePassed) return;

            foreach (var g in crowd.Segments.Where(x => x.SceneId != null).GroupBy(x => x.SceneId).OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                int audience = world.SceneAudience(g.Key);
                double left = audience <= 0 ? 0 : Math.Max(0, 1 - next.FansIn(g.Key).Total / (double) audience); // friends who are fans already don't count
                double friends = 0, curious = 0;
                foreach (var seg in g)
                {
                    double talk = t.FullReaction <= 0 ? 0 : Math.Max(0, Math.Min(1, (reactionOf(g.Key, seg.Group) ?? 0) / t.FullReaction));
                    if (seg.IsFan) friends += seg.Count * talk * t.FriendsPerFan;
                    curious += seg.Count * talk * t.CuriousPerHead;
                }

                friends += result.Fans.Where(f => f.SceneId == g.Key).Sum(f => f.NewCasual) * t.FriendsPerFan; // won over tonight: they're talking
                Add(next.TalkFriends, g.Key, friends * left);
                Add(next.TalkCurious, g.Key, curious * left);
                var p = part.Add(g.Key, (friends + curious) * left);
                p.Add("friends of fans", friends * left);
                p.Add("curious newcomers", curious * left);
                part.Value += p.Value;
            }
        }

        private static double Fade(World world) => Math.Pow(0.5, 1 / Math.Max(0.1, world.Tuning.Talk.HalfLifeWeeks));

        private static void Add(Dictionary<string, double> pool, string sceneId, double n)
        {
            if (n > 0) pool[sceneId] = (pool.TryGetValue(sceneId, out var v) ? v : 0) + n;
        }
    }
}
