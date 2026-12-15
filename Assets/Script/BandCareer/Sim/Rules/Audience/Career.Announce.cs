using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>The result of announcing: the announcement, and whether it was new (a repeat changes nothing).</summary>
    public sealed class AnnounceResult
    {
        public Announcement Announcement;
        public bool New;
        public int Woken;
    }

    public sealed partial class Career
    {
        /// <summary>
        /// FANS-devotion T92: announce an album project or a tour, at any point. Wakes dormant fans in proportion to ordinary
        /// plus pent-up anticipation, lifts buzz and posts the news. Announcing the same project (or a second tour) while one
        /// is open changes nothing. Free.
        /// </summary>
        public Outcome<AnnounceResult> Announce(CareerState state, AnnouncementKind kind, int? projectId = null)
        {
            var t = Tuning.Fans;
            if (kind == AnnouncementKind.Album)
            {
                var project = state.Projects.FirstOrDefault(p => p.Id == projectId);
                if (project == null) throw new ArgumentException("no such project: " + projectId);
                if (project.ReleaseId.HasValue) throw new InvalidOperationException("that record is already out");
            }

            var open = state.Announcements.FirstOrDefault(a => !a.Expired && a.FulfilledOn == null && a.Kind == kind && a.ProjectId == (kind == AnnouncementKind.Album ? projectId : null));
            if (open != null) return new Outcome<AnnounceResult>(state, new AnnounceResult { Announcement = open, New = false });

            var next = state.Clone();
            var ann = new Announcement
            {
                Id = next.TakeId(), Kind = kind, ProjectId = kind == AnnouncementKind.Album ? projectId : null, Date = next.Today,
                ExpiresOn = next.Today.AddDays(t.AnnounceExpireDays),
            };
            var rng = Rng.For(next.Seed, "announce", ann.Id);
            foreach (var sc in next.Fans.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList())
            {
                var f = next.Fans[sc];
                double pent = Anticipation.PentUp(World, next, f);
                ann.PentUp = Math.Max(ann.PentUp, pent);
                double share = Math.Min(1, t.AnnounceWake * (Anticipation.Ordinary(World, f) + pent));
                ann.Woken += Wake(ref f.Casual, ref f.CasualDormant, share, ref rng) + Wake(ref f.Established, ref f.EstablishedDormant, share, ref rng)
                             + Wake(ref f.Devoted, ref f.DevotedDormant, share, ref rng) + Wake(ref f.ElsewhereCasual, ref f.ElsewhereCasualDormant, share, ref rng)
                             + Wake(ref f.ElsewhereEstablished, ref f.ElsewhereEstablishedDormant, share, ref rng)
                             + Wake(ref f.ElsewhereDevoted, ref f.ElsewhereDevotedDormant, share, ref rng);
            }

            next.Buzz += t.AnnounceBuzz * ann.PentUp;
            next.Announcements.Add(ann);
            var (title, body) = AnnounceWords.For(World, next, ann);
            Post(next, "announcement", title, body);
            return new Outcome<AnnounceResult>(next, new AnnounceResult { Announcement = ann, New = true, Woken = ann.Woken });
        }

        private static int Wake(ref int engaged, ref int dormant, double share, ref Rng rng)
        {
            int n = Math.Min(dormant, (int) Math.Floor(dormant * share + rng.NextDouble()));
            dormant -= n;
            engaged += n;
            return n;
        }
    }

    /// <summary>T92, every Monday: announcements are fulfilled when the album comes out or the band plays, and expire if nothing comes.</summary>
    internal static class Announcements
    {
        public static void Week(World world, CareerState s)
        {
            foreach (var a in s.Announcements.Where(x => !x.Expired && x.FulfilledOn == null))
            {
                bool done = a.Kind == AnnouncementKind.Album
                    ? s.Projects.Any(p => p.Id == a.ProjectId && p.ReleaseId.HasValue && s.Releases.Any(r => r.Id == p.ReleaseId && r.Date <= s.Today))
                    : s.Gigs.Any(g => g.Date > a.Date);
                if (done) a.FulfilledOn = s.Today;
                else if (s.Today > a.ExpiresOn) a.Expired = true;
            }
        }

        /// <summary>The boost an album release gets from its announcement in its first weeks (0 without one).</summary>
        public static double AlbumFollow(World world, CareerState s, Release rel)
        {
            var t = world.Tuning.Fans;
            var project = s.Projects.FirstOrDefault(p => p.ReleaseId == rel.Id);
            if (project == null || s.Today.DaysSince(rel.Date) > t.AnnounceBoostDays) return 0;
            var a = s.Announcements.FirstOrDefault(x => x.Kind == AnnouncementKind.Album && x.ProjectId == project.Id && !x.Expired);
            return a == null ? 0 : t.AnnounceFollow * a.PentUp;
        }

        /// <summary>Ticket demand boost from an announced tour: until its first gig and a little after.</summary>
        public static double TourDemand(World world, CareerState s)
        {
            var t = world.Tuning.Fans;
            var a = s.Announcements.LastOrDefault(x => x.Kind == AnnouncementKind.Tour && !x.Expired);
            if (a == null) return 0;
            if (a.FulfilledOn.HasValue && s.Today.DaysSince(a.FulfilledOn.Value) > t.AnnounceBoostDays) return 0;
            return t.AnnounceDemand * a.PentUp;
        }
    }
}
