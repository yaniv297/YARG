using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;
using static BandCareer.Sim.Tests.AlbumWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// S3 T44: artistic reputation and retrospective reassessment (specs/S3-albums.md "Artistic reputation", "Retrospective
    /// reassessment"), with AlbumWorld's five test publications. Reviews and audiences are set by hand where a test needs a
    /// record that was received one way and is remembered another.
    /// </summary>
    public class ReassessTests
    {
        private static string[] Keys(string prefix, int n) => Enumerable.Range(1, n).Select(i => prefix + i).ToArray();

        private static Career NewCareer(Action<Tuning> tweak = null)
        {
            var t = new Tuning();
            tweak?.Invoke(t);
            return new Career(Build(t, Publications()));
        }

        /// <summary>A punk album out for a few weeks, with the press memory cleared (tests write the reviews they need).</summary>
        private static (CareerState s, int id) Album(Career c, string prefix = "k", int from = 1) =>
            Album(c, Band(c, Enumerable.Range(from, 8).Select(i => prefix + i).ToArray()), prefix, from);

        private static (CareerState s, int id) Album(Career c, CareerState s, string prefix, int from)
        {
            var keys = Enumerable.Range(from, 8).Select(i => prefix + i).ToArray();
            var start = c.StartProject(s, "Test Record", ReleaseKind.Album);
            s = Record(c, start.State, start.Value.Id, keys);
            foreach (var k in keys) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var fin = c.FinalizeProject(s, start.Value.Id, Project(s, start.Value.Id).LastSessionOn.Value.AddDays(c.Tuning.Release.MinDaysToRelease));
            s = fin.State;
            for (int i = 0; i < 6; i++) s = c.Continue(s).State;
            s.Press.Clear();
            foreach (var r in s.Releases) r.Standing = null;
            return (s, fin.Value.Id);
        }

        private static void Review(CareerState s, string pub, int releaseId, double verdict)
        {
            if (!s.Press.TryGetValue(pub, out var mem)) s.Press[pub] = mem = new PublicationMemory();
            mem.Reviews.Add(new PressReview { ReleaseId = releaseId, Date = s.Today, Verdict = verdict, Line = "A line." });
            mem.LastImpression = verdict;
        }

        private static Release Rel(CareerState s, int id) => s.Releases.Single(r => r.Id == id);

        // ---- artistic reputation ----

        [Test]
        public void ReputationDoesntMoveWithListensOrFansAlone()
        {
            var c = NewCareer();
            var (s, id) = Album(c);
            Assert.That(c.ArtisticReputation(s).Value, Is.EqualTo(0), "nobody has written about it");
            Review(s, "punk-zine", id, 0.9);
            Review(s, "blog", id, 0.8);
            double rep = c.ArtisticReputation(s).Value;
            Assert.That(rep, Is.GreaterThan(0));

            // Ten times the listeners and fans: the same standing among writers.
            var big = s.Clone();
            foreach (var f in big.Fans.Values) f.Casual += 20000;
            big.Fans["folk"] = new SceneFans { Devoted = 5000 };
            foreach (var r in big.Recordings)
            {
                r.TotalListens *= 10;
                foreach (var a in r.Scenes.Values)
                {
                    a.Engaged *= 10;
                    a.Core *= 10;
                }
            }

            foreach (var a in Rel(big, id).Album.Scenes.Values) a.Committed *= 10;
            Rel(big, id).Album.TotalListens *= 10;
            Assert.That(c.ArtisticReputation(big).Value, Is.EqualTo(rep).Within(1e-12), "fans, listens and popularity never feed it");

            // Writers do: a rave in a big magazine raises it, a pan lowers it.
            var raved = s.Clone();
            Review(raved, "big-mag", id, 0.95);
            var panned = s.Clone();
            Review(panned, "big-mag", id, 0.05);
            Assert.That(c.ArtisticReputation(raved).Value, Is.GreaterThan(rep));
            Assert.That(c.ArtisticReputation(panned).Value, Is.LessThan(rep));
            Assert.That(c.ArtisticReputation(raved).Scenes["punk"], Is.GreaterThan(0), "a name among punk writers");
        }

        [Test]
        public void AReputationBringsMoreAttentionForTheNextRecord()
        {
            var c = NewCareer();
            var (s, first) = Album(c, Band(c, Keys("k", 16)), "k", 1);
            var (t, second) = Album(c, s, "k", 9);
            // Same band and fans; one has an acclaimed first record behind it.
            var acclaimed = t.Clone();
            Review(acclaimed, "big-mag", first, 0.95);
            Review(acclaimed, "folk-journal", first, 0.9);
            acclaimed.Press["big-mag"].LastImpression = null;
            acclaimed.Press["folk-journal"].LastImpression = null;
            var plain = t.Clone();
            var a = c.ReviewChance(acclaimed, second, "pop-site");
            var p = c.ReviewChance(plain, second, "pop-site");
            Assert.That(a.Relevance, Is.GreaterThan(p.Relevance), "a respected band matters more to writers");
            Assert.That(a.Chance, Is.GreaterThan(p.Chance));

            // A record's own reviews never count toward the attention it gets (no order effects within a release week).
            var own = t.Clone();
            Review(own, "big-mag", second, 0.95);
            Assert.That(c.ReviewChance(own, second, "pop-site").Relevance, Is.EqualTo(p.Relevance).Within(1e-12));
        }

        // ---- retrospective reassessment ----

        /// <summary>Hand-set memory of a record: how it was received, who stayed with it, who found it later, how fans feel about its songs.</summary>
        private static CareerState Remembered(CareerState s, int id, double reception, double still, double ever, double baseline, double attachment, double scale = 1)
        {
            var x = s.Clone();
            var rel = Rel(x, id);
            rel.Standing = new AlbumStanding { Reception = reception, Baseline = baseline * scale };
            rel.Album.Scenes.Clear();
            rel.Album.Scenes["punk"] = new AlbumAudience { FansHeard = 400 * scale, PublicHeard = 2000 * scale, Committed = still * 0.2 * scale, Core = still * 0.8 * scale, CommittedEver = ever * scale };
            rel.Album.TotalListens = (long) (50000 * scale);
            foreach (var key in rel.Tracks.Select(r => x.Recordings.Single(y => y.Id == r).SongKey))
            {
                var rep = x.ReputationOf(key);
                rep.Scenes.Clear();
                rep.Scenes["punk"] = new SceneSongMemory { Known = 100 * scale, Attachment = attachment };
            }

            foreach (var f in x.Fans.Values) f.Casual = (int) (f.Casual * scale);
            return x;
        }

        [Test]
        public void ReassessmentCanRaiseAndLowerStandingAndNeverReadsLaterSales()
        {
            var c = NewCareer();
            var (s, id) = Album(c);

            // Overlooked at the time; its listeners stayed, new ones kept finding it, fans love its songs.
            var risen = c.ReassessPreview(Remembered(s, id, reception: 0.3, still: 250, ever: 1000, baseline: 400, attachment: 0.8), id);
            // Acclaimed at the time; everyone moved on and nobody new came.
            var fallen = c.ReassessPreview(Remembered(s, id, reception: 0.9, still: 0, ever: 1000, baseline: 1000, attachment: -0.5), id);
            TestContext.Out.WriteLine($"risen {risen.Before:0.00} -> {risen.After:0.00} ({risen.Story}), fallen {fallen.Before:0.00} -> {fallen.After:0.00} ({fallen.Story}); press now {risen.Reconsideration:0.00}");
            Assert.That(risen.Years, Is.EqualTo(3));
            Assert.That(risen.After, Is.GreaterThan(risen.Before.Value + c.Tuning.Album.ReassessStory));
            Assert.That(risen.Story, Is.EqualTo(ReassessmentStory.Rose));
            Assert.That(risen.PublicationId, Is.Not.Null, "someone writes it");
            Assert.That(fallen.After, Is.LessThan(fallen.Before.Value - c.Tuning.Album.ReassessStory));
            Assert.That(fallen.Story, Is.EqualTo(ReassessmentStory.Fell));

            // Ten times the listeners, fans and plays, same shares: the same standing. Sales are never read.
            var bigger = c.ReassessPreview(Remembered(s, id, reception: 0.3, still: 250, ever: 1000, baseline: 400, attachment: 0.8, scale: 10), id);
            Assert.That(bigger.After, Is.EqualTo(risen.After).Within(1e-9));
        }

        [Test]
        public void NoArticleIsWrittenWithoutAStory()
        {
            var c = NewCareer(t => t.Album.Reassess.Noise = 0);
            var (s, id) = Album(c);
            var now = c.ReassessPreview(s, id);
            // Received as the press would judge it today, listeners as typical (as many still with it, as many new ones found it
            // as usual), fans lukewarm: nothing to write.
            var rt = c.Tuning.Album.Reassess;
            var plain = Remembered(s, id, reception: now.Reconsideration, still: 1000 * rt.CaringMid, ever: 1000, baseline: 1000 * (1 - rt.RediscoveryMid),
                attachment: rt.AttachmentMid);
            var r = c.ReassessPreview(plain, id);
            Assert.That(Math.Abs(r.After - r.Before.Value), Is.LessThan(c.Tuning.Album.ReassessStory));
            Assert.That(r.Story, Is.EqualTo(ReassessmentStory.None));
            Assert.That(r.PublicationId, Is.Null);
        }

        [Test]
        public void ARecordNobodyNewFindsFadesAndOneThatKeepsBeingFoundRises()
        {
            // T49: the usual trickle of new listeners finding a record is no reason to rate it higher; fewer than usual and it
            // fades, more than usual and it rises. Everything else typical.
            var c = NewCareer(t => t.Album.Reassess.Noise = 0);
            var (s, id) = Album(c);
            var rt = c.Tuning.Album.Reassess;
            double reception = c.ReassessPreview(s, id).Reconsideration;
            CareerState With(double rediscovery) => Remembered(s, id, reception, still: 1000 * rt.CaringMid, ever: 1000, baseline: 1000 * (1 - rediscovery), attachment: rt.AttachmentMid);
            var usual = c.ReassessPreview(With(rt.RediscoveryMid), id);
            var forgotten = c.ReassessPreview(With(0), id);
            var found = c.ReassessPreview(With(Math.Min(0.95, rt.RediscoveryMid + rt.RediscoveryFull)), id);
            TestContext.Out.WriteLine($"usual {usual.After:0.000}, forgotten {forgotten.After:0.000}, found {found.After:0.000}, before {usual.Before:0.000}");
            Assert.That(usual.After, Is.EqualTo(usual.Before.Value).Within(0.03));
            Assert.That(forgotten.After, Is.LessThan(usual.After - 0.05));
            Assert.That(found.After, Is.GreaterThan(usual.After + 0.05));
        }

        [Test]
        public void TheThreeYearCheckpointRunsOnceAndOnlyAStoryMakesAnArticle()
        {
            var c = NewCareer();
            var (s, id) = Album(c);
            var events = new List<ListeningEvent>();
            for (int i = 0; i < 200 && !(Rel(s, id).Standing?.Checkpoints.Contains(3) ?? false); i++)
            {
                var o = c.Continue(s);
                events.AddRange(o.Value.Events);
                s = o.State;
            }

            var st = Rel(s, id).Standing;
            Assert.That(st.Checkpoints, Is.EqualTo(new[] { 3 }));
            Assert.That(st.Reassessments, Has.Count.EqualTo(1));
            Assert.That(st.Retrospective, Is.EqualTo(st.Reassessments[0].After));
            Assert.That(s.Today.DaysSince(Rel(s, id).Date), Is.GreaterThanOrEqualTo(3 * 364));
            int articles = events.Count(e => e.Kind == ListeningEventKind.Reassessed && e.ReleaseId == id);
            Assert.That(articles, Is.EqualTo(st.Reassessments[0].Story == ReassessmentStory.None ? 0 : 1));
            s = c.Continue(s).State;
            Assert.That(Rel(s, id).Standing.Reassessments, Has.Count.EqualTo(1), "a checkpoint runs once");
        }
    }
}
