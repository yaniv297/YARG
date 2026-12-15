using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>The band's artistic reputation, 0..1 (hidden; shown only in words), overall and among each scene's writers.</summary>
    public sealed class ArtisticReputationView
    {
        public double Value;
        /// <summary>scene id -> reputation among the writers who listen with that scene's ears ("a cult name among indie writers").</summary>
        public Dictionary<string, double> Scenes = new Dictionary<string, double>();
    }

    /// <summary>
    /// Artistic reputation (specs/S3-albums.md "Artistic reputation"): what writers think of the band, from its reviews (each
    /// weighted by the publication's standing and readers) and its records' retrospective standing. Fans, listens and
    /// popularity never feed it. Derived from the save every time; nothing stored.
    /// </summary>
    internal static class ArtisticReputationModel
    {
        internal static ArtisticReputationView Of(World world, CareerState s, int? exceptRelease = null)
        {
            var t = world.Tuning.Album.Reputation;
            var res = new ArtisticReputationView();
            double evidence = 0;
            var sceneEvidence = new Dictionary<string, double>();
            foreach (var rel in s.Releases.Where(r => r.Kind != ReleaseKind.Single && r.Id != exceptRelease))
            {
                double w = 0, acc = 0;
                var sw = new Dictionary<string, double>();
                var sa = new Dictionary<string, double>();
                foreach (var kv in s.Press)
                {
                    var pub = world.Publications?.FirstOrDefault(p => p.Id == kv.Key);
                    if (pub == null) continue;
                    double readers = pub.Reach.Where(x => x.Value > 0).Sum(x => x.Value * Listening.WorldSize(world.Tuning.Release, x.Key));
                    double pw = pub.Standing * readers / (readers + Math.Max(1, t.ReaderHalf));
                    if (pw <= 0) continue;
                    var taste = pub.TasteScenes();
                    foreach (var r in kv.Value.Reviews.Where(r => r.ReleaseId == rel.Id))
                    {
                        w += pw;
                        acc += pw * r.Verdict;
                        foreach (var sc in taste)
                        {
                            Add(sw, sc.Key, pw * sc.Value);
                            Add(sa, sc.Key, pw * sc.Value * r.Verdict);
                        }
                    }
                }

                double? retro = rel.Standing?.Retrospective;
                if (w <= 0 && !retro.HasValue) continue;
                double Value(double weight, double sum) =>
                    weight <= 0 ? retro.Value : retro.HasValue ? (1 - t.RetrospectiveWeight) * sum / weight + t.RetrospectiveWeight * retro.Value : sum / weight;

                evidence += (w > 0 ? w : t.RetrospectiveAttention) * 2 * (Value(w, acc) - t.Mid);
                foreach (var sc in sw) Add(sceneEvidence, sc.Key, sc.Value * 2 * (Value(sc.Value, sa[sc.Key]) - t.Mid));
            }

            res.Value = Saturate(t, evidence);
            foreach (var kv in sceneEvidence) res.Scenes[kv.Key] = Saturate(t, kv.Value);
            return res;
        }

        private static double Saturate(ReputationTuning t, double evidence) => 1 - Math.Exp(-Math.Max(0, evidence) / Math.Max(1e-6, t.Scale));

        private static void Add(Dictionary<string, double> d, string k, double v) => d[k] = (d.TryGetValue(k, out var x) ? x : 0) + v;
    }

    /// <summary>
    /// Retrospective reassessment (specs/S3-albums.md "Retrospective reassessment"), on Mondays: at 3, 5 and 10 years after an
    /// EP or album came out, how it is seen now. Inputs are shares and levels, never later sales or the band's later
    /// success: how many of its listeners kept caring, fans' attachment to its songs, rediscovery, the press judging it again
    /// without the buzz of the time (retrospective publications most) and how it relates to what came after. Both directions.
    /// An article only when there's a story. Its random draws are its own streams ("reassess...").
    /// </summary>
    public static class ReassessWeek
    {
        /// <param name="bd">The designer breakdown, filled when given: every input of each checkpoint run and whether it made a story.</param>
        public static List<ListeningEvent> Run(World world, CareerState s, Breakdown bd = null)
        {
            var events = new List<ListeningEvent>();
            var years = (world.Tuning.Album.ReassessYears ?? new int[0]).OrderBy(x => x).ToList();
            foreach (var rel in Listening.OutAlbums(s))
            {
                var al = rel.Album;
                // A year on: rediscovery counts the listeners who come after this.
                if (al.WeeklyListens.Count >= 52 && rel.Standing?.Baseline == null)
                {
                    rel.Standing ??= new AlbumStanding();
                    rel.Standing.Baseline = Ever(al);
                }

                foreach (int y in years)
                {
                    if (rel.Standing != null && rel.Standing.Checkpoints.Contains(y)) continue;
                    if (s.Today.DaysSince(rel.Date) < y * 364) break;
                    var r = Assess(world, s, rel, y);
                    rel.Standing ??= new AlbumStanding();
                    rel.Standing.Checkpoints.Add(y);
                    rel.Standing.Reassessments.Add(r);
                    rel.Standing.Retrospective = r.After;
                    rel.Standing.Baseline = Ever(al);
                    bd?.Add(Explain(world, rel, r));
                    if (r.Story != ReassessmentStory.None)
                        events.Add(new ListeningEvent { Kind = ListeningEventKind.Reassessed, ReleaseId = rel.Id, PublicationId = r.PublicationId });
                    break; // one checkpoint a week
                }
            }

            return events;
        }

        private static double Ever(AlbumListening al) => al.Scenes.Values.Sum(a => a.CommittedEver);

        /// <summary>A checkpoint's inputs and outcome, for the designer breakdown.</summary>
        internal static Breakdown Explain(World world, Release rel, Reassessment r)
        {
            var b = new Breakdown("checkpoint " + rel.Id, r.Years, (rel.Title ?? "") + ", " + r.Years + " years on");
            b.Add("before", r.Before ?? double.NaN, r.Before.HasValue ? "retrospective, else reception" : "never reviewed");
            b.Add("caring", r.Caring, "share of everyone who committed still with it");
            b.Add("attachment", r.Attachment, "fans' attachment to its songs");
            b.Add("rediscovery", r.Rediscovery, "share of its committed listeners who came since the last look");
            b.Add("reconsideration", r.Reconsideration, "the press judging it again, no hype");
            b.Add("development", r.Development, "a record later eras grew from, or the peak nothing matched");
            b.Add("after", r.After);
            b.Add("story", r.Story == ReassessmentStory.None ? 0 : 1, r.Story.ToString());
            if (r.PublicationId != null) b.Add("writer", 0, world.Publications?.FirstOrDefault(p => p.Id == r.PublicationId)?.Name ?? r.PublicationId);
            return b;
        }

        /// <summary>The next checkpoint for a record, worked out now. Pure: the state is not changed.</summary>
        internal static Reassessment Assess(World world, CareerState s, Release rel, int years)
        {
            var t = world.Tuning.Album;
            var rt = t.Reassess;
            var st = rel.Standing;
            var al = rel.Album ?? new AlbumListening();
            var r = new Reassessment { Years = years, Date = s.Today, Before = st?.Retrospective ?? st?.Reception };

            double ever = Ever(al);
            double still = al.Scenes.Values.Sum(a => a.Committed + a.Core);
            r.Caring = ever > 0 ? Math.Min(1, still / ever) : rt.CaringMid;
            r.Attachment = Attachment(s, rel, rt);
            r.Rediscovery = ever > 0 && st?.Baseline != null ? Math.Max(0, ever - st.Baseline.Value) / ever : 0;
            var (recon, writer) = Reconsider(world, s, rel, years);
            r.Reconsideration = recon;
            double prev = r.Before ?? recon;
            r.Development = Development(world, s, rel, prev);

            double after = prev + rt.ReconsiderWeight * (recon - prev)
                           + rt.CaringWeight * Clamp((r.Caring - rt.CaringMid) / Math.Max(1e-6, rt.CaringMid), -1, 1)
                           + rt.AttachmentWeight * (r.Attachment - rt.AttachmentMid)
                           + rt.RediscoveryWeight * Clamp((r.Rediscovery - rt.RediscoveryMid) / Math.Max(1e-6, rt.RediscoveryFull), -1, 1)
                           + rt.DevelopmentWeight * r.Development
                           + Rng.For(s.Seed, "reassess", rel.Id, years).Signed(rt.Noise);
            r.After = Clamp(after, 0, 1);

            // A story: the standing moved clearly from where it stood (the reception, or the last article), or it became the
            // band's defining work. Never just an anniversary.
            var lastStory = st?.Reassessments.LastOrDefault(x => x.Story != ReassessmentStory.None);
            double from = lastStory?.After ?? st?.Reception ?? rt.NoReception;
            if (r.After - from >= t.ReassessStory) r.Story = ReassessmentStory.Rose;
            else if (from - r.After >= t.ReassessStory) r.Story = ReassessmentStory.Fell;
            else if (BecameDefining(s, rel, r, rt) && !(st?.Reassessments.Any(x => x.Story == ReassessmentStory.Defining) ?? false))
                r.Story = ReassessmentStory.Defining;
            if (r.Story != ReassessmentStory.None) r.PublicationId = writer;
            return r;
        }

        /// <summary>Fans' attachment to its songs (S1 memory: known x attachment over known), a level; neutral when nobody knows them.</summary>
        private static double Attachment(CareerState s, Release rel, ReassessTuning rt)
        {
            double known = 0, sum = 0;
            foreach (var id in rel.Tracks)
            {
                var rec = s.Recordings.FirstOrDefault(r => r.Id == id);
                if (rec == null || !s.Reputation.TryGetValue(rec.SongKey, out var rep)) continue;
                foreach (var m in rep.Scenes.Values)
                {
                    known += m.Known;
                    sum += m.Known * m.Attachment;
                }
            }

            return known > 0 ? sum / known : rt.AttachmentMid;
        }

        /// <summary>
        /// The press judging it again now: each publication's taste over the record (no hype, no loyalty, no history), weighted by
        /// its standing, how much it looks back (retrospective publications most) and how interesting the record is to it. Also
        /// who would write about it.
        /// </summary>
        private static (double value, string writer) Reconsider(World world, CareerState s, Release rel, int years)
        {
            var t = world.Tuning.Album;
            var pubs = world.Publications ?? new List<PublicationDef>();
            if (pubs.Count == 0) return (rel.Standing?.Retrospective ?? rel.Standing?.Reception ?? t.Reassess.NoReception, null);
            var profile = AlbumTracks.ProfileOf(world, s, rel.Tracks);
            var appeal = world.Scenes.ToDictionary(x => x.Id, x => AlbumAppealModel.Of(world, s, rel, x.Id, profile));
            double w = 0, sum = 0, best = -1;
            string writer = null;
            foreach (var pub in pubs)
            {
                double taste = PressWeek.Taste(world, s, rel, pub, appeal, profile);
                double score = taste + (pub.Temperament?.Generosity ?? 0) * t.Press.GenerosityWeight
                                     + Rng.For(s.Seed, "reassess-verdict", pub.Id, rel.Id, years).Signed(t.Press.Noise);
                double interest = 1 / (1 + Math.Exp(-(taste - t.Press.VerdictMid) / Math.Max(1e-6, t.Press.AttentionWidth)));
                double pw = pub.Standing * (1 + t.Reassess.RetrospectiveBoost * pub.Retrospective) * interest;
                w += pw;
                sum += pw * PressWeek.Verdict(t.Press, score);
                if (pw > best)
                {
                    best = pw;
                    writer = pub.Id;
                }
            }

            return (w > 0 ? sum / w : t.Reassess.NoReception, writer);
        }

        /// <summary>
        /// How it relates to the band's later work, 0..1: a record later eras grew from (closer to a later era's sound than its
        /// own era was), or the peak nothing after matched. 0 with nothing after it.
        /// </summary>
        private static double Development(World world, CareerState s, Release rel, double standing)
        {
            var t = world.Tuning.Album;
            var later = Listening.OutAlbums(s).Where(r => r.Id != rel.Id && r.Date > rel.Date).ToList();
            if (later.Count == 0) return 0;
            double peak = later.All(r => standing >= (r.Standing?.Retrospective ?? r.Standing?.Reception ?? 0) + t.Reassess.PeakMargin) ? 1 : 0;

            double grew = 0;
            var eras = s.Identity.Eras;
            int own = eras.FindIndex(e => e.Releases.Contains(rel.Id) || e.Departures.Contains(rel.Id));
            if (own >= 0)
            {
                var sound = IdentityModel.SoundOf(world, s, rel);
                var ownSound = IdentityModel.SoundOfRecords(world, s, eras[own].Releases);
                for (int i = own + 1; i < eras.Count; i++)
                {
                    var next = IdentityModel.SoundOfRecords(world, s, eras[i].Releases);
                    double ahead = (IdentityModel.Distance(t, ownSound, next) - IdentityModel.Distance(t, sound, next)) / Math.Max(1e-6, t.EraDistance);
                    grew = Math.Max(grew, Clamp(ahead, 0, 1));
                }
            }

            return Math.Max(peak, grew);
        }

        /// <summary>It now stands clearly above every other EP or album of the band's, and didn't before.</summary>
        private static bool BecameDefining(CareerState s, Release rel, Reassessment r, ReassessTuning rt)
        {
            var others = s.Releases.Where(x => x.Kind != ReleaseKind.Single && x.Id != rel.Id && x.Date <= s.Today).ToList();
            if (others.Count == 0) return false;
            double top = others.Max(x => x.Standing?.Retrospective ?? x.Standing?.Reception ?? 0);
            return r.After >= top + rt.DefiningMargin && (r.Before ?? 0) < top + rt.DefiningMargin;
        }

        private static double Clamp(double v, double lo, double hi) => Math.Max(lo, Math.Min(hi, v));
    }

    public sealed partial class Career
    {
        /// <summary>The band's artistic reputation (what writers think of it), overall and per scene. Never from fans or listens.</summary>
        public ArtisticReputationView ArtisticReputation(CareerState state) => ArtisticReputationModel.Of(World, state);

        /// <summary>The record's next reassessment checkpoint as it would come out today (designer breakdown and tests). Changes nothing.</summary>
        public Reassessment ReassessPreview(CareerState state, int releaseId)
        {
            var rel = AlbumRelease(state, releaseId);
            var years = (Tuning.Album.ReassessYears ?? new int[0]).OrderBy(x => x).ToList();
            int next = years.FirstOrDefault(y => !(rel.Standing?.Checkpoints.Contains(y) ?? false));
            return ReassessWeek.Assess(World, state, rel, next == 0 && years.Count > 0 ? years.Last() : next);
        }
    }
}
