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

        /// <summary>T137: how many of the scene's casual fans are still keen on <paramref name="date"/>.</summary>
        public static double Keen(World world, CareerState s, string sceneId, GameDate date)
        {
            if (s.Keen == null || !s.Keen.TryGetValue(sceneId, out var n) || n <= 0) return 0;
            for (int d = s.Today.Day + 1; d <= date.Day; d++)
                if (new GameDate(d).IsMonday) n *= KeenFade(world);
            return Math.Min(n, s.FansIn(sceneId).Casual);
        }

        /// <summary>T137: tonight's new fans are keen; those who went deeper or drifted off leave the keen ones in proportion.</summary>
        public static void KeenAfterGig(CareerState next, SceneFanChange change)
        {
            next.Keen.TryGetValue(change.SceneId, out var keen);
            int left = change.CasualBefore;
            if (left > 0) keen *= Math.Max(0, 1 - (change.Promoted + change.DriftedAway) / (double) left);
            keen += change.NewCasual;
            if (keen > 0) next.Keen[change.SceneId] = keen;
        }

        public static void Week(World world, CareerState s)
        {
            foreach (var k in s.Keen.Keys.ToList())
            {
                s.Keen[k] *= KeenFade(world);
                if (s.Keen[k] < 0.1) s.Keen.Remove(k);
            }

            foreach (var pool in new[] { s.TalkFriends, s.TalkCurious })
                foreach (var k in pool.Keys.ToList())
                {
                    pool[k] *= Fade(world);
                    if (pool[k] < 0.1) pool.Remove(k);
                }
        }

        /// <summary>After a gig: the ones who came are no longer waiting to come, and tonight's crowd starts talking.</summary>
        public static void AfterGig(World world, CareerState before, CareerState next, VenueDef venue, Crowd crowd, GigResult result,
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
                double circle = Circle(world, next, g.Key);
                var change = result.Fans.FirstOrDefault(f => f.SceneId == g.Key);
                double meaning = change?.Meaning ?? 1;
                double returning = Math.Min(1, t.ReturningTalk * meaning);
                double keen = change == null || change.CasualBefore <= 0 || !before.Keen.TryGetValue(g.Key, out var k0) ? 0 : Math.Min(1, k0 / change.CasualBefore);
                double friends = 0, curious = 0;
                foreach (var seg in g)
                {
                    double talk = t.FullReaction <= 0 ? 0 : Math.Max(0, Math.Min(1, (reactionOf(g.Key, seg.Group) ?? 0) / t.FullReaction));
                    // How new the band is to them: lately won fans and first-timers talk at full, the others much less.
                    double fresh = seg.Group == CrowdGroup.Casual ? keen
                        : seg.Group == CrowdGroup.Local ? (change == null || change.Locals <= 0 ? 1 : Math.Max(0, Math.Min(1, (change.Newcomers - change.Brought - change.Curious) / change.Locals)))
                        : seg.IsFan ? 0 : 1;
                    talk *= fresh + (1 - fresh) * returning;
                    if (seg.IsFan) friends += seg.Count * talk * t.FriendsPerFan;
                    curious += seg.Count * talk * t.CuriousPerHead;
                }

                friends += result.Fans.Where(f => f.SceneId == g.Key).Sum(f => f.NewCasual) * t.FriendsPerFan; // won over tonight: they're talking
                left *= circle;
                Add(next.TalkFriends, g.Key, friends * left);
                Add(next.TalkCurious, g.Key, curious * left);
                var p = part.Add(g.Key, (friends + curious) * left);
                p.Add("how far talk carries", circle);
                p.Add("friends of fans", friends * left);
                p.Add("curious newcomers", curious * left);
                part.Value += p.Value;
            }
        }

        /// <summary>
        /// How far talk carries, 0..1: freely within the live circle plus the people in London who heard the band's records and
        /// liked them, less beyond. Hearing a record nobody likes (a promoted weak single) carries no talk (12-16).
        /// </summary>
        internal static double Circle(World world, CareerState s, string sceneId)
        {
            double live = world.Tuning.Talk.LiveCircle;
            if (live <= 0) return 1;
            int audience = world.SceneAudience(sceneId);
            double liked = s.Recordings.Where(r => r.IsOut(s.Today)).Select(r => Reception.LocalLiked(world, s, r, sceneId) * audience).DefaultIfEmpty(0).Max();
            double reach = live + liked;
            return reach / (reach + s.FansIn(sceneId).Total);
        }

        private static double KeenFade(World world) => Math.Pow(0.5, 1 / Math.Max(0.1, world.Tuning.Talk.KeenHalfLifeWeeks));

        private static double Fade(World world) => Math.Pow(0.5, 1 / Math.Max(0.1, world.Tuning.Talk.HalfLifeWeeks));

        private static void Add(Dictionary<string, double> pool, string sceneId, double n)
        {
            if (n > 0) pool[sceneId] = (pool.TryGetValue(sceneId, out var v) ? v : 0) + n;
        }
    }
}
