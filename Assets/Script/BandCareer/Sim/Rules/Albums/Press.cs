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
        /// <param name="bd">The designer breakdown, filled when given: each publication's decision and each verdict with its parts.</param>
        public static List<ListeningEvent> Run(World world, CareerState s, Breakdown bd = null)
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
                // S4 delayReview: a publication an event held back decides on its date instead (none with events off).
                bool delayDue = s.Press.Values.Any(m => m?.Delayed != null && m.Delayed.Any(d => d.ReleaseId == rel.Id && d.Until <= s.Today));
                if (!release && !growing && !delayDue) continue;

                var profile = AlbumTracks.ProfileOf(world, s, rel.Tracks);
                var appeal = world.Scenes.ToDictionary(x => x.Id, x => AlbumAppealModel.Of(world, s, rel, x.Id, profile));
                var rb = bd?.Add("release " + rel.Id, 0, (rel.Title ?? "") + (release ? ", release week" : ", growing: late reviews"));
                foreach (var pub in world.Publications)
                {
                    s.Press.TryGetValue(pub.Id, out var mem);
                    var delay = mem?.Delayed?.FirstOrDefault(d => d.ReleaseId == rel.Id);
                    bool decide = release;
                    if (delay != null)
                    {
                        if (delay.Until > s.Today) continue;
                        decide = true;
                        mem.Delayed.Remove(delay);
                    }
                    else if (!release && !growing) continue;

                    if (decide)
                    {
                        if (mem != null && (mem.Passed.Contains(rel.Id) || mem.Reviews.Any(r => r.ReleaseId == rel.Id))) continue;
                    }
                    else if (mem == null || !mem.Passed.Contains(rel.Id)) continue;

                    var chance = Chance(world, s, rel, pub, appeal, profile);
                    double p = decide ? chance.Chance : Math.Min(1, chance.Chance * t.LateFactor);
                    var rng = Rng.For(s.Seed, decide ? "review-attention" : "review-late", pub.Id, rel.Id, s.Today.Day);
                    var pb = rb?.Add("pub " + pub.Id, 0, pub.Name);
                    if (pb != null)
                    {
                        var cb = pb.Add("chance", p, release ? "logistic(relevance + memory + interest - threshold)" : "x press.lateFactor");
                        cb.Add("relevance", chance.Relevance, "fans where it reaches, buzz, advance singles, reputation");
                        cb.Add("memory", chance.Memory);
                        cb.Add("interest", chance.Interest, "press.interestWeight x (taste - verdictMid)");
                        cb.Add("threshold", chance.Threshold);
                        cb.Add("taste", chance.Taste, "its scenes' album appeal + shape and attribute leanings + album resonance");
                    }
                    if (mem == null)
                    {
                        mem = new PublicationMemory();
                        s.Press[pub.Id] = mem;
                    }

                    var roll = rng;
                    double drawn = roll.NextDouble();
                    pb?.Find("chance")?.Add("roll", drawn, "reviewed when under the chance");
                    if (!rng.Chance(p))
                    {
                        if (decide) mem.Passed.Add(rel.Id);
                        continue;
                    }

                    mem.Passed.Remove(rel.Id);
                    Review(world, s, rel, pub, mem, chance, appeal, !decide, events, pb);
                    if (pb != null)
                    {
                        pb.Value = 1;
                        rb.Value += 1;
                    }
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
            // It can only review what has reached it: below press.heardOf (relevance and memory) the chance shrinks toward
            // nothing, so a metal magazine with a low bar doesn't review an indie record nobody it reads has heard (12-21).
            if (t.HeardOf > 0) c.Chance *= Math.Min(1, (c.Relevance + c.Memory) / t.HeardOf);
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
            // Buzz, singles and reputation reach a publication through its own scenes: a metal magazine hears little of an
            // indie band's buzz. The share is how much of the band's following sits where it reads (1 with no fans yet).
            double share = SceneShare(s, pub);
            double x = fans / Math.Max(1, t.RelevanceFans)
                       + share * (s.Buzz * t.RelevanceBuzz + singles * t.RelevanceSingles + reputation * t.RelevanceReputation);
            return 1 - Math.Exp(-Math.Max(0, x));
        }

        /// <summary>How much of the band's following is in the scenes a publication reaches, 0..1, weighted by its reach there.</summary>
        internal static double SceneShare(CareerState s, PublicationDef pub)
        {
            double top = pub.Reach.Values.DefaultIfEmpty(0).Max();
            double total = s.Fans.Values.Sum(f => f.Everywhere);
            if (top <= 0) return 0;
            if (total <= 0) return 1;
            double inReach = 0;
            foreach (var kv in s.Fans)
                if (pub.Reach.TryGetValue(kv.Key, out var r) && r > 0) inReach += r / top * kv.Value.Everywhere;
            return Math.Min(1, inReach / total);
        }

        /// <summary>
        /// Its taste applied to the record, in appeal points: the scenes it listens with, as they hear the tracks, the shape,
        /// the closer and the order, plus its own shape and attribute leanings and the record's hidden resonance.
        /// </summary>
        internal static double Taste(World world, CareerState s, Release rel, PublicationDef pub, Dictionary<string, AlbumAppealParts> appeal, AlbumProfile profile)
        {
            var at = world.Tuning.Album;
            double score = 0;
            // T49: a publication is one listener with blended ears. Each track is heard with all its scenes at once (a sad
            // ballad on a record is weighed by the folk and the pop ears together), then the best few count, less the filler.
            var taste = pub.TasteScenes().Where(kv => appeal.ContainsKey(kv.Key)).ToList();
            int n = rel.Tracks.Count;
            var blended = new double[n];
            foreach (var kv in taste)
            {
                var p = appeal[kv.Key];
                for (int i = 0; i < n && i < p.TrackAppeal.Count; i++) blended[i] += kv.Value * p.TrackAppeal[i];
                score += kv.Value * (p.Shape + p.Closer + p.Order);
            }

            if (taste.Count > 0 && n > 0)
            {
                var minutes = rel.Tracks.Select(id => s.Recordings.FirstOrDefault(r => r.Id == id)).Select(r => r == null ? 1 : AlbumTracks.Minutes(world, s, r.SongKey)).ToList();
                double weight = taste.Sum(kv => kv.Value);
                for (int i = 0; i < n; i++) blended[i] /= weight;
                double peak = AlbumAppealModel.Peak(at, blended, minutes);
                double mean = Enumerable.Range(0, n).Sum(i => Math.Max(0.1, minutes[i]) * blended[i]) / minutes.Sum(m => Math.Max(0.1, m));
                score += weight * (peak - at.Press.FillerWeight * Math.Max(0, peak - mean - at.Press.FillerFree));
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
            Dictionary<string, AlbumAppealParts> appeal, bool late, List<ListeningEvent> events, Breakdown pb = null)
        {
            var t = world.Tuning.Album.Press;
            var temp = pub.Temperament ?? new PublicationTemperament();
            double hype = Math.Min(1, s.Buzz + SinglesPopularity(s, rel));
            double loyalty = mem.Champion ? temp.Loyalty * t.LoyaltyWeight : 0;
            double generosity = temp.Generosity * t.GenerosityWeight;
            double contrarian = temp.Contrarianism * t.ContrarianWeight * (1 - 2 * chance.Relevance);
            double fashion = temp.Fashion * t.FashionWeight * (2 * hype - 1);
            double history = mem.LastImpression.HasValue ? t.HistoryWeight * 2 * (mem.LastImpression.Value - 0.5) : 0;
            double noise = Rng.For(s.Seed, "review-verdict", pub.Id, rel.Id).Signed(t.Noise);
            double score = chance.Taste + generosity + contrarian + fashion + history + noise;
            // A publication that liked the band's last record gives a respected band a little patience (T44). One that loved
            // it judges this one partly against it: the difficult follow-up (T46).
            double patience = 0, stakes = 0;
            if (mem.LastImpression.HasValue && t.Bands != null && t.Bands.Length > 1 && mem.LastImpression.Value >= t.Bands[1])
                patience = t.RespectPatience * ArtisticReputationModel.Of(world, s, rel.Id).Value;
            score += patience;
            if (mem.LastImpression.HasValue) stakes = t.StakesWeight * Math.Max(0, mem.LastImpression.Value - Verdict(t, score));
            score -= stakes;
            double verdict = Verdict(t, score + loyalty);
            if (pb != null)
            {
                var vb = pb.Add("verdict", verdict, Band(t, verdict) + (late ? ", late" : ""));
                vb.Add("taste", chance.Taste);
                vb.Add("generosity", generosity);
                vb.Add("contrarianism", contrarian, "harsher on bands that matter to it already");
                vb.Add("fashion", fashion, "hype " + hype.ToString("0.00"));
                vb.Add("history", history, "its last impression of the band");
                vb.Add("noise", noise);
                vb.Add("patience", patience, "liked the last record: artistic reputation");
                vb.Add("stakes", -stakes, "loved the last record: judged against it");
                vb.Add("loyalty", loyalty, "a champion");
            }
            bool first = mem.Reviews.Count == 0;
            var review = new PressReview
            {
                ReleaseId = rel.Id, Date = s.Today, Verdict = verdict, Late = late,
                Line = Line(world, s, rel, pub, Band(t, verdict), appeal),
            };
            mem.Reviews.Add(review);
            mem.LastImpression = verdict;
            // T176: a warm or better review warms the record's tracks in the press channel.
            if (verdict >= t.Bands[1])
                foreach (var tr in rel.Tracks.Select(id => s.Recordings.FirstOrDefault(r => r.Id == id)).Where(r => r != null))
                    Heat.Add(tr, Heat.Press, world.Tuning.Release.HeatReview * Heat.Affinity(world, s, tr, Heat.Press)); // critics' favourites warm most
            events.Add(new ListeningEvent { Kind = ListeningEventKind.Reviewed, ReleaseId = rel.Id, PublicationId = pub.Id });

            // Each review is exposure in its scenes, more for a warm one. Liking still depends on the record.
            var readersB = pb?.Add("readers reached", 0, "contacts for the record next Monday, by scene");
            foreach (var kv in pub.Reach.Where(kv => kv.Value > 0))
            {
                double readers = kv.Value * Listening.WorldSize(world.Tuning.Release, kv.Key);
                double contacts = readers * t.ReadShare * (t.WarmthMin + (1 - t.WarmthMin) * verdict);
                if (contacts > 0) rel.Album.In(kv.Key).Pending += contacts;
                if (readersB != null)
                {
                    readersB.Add(kv.Key, contacts);
                    readersB.Value += contacts;
                }
            }

            if (mem.Champion)
            {
                // A champion goes off the band when a record moves away from what it loved (its verdict before loyalty).
                if (Verdict(t, score) < t.SourBelow)
                {
                    mem.Champion = false;
                    mem.SouredOn = s.Today;
                    pb?.Add("soured", 1, "a champion went off the band");
                    events.Add(new ListeningEvent { Kind = ListeningEventKind.Soured, ReleaseId = rel.Id, PublicationId = pub.Id });
                }
            }
            else if (!mem.SouredOn.HasValue && verdict >= t.ChampionVerdict && (chance.Relevance <= t.ChampionRelevance || first))
            {
                // Loved it while the band was still small to it, or found the band late and loved it.
                mem.Champion = true;
                mem.ChampionSince = s.Today;
                pb?.Add("championed", 1);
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
            var used = s.Press.Values.SelectMany(m => m.Reviews).OrderByDescending(r => r.Date.Day).Select(r => r.Line).Where(x => x != null).Take(40).ToList();
            // The publication's own voice first, while one of its lines is still fresh for this band; then the shared style pool.
            var own = pub.OwnLines(band.ToString().ToLowerInvariant());
            var pool = own.Any(l => !used.Any(u => WordVariety.UsedIn(l, u))) ? own : AlbumWordTemplates.ReviewLines(pub.Style)[(int) band];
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
