using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Whole-album appeal in one scene, in appeal points, split into its parts (specs/S3-albums.md "Whole-album appeal"):
    /// <c>tracks + shape + closer + order + resonance + noise</c>. Taste, not quality. The opener's effect is on samplers
    /// (AlbumWeek), not here.
    /// </summary>
    public sealed class AlbumAppealParts
    {
        public string SceneId;
        /// <summary>A soft mix of the record's best tracks as this scene hears them. A weaker track outside them changes nothing.</summary>
        public double Tracks;
        /// <summary>The scene's taste for the record's shape (variation, development, length); 0 without a leaning.</summary>
        public double Shape;
        public double Closer;
        /// <summary>Zero or a small cost for a long run of near-identical tracks this scene doesn't take to.</summary>
        public double Order;
        public double Resonance;
        public double Noise;
        /// <summary>Each track's own appeal in this scene (its recording's S2 appeal), in running order.</summary>
        public List<double> TrackAppeal = new List<double>();

        public double Total => Tracks + Shape + Closer + Order + Resonance + Noise;
    }

    internal static class AlbumAppealModel
    {
        internal static AlbumAppealParts Of(World world, CareerState s, Release rel, string sceneId, AlbumProfile profile = null)
        {
            var t = world.Tuning.Album;
            var scene = world.Scene(sceneId);
            var recs = rel.Tracks.Select(id => s.Recordings.First(r => r.Id == id)).ToList();
            var parts = new AlbumAppealParts { SceneId = sceneId };
            if (recs.Count == 0) return parts;
            profile ??= AlbumTracks.ProfileOf(world, s, rel.Tracks);
            var minutes = recs.Select(r => AlbumTracks.Minutes(world, s, r.SongKey)).ToList();
            parts.TrackAppeal = recs.Select(r => Listening.Appeal(world, s, r, sceneId)).ToList();
            var a = parts.TrackAppeal;

            parts.Tracks = Peak(t, a, minutes);
            parts.Shape = ShapeTaste(Leaning(world, s, scene, recs, minutes), profile, t);
            parts.Closer = a.Count >= 2 ? Clamp(t.CloserWeight * (a[a.Count - 1] - parts.Tracks), t.CloserMax) : 0;
            parts.Order = OrderCost(world, s, recs, a, profile);
            parts.Resonance = Resonance.Album(s.Seed, rel, t.Resonance);
            parts.Noise = Rng.For(s.Seed, "album-appeal", rel.Id, sceneId).Signed(t.AppealNoise);
            return parts;
        }

        /// <summary>The tracks term: the best few track appeals, length-weighted, each rank weighing album.peakWeight times the one above.</summary>
        internal static double Peak(AlbumTuning t, IReadOnlyList<double> a, IReadOnlyList<double> minutes)
        {
            var ranked = Enumerable.Range(0, a.Count).OrderByDescending(i => a[i]).ThenBy(i => i).Take(Math.Max(1, t.PeakTracks)).ToList();
            double num = 0, den = 0;
            for (int k = 0; k < ranked.Count; k++)
            {
                double w = Math.Pow(t.PeakWeight, k) * Math.Max(0.1, minutes[ranked[k]]);
                num += w * a[ranked[k]];
                den += w;
            }

            return den > 0 ? num / den : 0;
        }

        /// <summary>
        /// A leaning times the record's shape: variation (+1 eclectic, +0.5 restless, -1 holding one mood), development (+1 a
        /// build, an arc or a wind-down) and length (+1 long pieces or a double, -1 short songs), as the album profile
        /// describes them. At most +-album.shapeTaste.max. Neither variety nor uniformity counts without a leaning.
        /// </summary>
        internal static double ShapeTaste(AlbumShapeTaste lean, AlbumProfile profile, AlbumTuning t)
        {
            if (lean == null || profile == null || profile.Tracks == 0) return 0;
            var shape = AlbumWords.Shape(profile, t.Profile);
            var length = AlbumWords.Length(profile, t);
            double variation = shape == AlbumShape.Eclectic ? 1 : shape == AlbumShape.Restless ? 0.5 : shape == AlbumShape.Steady ? -1 : 0;
            double development = shape == AlbumShape.Build || shape == AlbumShape.Arc || shape == AlbumShape.WindDown ? 1 : 0;
            double len = length == AlbumLength.ShortSongs ? -1 : length == AlbumLength.LongPieces || length == AlbumLength.Double ? 1 : 0;
            double sum = lean.Variation * variation + lean.Development * development + lean.Length * len;
            return t.ShapeTaste.Max * Math.Max(-1, Math.Min(1, sum));
        }

        /// <summary>The scene's leaning, or its branch's when the record mostly sits in a branch that has one.</summary>
        private static AlbumShapeTaste Leaning(World world, CareerState s, SceneDef scene, List<Recording> recs, List<double> minutes)
        {
            if (scene.Taste == null || scene.Branches == null || scene.Branches.All(b => b.AlbumShape == null)) return scene.AlbumShape;
            var byBranch = new Dictionary<string, double>();
            for (int i = 0; i < recs.Count; i++)
            {
                string b = scene.Taste.NearestBranch(AlbumTracks.Profile(world, s, recs[i].SongKey));
                if (b != null) byBranch[b] = (byBranch.TryGetValue(b, out var m) ? m : 0) + minutes[i];
            }

            if (byBranch.Count == 0) return scene.AlbumShape;
            string main = byBranch.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).First().Key;
            return scene.Branches.FirstOrDefault(b => b.Name == main)?.AlbumShape ?? scene.AlbumShape;
        }

        /// <summary>A long run of near-identical tracks that this scene doesn't take to costs a little. Contrast never does.</summary>
        private static double OrderCost(World world, CareerState s, List<Recording> recs, List<double> appeal, AlbumProfile profile)
        {
            var t = world.Tuning.Album.Order;
            if (recs.Count < t.Run || t.Run < 2) return 0;
            var ids = world.Songs.AttributeIds;
            var songs = recs.Select(r => AlbumTracks.Profile(world, s, r.SongKey)).ToList();
            double likeMid = world.Tuning.Release.LikeMid;
            double cost = 0;
            int run = appeal[0] < likeMid ? 1 : 0;
            for (int i = 1; i <= recs.Count; i++)
            {
                bool continues = i < recs.Count && appeal[i] < likeMid && run > 0 && Distance(ids, songs[i - 1], songs[i]) < t.Similar;
                if (continues)
                {
                    run++;
                    continue;
                }

                if (run >= t.Run) cost += t.Cost * (run - t.Run + 1);
                run = i < recs.Count && appeal[i] < likeMid ? 1 : 0;
            }

            return -Math.Min(t.Max, cost);
        }

        private static double Distance(IReadOnlyList<string> ids, SongProfile a, SongProfile b)
        {
            if (ids.Count == 0) return 0;
            double sum = 0;
            foreach (var id in ids) sum += (a[id] - b[id]) * (a[id] - b[id]);
            return Math.Sqrt(sum / ids.Count);
        }

        private static double Clamp(double v, double max) => Math.Max(-max, Math.Min(max, v));

        /// <summary>Share of new listeners who commit to the whole record (the album liking curve).</summary>
        internal static double Like(AlbumTuning t, double appeal) => 1 / (1 + Math.Exp(-(appeal - t.LikeMid) / t.LikeWidth));

        /// <summary>How much the committed care, 0..1 (release attachment, centred on the album liking curve).</summary>
        internal static double Attach(Tuning t, double appeal) =>
            Math.Max(0, Math.Min(1, t.Release.AttachBase + t.Release.AttachSlope * (appeal - t.Album.LikeMid)));
    }

    public sealed partial class Career
    {
        /// <summary>An EP's or album's whole-record appeal in a scene, split into its parts (hidden; the breakdown and tests read it).</summary>
        public AlbumAppealParts AlbumAppeal(CareerState state, int releaseId, string sceneId)
        {
            var rel = AlbumRelease(state, releaseId);
            return AlbumAppealModel.Of(World, state, rel, sceneId);
        }

        internal static Release AlbumRelease(CareerState s, int releaseId)
        {
            var rel = s.Releases.FirstOrDefault(r => r.Id == releaseId) ?? throw new ArgumentException("no such release", nameof(releaseId));
            if (rel.Kind == ReleaseKind.Single || rel.Album == null) throw new ArgumentException("that's a single, not an EP or album", nameof(releaseId));
            return rel;
        }

        /// <summary>
        /// An album campaign (S3): a small or a big one for an EP or album as a whole. It starts today, or on the release day
        /// if that is later. Reach, never liking.
        /// </summary>
        public Outcome<Promotion> PromoteAlbum(CareerState state, int releaseId, PromotionKind kind)
        {
            var t = Tuning.Album;
            if (kind != PromotionKind.CampaignSmall && kind != PromotionKind.CampaignBig)
                throw new ArgumentException("an album campaign is small or big", nameof(kind));
            return PushAlbum(state, releaseId, kind, kind == PromotionKind.CampaignBig ? t.CampaignBigCost : t.CampaignSmallCost);
        }

        private Outcome<Promotion> PushAlbum(CareerState state, int releaseId, PromotionKind kind, int cost)
        {
            var next = state.Clone();
            var rel = AlbumRelease(next, releaseId);
            Money.Spend(next, LedgerKinds.Promotion, cost, "that", release: releaseId); // MONEY T127
            var start = rel.Date > next.Today ? rel.Date : next.Today;
            var p = new Promotion { Id = next.TakeId(), RecordingId = 0, ReleaseId = rel.Id, Kind = kind, Start = start, Cost = cost };
            next.Promotions.Add(p);
            return new Outcome<Promotion>(next, p);
        }
    }
}
