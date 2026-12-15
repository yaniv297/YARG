using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Fans and change (specs/S3-albums.md "Fans, change and the next album"), used by the S2 and album ticks when a release
    /// reaches the band's fans, and by gig reactions. Tolerance of change is a scene value with a spread: within a scene
    /// some fans love unpredictability (high), most want something like before (middle), some want exactly the same (low).
    /// A release's distance from the public identity, past album.change.free, is felt as change: low-tolerance fans like it
    /// less, high-tolerance fans more. Fit to the scene still counts most. Low-tolerance fans who didn't take to it can
    /// lapse (casual first; devoted only after sustained change); lapsed fans hear fresh releases at a reduced rate and can
    /// come back, not as new fans.
    /// </summary>
    internal static class ChangeModel
    {
        internal struct Groups
        {
            public double Low, Mid, High;
        }

        /// <summary>The scene's split into low, middle and high tolerance of change (its changeTolerance shifts it).</summary>
        internal static Groups SplitOf(ChangeTuning t, SceneDef scene)
        {
            double tol = Math.Max(0.1, scene?.ChangeTolerance ?? 1);
            double low = Math.Min(0.9, t.LowShare / tol), high = Math.Min(0.9, t.HighShare * tol);
            if (low + high > 0.95)
            {
                double k = 0.95 / (low + high);
                low *= k;
                high *= k;
            }

            return new Groups { Low = low, Mid = 1 - low - high, High = high };
        }

        /// <summary>How much a sound is felt as change by the band's fans, 0..1. 0 before people know the band for anything.</summary>
        internal static double Felt(World world, CareerState s, IReadOnlyDictionary<string, double> sound, double? free = null)
        {
            var pub = s.Identity?.Public;
            if (pub == null || pub.Count == 0 || sound == null) return 0;
            var t = world.Tuning.Album.Change;
            double d = IdentityModel.Distance(sound, pub);
            return Math.Max(0, Math.Min(1, (d - (free ?? t.Free)) / Math.Max(1e-6, t.Scale)));
        }

        /// <summary>
        /// How a recording is felt (T49): a track of an EP or album (advance singles included) as its record, the record's
        /// average sound; a song on its own past album.change.songFree.
        /// </summary>
        internal static double FeltFor(World world, CareerState s, Recording rec)
        {
            var project = rec.ProjectId.HasValue ? s.Projects.FirstOrDefault(p => p.Id == rec.ProjectId.Value && p.Tracks.Contains(rec.Id)) : null;
            if (project != null)
            {
                var profile = AlbumTracks.ProfileOf(world, s, project.Tracks);
                var avg = world.Attributes.ToDictionary(a => a.Id, a => profile.Has(a.Id) ? profile[a.Id].Average : SongCatalog.Neutral);
                return Felt(world, s, avg);
            }

            return Felt(world, s, SongSound(world, s, rec.SongKey), world.Tuning.Album.Change.SongFree);
        }

        internal static Dictionary<string, double> SongSound(World world, CareerState s, string songKey)
        {
            var profile = AlbumTracks.Profile(world, s, songKey);
            return world.Attributes.ToDictionary(a => a.Id, a => profile[a.Id]);
        }

        /// <summary>The fans' liking: each tolerance group's like of (appeal + its response to the change); low-tolerance fans also hold the stakes against it.</summary>
        internal static double FanLike(Func<double, double> like, double fanAppeal, ChangeTuning t, Groups g, double felt, double stakes) =>
            g.Low * like(fanAppeal - t.LowPenalty * felt - stakes)
            + g.Mid * like(fanAppeal - t.MidPenalty * felt)
            + g.High * like(fanAppeal + t.HighBonus * felt);

        /// <summary>Low-tolerance fans who heard it and didn't take to it, times LapseRate x felt change: how many lapse (before rounding).</summary>
        internal static double LapseShare(Func<double, double> like, double fanAppeal, ChangeTuning t, Groups g, double felt, double stakes) =>
            g.Low * (1 - like(fanAppeal - t.LowPenalty * felt - stakes)) * t.LapseRate * felt;

        /// <summary>
        /// Moves up to n of a scene's engaged fans to lapsed (alienated), by tier weighted for resilience (FANS T91: casual most,
        /// established less, devoted least, more after sustained change). London and elsewhere in proportion. Dormant fans
        /// haven't heard the change and stay. Era attachment never counts more than the fans left.
        /// </summary>
        internal static int Lapse(World world, CareerState s, string sceneId, int n, bool sustained)
        {
            if (n <= 0 || !s.Fans.TryGetValue(sceneId, out var f)) return 0;
            var t = world.Tuning.Album.Change;
            double wc = t.LapseCasual * (f.Casual + f.ElsewhereCasual);
            double we = t.LapseEstablished * (f.Established + f.ElsewhereEstablished);
            double wd = (sustained ? t.LapseDevotedSustained : t.LapseDevoted) * (f.Devoted + f.ElsewhereDevoted);
            double sum = wc + we + wd;
            if (sum <= 0) return 0;
            int nd = (int) Math.Round(n * wd / sum), ne = (int) Math.Round(n * we / sum), nc = Math.Max(0, n - nd - ne);
            var (cl, ce) = Take(f.Casual, f.ElsewhereCasual, nc);
            f.Casual -= cl;
            f.ElsewhereCasual -= ce;
            var (el, ee) = Take(f.Established, f.ElsewhereEstablished, ne);
            f.Established -= el;
            f.ElsewhereEstablished -= ee;
            var (dl, de) = Take(f.Devoted, f.ElsewhereDevoted, nd);
            f.Devoted -= dl;
            f.ElsewhereDevoted -= de;
            f.Lapsed += cl + el + dl;
            f.ElsewhereLapsed += ce + ee + de;
            Eras.Cap(f);
            return cl + ce + el + ee + dl + de;
        }

        /// <summary>n lapsed fans of a scene come back as casual fans (London and elsewhere in proportion). Not new fans.</summary>
        internal static int Return(CareerState s, string sceneId, int n)
        {
            if (n <= 0 || !s.Fans.TryGetValue(sceneId, out var f)) return 0;
            var (l, e) = Take(f.Lapsed, f.ElsewhereLapsed, n);
            f.Lapsed -= l;
            f.ElsewhereLapsed -= e;
            f.Casual += l;
            f.ElsewhereCasual += e;
            return l + e;
        }

        internal static int LapsedIn(CareerState s, string sceneId) => s.Fans.TryGetValue(sceneId, out var f) ? f.Lapsed + f.ElsewhereLapsed : 0;

        /// <summary>Takes up to n from two pools in proportion to their sizes.</summary>
        private static (int a, int b) Take(int a, int b, int n)
        {
            n = Math.Max(0, Math.Min(n, a + b));
            if (n == 0) return (0, 0);
            int fromA = Math.Min(a, (int) Math.Round(n * (double) a / (a + b)));
            int fromB = Math.Min(b, n - fromA);
            fromA = Math.Min(a, n - fromB);
            return (fromA, fromB);
        }

        /// <summary>
        /// For a few months after an EP or album, fans who heard it take its songs live a little warmer: album.recentLiveBonus,
        /// fading to nothing over album.recentLiveMonths, times the share of the scene's fans who heard it. Never a cost.
        /// </summary>
        internal static double RecentLive(World world, CareerState s, string songKey, string sceneId)
        {
            var t = world.Tuning.Album;
            if (t.RecentLiveBonus <= 0 || t.RecentLiveMonths <= 0 || sceneId == null) return 0;
            if (!s.Fans.TryGetValue(sceneId, out var f) || f.Everywhere <= 0) return 0;
            double days = t.RecentLiveMonths * 30.44;
            double best = 0;
            foreach (var rel in s.Releases)
            {
                if (rel.Kind == ReleaseKind.Single || rel.Album == null || rel.Date > s.Today) continue;
                double age = s.Today.DaysSince(rel.Date);
                if (age >= days) continue;
                if (!rel.Tracks.Any(id => s.Recordings.Any(r => r.Id == id && r.SongKey == songKey))) continue;
                double heard = rel.Album.Scenes.TryGetValue(sceneId, out var a) ? Math.Min(1, a.FansHeard / f.Everywhere) : 0;
                best = Math.Max(best, t.RecentLiveBonus * (1 - age / days) * heard);
            }

            return best;
        }

        /// <summary>The EP or album out before this one (the record its followers judge it against), or null.</summary>
        internal static Release Previous(CareerState s, Release rel) =>
            Listening.OutAlbums(s).Where(r => r.Id != rel.Id && (r.Date < rel.Date || (r.Date == rel.Date && r.Id < rel.Id))).LastOrDefault();

        /// <summary>How loved a record was by the people who tried it: the share who committed to it, 0..1.</summary>
        internal static double Loved(Release rel)
        {
            if (rel?.Album == null) return 0;
            double tried = rel.Album.Scenes.Values.Sum(a => a.FansHeard + a.PublicHeard);
            return tried > 0 ? Math.Min(1, rel.Album.Scenes.Values.Sum(a => a.CommittedEver) / tried) : 0;
        }
    }
}
