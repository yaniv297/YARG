using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>A review's verdict in words. Indexes AlbumWordTemplates.ReviewPlain / ReviewFan / ReviewCritic.</summary>
    public enum VerdictBand
    {
        Rave,
        Warm,
        Mixed,
        Cool,
        Pan,
    }

    /// <summary>One review, for the album page and the inbox.</summary>
    public sealed class ReviewView
    {
        public string PublicationId;
        public string Name;
        public string Kind;
        public GameDate Date;
        /// <summary>0..1, hidden: tests and the designer breakdown only.</summary>
        public double Verdict;
        public VerdictBand Band;
        public string Line;
        public bool Late;
    }

    /// <summary>
    /// What the press made of one record. Critical attention (how many covered it) and acclaim (what they thought) are kept
    /// apart: a record can be widely reviewed and liked by few, or loved by the two zines that noticed it.
    /// </summary>
    public sealed class PressSummary
    {
        public List<ReviewView> Reviews = new List<ReviewView>();
        /// <summary>How many publications reviewed it.</summary>
        public int Attention;
        /// <summary>Their readers, summed over the scenes they reach (people, hidden).</summary>
        public double Readers;
        /// <summary>Reach-weighted mean verdict, 0..1; null with no reviews (no acclaim either way).</summary>
        public double? Acclaim;
    }

    /// <summary>One publication's chance of reviewing a record, with its parts (the designer breakdown reads these).</summary>
    public sealed class ReviewChance
    {
        public double Chance;
        /// <summary>The band's relevance to it, 0..1: fans in its scenes, buzz and the record's advance singles.</summary>
        public double Relevance;
        /// <summary>Its memory of the band: a champion notices more; a past review helps a little.</summary>
        public double Memory;
        /// <summary>How interesting the record is to its taste (negative when it's far from it).</summary>
        public double Interest;
        public double Threshold;
        /// <summary>Its taste applied to the record, in appeal points, before temperament and noise.</summary>
        public double Taste;
    }

    /// <summary>
    /// Publications and reviews (specs/S3-albums.md "Publications and reviews"), the Monday after the album model. On an EP's
    /// or album's first week each publication decides whether to review it; for a few weeks after, one that passed may still
    /// review a record that keeps growing. A review's verdict is the publication's taste applied to the record the way the
    /// scenes apply theirs, plus album resonance, its temperament, its history with the band and noise. Reviews are exposure
    /// in its scenes, never liking. Singles aren't reviewed. Its random draws are its own streams ("review-...").
    /// </summary>
    public static class PressWeek
    {
        public static List<ListeningEvent> Run(World world, CareerState s)
        {
            var events = new List<ListeningEvent>();
            if (world.Publications == null || world.Publications.Count == 0) return events;
            var t = world.Tuning.Album.Press;
            foreach (var rel in Listening.OutAlbums(s))
            {
                int week = rel.Album.WeeklyListens.Count;
                bool release = week == 1;
                bool growing = !release && week <= t.LateWeeks + 1 && week >= 2
                               && rel.Album.WeeklyListens[week - 1] > rel.Album.WeeklyListens[week - 2] * t.LateGrowth;
                if (!release && !growing) continue;

                var profile = AlbumTracks.ProfileOf(world, s, rel.Tracks);
                var appeal = world.Scenes.ToDictionary(x => x.Id, x => AlbumAppealModel.Of(world, s, rel, x.Id, profile));
                foreach (var pub in world.Publications)
                {
                    s.Press.TryGetValue(pub.Id, out var mem);
                    if (release)
                    {
                        if (mem != null && (mem.Passed.Contains(rel.Id) || mem.Reviews.Any(r => r.ReleaseId == rel.Id))) continue;
                    }
                    else if (mem == null || !mem.Passed.Contains(rel.Id)) continue;

                    var chance = Chance(world, s, rel, pub, appeal, profile);
                    double p = release ? chance.Chance : Math.Min(1, chance.Chance * t.LateFactor);
                    var rng = Rng.For(s.Seed, release ? "review-attention" : "review-late", pub.Id, rel.Id, s.Today.Day);
                    if (mem == null)
                    {
                        mem = new PublicationMemory();
                        s.Press[pub.Id] = mem;
                    }

                    if (!rng.Chance(p))
                    {
                        if (release) mem.Passed.Add(rel.Id);
                        continue;
                    }

                    mem.Passed.Remove(rel.Id);
                    Review(world, s, rel, pub, mem, chance, appeal, !release, events);
                }

                UpdateReception(world, s, rel);
            }

            return events;
        }

        /// <summary>A publication's chance of reviewing a record now, and its parts.</summary>
        internal static ReviewChance Chance(World world, CareerState s, Release rel, PublicationDef pub, Dictionary<string, AlbumAppealParts> appeal = null,
            AlbumProfile profile = null)
        {
            var t = world.Tuning.Album.Press;
            profile ??= AlbumTracks.ProfileOf(world, s, rel.Tracks);
            appeal ??= world.Scenes.ToDictionary(x => x.Id, x => AlbumAppealModel.Of(world, s, rel, x.Id, profile));
            s.Press.TryGetValue(pub.Id, out var mem);
            var c = new ReviewChance
            {
                Relevance = Relevance(world, s, rel, pub),
                Threshold = pub.AttentionThreshold,
                Taste = Taste(world, s, rel, pub, appeal, profile),
            };
            c.Memory = mem == null ? 0 : mem.Champion ? t.ChampionAttention : mem.Reviews.Count > 0 ? t.MemoryAttention : 0;
            c.Interest = t.InterestWeight * (c.Taste - t.VerdictMid);
            double x = (c.Relevance + c.Memory + c.Interest - c.Threshold) / Math.Max(1e-6, t.AttentionWidth);
            c.Chance = t.MaxChance / (1 + Math.Exp(-x));
            return c;
        }

        /// <summary>
        /// How much the band matters to a publication, 0..1: fans in the scenes it reaches (weighted by its reach), recent
        /// buzz, how far the record's advance singles caught on and the band's artistic reputation (from its other records:
        /// a record's own reviews never count toward its own attention). Never sales or listens as such.
        /// </summary>
        internal static double Relevance(World world, CareerState s, Release rel, PublicationDef pub)
        {
            var t = world.Tuning.Album.Press;
            double reachSum = pub.Reach.Values.Where(v => v > 0).Sum();
            double fans = 0;
            if (reachSum > 0)
                foreach (var kv in pub.Reach.Where(kv => kv.Value > 0))
                    fans += kv.Value / reachSum * (s.Fans.TryGetValue(kv.Key, out var f) ? f.Everywhere : 0);
            double singles = 0;
            foreach (var id in rel.Tracks)
            {
                var rec = s.Recordings.FirstOrDefault(r => r.Id == id);
                if (rec == null) continue;
                bool single = rec.AppearsOn.Any(x => s.Releases.Any(r => r.Id == x && r.Kind == ReleaseKind.Single && r.Date <= rel.Date));
                if (single) singles = Math.Max(singles, rec.PeakPopularity / 100.0);
            }

            double reputation = t.RelevanceReputation > 0 ? ArtisticReputationModel.Of(world, s, rel.Id).Value : 0;
            double x = fans / Math.Max(1, t.RelevanceFans) + s.Buzz * t.RelevanceBuzz + singles * t.RelevanceSingles + reputation * t.RelevanceReputation;
            return 1 - Math.Exp(-Math.Max(0, x));
        }

        /// <summary>
        /// Its taste applied to the record, in appeal points: the scenes it listens with, as they hear the tracks, the shape,
        /// the closer and the order, plus its own shape and attribute leanings and the record's hidden resonance.
        /// </summary>
        internal static double Taste(World world, CareerState s, Release rel, PublicationDef pub, Dictionary<string, AlbumAppealParts> appeal, AlbumProfile profile)
        {
            var at = world.Tuning.Album;
            double score = 0;
            foreach (var kv in pub.TasteScenes())
            {
                if (!appeal.TryGetValue(kv.Key, out var p)) continue;
                score += kv.Value * (p.Tracks + p.Shape + p.Closer + p.Order);
            }

            score += AlbumAppealModel.ShapeTaste(pub.Taste?.Shape, profile, at);
            score += Leanings(pub, profile, at.Press);
            score += Resonance.Album(s.Seed, rel, at.Resonance);
            return score;
        }

        private static double Leanings(PublicationDef pub, AlbumProfile profile, PressTuning t)
        {
            var lean = pub.Taste?.Leanings;
            if (lean == null || lean.Count == 0) return 0;
            double sum = 0, weights = 0;
            foreach (var kv in lean)
            {
                if (!profile.Has(kv.Key)) continue;
                sum += kv.Value * (profile[kv.Key].Average - SongCatalog.Neutral) / SongCatalog.Neutral;
                weights += Math.Abs(kv.Value);
            }

            return weights <= 0 ? 0 : t.LeaningWeight * sum / weights;
        }

        private static void Review(World world, CareerState s, Release rel, PublicationDef pub, PublicationMemory mem, ReviewChance chance,
            Dictionary<string, AlbumAppealParts> appeal, bool late, List<ListeningEvent> events)
        {
            var t = world.Tuning.Album.Press;
            var temp = pub.Temperament ?? new PublicationTemperament();
            double hype = Math.Min(1, s.Buzz + SinglesPopularity(s, rel));
            double loyalty = mem.Champion ? temp.Loyalty * t.LoyaltyWeight : 0;
            double score = chance.Taste
                           + temp.Generosity * t.GenerosityWeight
                           + temp.Contrarianism * t.ContrarianWeight * (1 - 2 * chance.Relevance)
                           + temp.Fashion * t.FashionWeight * (2 * hype - 1)
                           + (mem.LastImpression.HasValue ? t.HistoryWeight * 2 * (mem.LastImpression.Value - 0.5) : 0)
                           + Rng.For(s.Seed, "review-verdict", pub.Id, rel.Id).Signed(t.Noise);
            // A publication that liked the band's last record gives a respected band a little patience (T44). One that loved
            // it judges this one partly against it: the difficult follow-up (T46).
            if (mem.LastImpression.HasValue && t.Bands != null && t.Bands.Length > 1 && mem.LastImpression.Value >= t.Bands[1])
                score += t.RespectPatience * ArtisticReputationModel.Of(world, s, rel.Id).Value;
            if (mem.LastImpression.HasValue) score -= t.StakesWeight * Math.Max(0, mem.LastImpression.Value - Verdict(t, score));
            double verdict = Verdict(t, score + loyalty);
            bool first = mem.Reviews.Count == 0;
            var review = new PressReview
            {
                ReleaseId = rel.Id, Date = s.Today, Verdict = verdict, Late = late,
                Line = Line(world, s, rel, pub, Band(t, verdict), appeal),
            };
            mem.Reviews.Add(review);
            mem.LastImpression = verdict;
            events.Add(new ListeningEvent { Kind = ListeningEventKind.Reviewed, ReleaseId = rel.Id, PublicationId = pub.Id });

            // Each review is exposure in its scenes, more for a warm one. Liking still depends on the record.
            foreach (var kv in pub.Reach.Where(kv => kv.Value > 0))
            {
                double readers = kv.Value * Listening.WorldSize(world.Tuning.Release, kv.Key);
                double contacts = readers * t.ReadShare * (t.WarmthMin + (1 - t.WarmthMin) * verdict);
                if (contacts > 0) rel.Album.In(kv.Key).Pending += contacts;
            }

            if (mem.Champion)
            {
                // A champion goes off the band when a record moves away from what it loved (its verdict before loyalty).
                if (Verdict(t, score) < t.SourBelow)
                {
                    mem.Champion = false;
                    mem.SouredOn = s.Today;
                    events.Add(new ListeningEvent { Kind = ListeningEventKind.Soured, ReleaseId = rel.Id, PublicationId = pub.Id });
                }
            }
            else if (!mem.SouredOn.HasValue && verdict >= t.ChampionVerdict && (chance.Relevance <= t.ChampionRelevance || first))
            {
                // Loved it while the band was still small to it, or found the band late and loved it.
                mem.Champion = true;
                mem.ChampionSince = s.Today;
                events.Add(new ListeningEvent { Kind = ListeningEventKind.Championed, ReleaseId = rel.Id, PublicationId = pub.Id });
            }
        }

        internal static double Verdict(PressTuning t, double score) => 1 / (1 + Math.Exp(-(score - t.VerdictMid) / Math.Max(1e-6, t.VerdictWidth)));

        public static VerdictBand Band(PressTuning t, double verdict)
        {
            var b = t.Bands ?? new double[0];
            for (int i = 0; i < b.Length && i < 4; i++)
                if (verdict >= b[i]) return (VerdictBand) i;
            return VerdictBand.Pan;
        }

        private static double SinglesPopularity(CareerState s, Release rel)
        {
            double best = 0;
            foreach (var id in rel.Tracks)
            {
                var rec = s.Recordings.FirstOrDefault(r => r.Id == id);
                if (rec != null && rec.AppearsOn.Any(x => s.Releases.Any(r => r.Id == x && r.Kind == ReleaseKind.Single && r.Date <= rel.Date)))
                    best = Math.Max(best, rec.PeakPopularity / 100.0);
            }

            return best;
        }

        /// <summary>A quote-style line in its style and verdict band, steering away from lines the band's reviews have used.</summary>
        private static string Line(World world, CareerState s, Release rel, PublicationDef pub, VerdictBand band, Dictionary<string, AlbumAppealParts> appeal)
        {
            var pool = AlbumWordTemplates.ReviewLines(pub.Style)[(int) band];
            var used = s.Press.Values.SelectMany(m => m.Reviews).OrderByDescending(r => r.Date.Day).Select(r => r.Line).Where(x => x != null).Take(40).ToList();
            var rng = Rng.For(s.Seed, "review-line", pub.Id, rel.Id);

            // The standout: the track its scenes like best.
            var weights = pub.TasteScenes();
            int best = 0;
            double bestScore = double.NegativeInfinity;
            for (int i = 0; i < rel.Tracks.Count; i++)
            {
                double v = weights.Sum(kv => appeal.TryGetValue(kv.Key, out var p) && i < p.TrackAppeal.Count ? kv.Value * p.TrackAppeal[i] : 0);
                if (v > bestScore)
                {
                    bestScore = v;
                    best = i;
                }
            }

            var rec = s.Recordings.FirstOrDefault(r => r.Id == rel.Tracks[best]);
            string song = rec == null ? "" : s.Repertoire.TryGetValue(rec.SongKey, out var e) ? e.Song.Title : world.Songs.Song(rec.SongKey)?.Title ?? rec.SongKey;
            string text = WordVariety.Pick(pool, ref rng, used).Replace("{record}", rel.Title ?? "").Replace("{song}", song).Replace("{band}", s.BandName ?? "");
            return AlbumWords.Capitalise(text);
        }

        /// <summary>The record's original reception: the reach-weighted mean of its verdicts (its standing starts here).</summary>
        private static void UpdateReception(World world, CareerState s, Release rel)
        {
            var summary = Summary(world, s, rel);
            if (summary.Acclaim == null) return;
            rel.Standing ??= new AlbumStanding();
            rel.Standing.Reception = summary.Acclaim;
        }

        internal static PressSummary Summary(World world, CareerState s, Release rel)
        {
            var res = new PressSummary();
            double num = 0, den = 0;
            foreach (var kv in s.Press)
            {
                var pub = world.Publications.FirstOrDefault(p => p.Id == kv.Key);
                foreach (var r in kv.Value.Reviews.Where(r => r.ReleaseId == rel.Id))
                {
                    double readers = pub == null ? 0 : pub.Reach.Where(x => x.Value > 0).Sum(x => x.Value * Listening.WorldSize(world.Tuning.Release, x.Key));
                    res.Reviews.Add(new ReviewView
                    {
                        PublicationId = kv.Key, Name = pub?.Name ?? kv.Key, Kind = pub?.Kind ?? "", Date = r.Date, Verdict = r.Verdict,
                        Band = Band(world.Tuning.Album.Press, r.Verdict), Line = r.Line, Late = r.Late,
                    });
                    res.Readers += readers;
                    double w = Math.Max(1, readers);
                    num += w * r.Verdict;
                    den += w;
                }
            }

            res.Reviews = res.Reviews.OrderBy(r => r.Date.Day).ThenBy(r => r.PublicationId, StringComparer.Ordinal).ToList();
            res.Attention = res.Reviews.Count;
            res.Acclaim = den > 0 ? num / den : (double?) null;
            return res;
        }
    }

    public sealed partial class Career
    {
        /// <summary>What the press made of an EP or album: its reviews, critical attention and acclaim, kept apart.</summary>
        public PressSummary Reviews(CareerState state, int releaseId) => PressWeek.Summary(World, state, AlbumRelease(state, releaseId));

        /// <summary>A publication's chance of reviewing a record now, with its parts (for the designer breakdown and tests).</summary>
        public ReviewChance ReviewChance(CareerState state, int releaseId, string publicationId) =>
            PressWeek.Chance(World, state, AlbumRelease(state, releaseId), World.Publication(publicationId));
    }
}
