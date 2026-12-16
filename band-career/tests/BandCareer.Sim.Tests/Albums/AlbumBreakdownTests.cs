using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;
using static BandCareer.Sim.Tests.AlbumWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// S3 T47: the designer breakdown (specs/S3-albums.md "Designer breakdown"). Continue(explain: true) returns, for each
    /// Monday, every weekly album number, every review decision, reassessment checkpoint and identity change with its parts.
    /// </summary>
    public class AlbumBreakdownTests
    {
        private static string[] Keys(string prefix, int from, int to) => Enumerable.Range(from, to - from + 1).Select(i => prefix + i).ToArray();

        private static Career NewCareer() => new Career(Build(new Tuning(), Publications()));

        private static Release Rel(CareerState s, int id) => s.Releases.Single(r => r.Id == id);

        private static Breakdown Part(Breakdown b, string label) =>
            b.Parts.FirstOrDefault(p => p.Label == label) ?? throw new AssertionException("no '" + label + "' under '" + b.Label + "':\n" + b);

        private static IEnumerable<Breakdown> All(Breakdown b) => new[] { b }.Concat(b.Parts.SelectMany(All));

        /// <summary>A known band's album, continued with explain on until its first Monday; the Monday's breakdown.</summary>
        private static (Career c, CareerState before, CareerState after, int id, Breakdown monday) ReleaseMonday()
        {
            var c = NewCareer();
            var keys = Keys("k", 1, 8);
            var s = Band(c, keys);
            s.Seed = 3;
            s.Fans.Clear();
            foreach (var sc in c.World.Scenes) s.Fans[sc.Id] = new SceneFans { Casual = 30000 };
            var start = c.StartProject(s, "Loud One", ReleaseKind.Album);
            s = Record(c, start.State, start.Value.Id, keys);
            foreach (var k in keys) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var fin = c.FinalizeProject(s, start.Value.Id, Project(s, start.Value.Id).LastSessionOn.Value.AddDays(14));
            s = fin.State;
            for (int i = 0; i < 10; i++)
            {
                var o = c.Continue(s, explain: true);
                if (Rel(o.State, fin.Value.Id).Album.WeeklyListens.Count == 1)
                    return (c, s, o.State, fin.Value.Id, o.Value.Breakdowns.Single(b => b.Note == o.State.Today.ToString()));
                s = o.State;
            }

            throw new AssertionException("the album never came out");
        }

        [Test]
        public void EveryWeeklyAlbumNumberIsExplained()
        {
            var (c, before, after, id, monday) = ReleaseMonday();
            var album = Part(Part(monday, "albums"), "album " + id);
            var rel = Rel(after, id);
            Assert.That(Part(album, "listens").Value, Is.EqualTo(rel.Album.WeeklyListens.Last()));

            foreach (var sc in c.World.Scenes.Select(x => x.Id))
            {
                var scene = Part(album, "scene " + sc);
                var appeal = Part(scene, "appeal");
                var parts = new[] { "tracks", "shape", "closer", "order", "resonance", "noise" }.Sum(p => Part(appeal, p).Value);
                Assert.That(appeal.Value, Is.EqualTo(parts).Within(1e-9), "album appeal is the sum of its parts");
                Assert.That(appeal.Value, Is.EqualTo(c.AlbumAppeal(after, id, sc).Total).Within(1e-9));

                foreach (var label in new[] { "exposure", "committed", "samplers", "continuation", "track contacts", "fans won", "listens" }) Part(scene, label);
                var exposure = Part(scene, "exposure");
                foreach (var label in new[] { "fans hearing it", "word of mouth, reviews and live", "campaigns", "single spill", "new public" }) Part(exposure, label);

                var aud = rel.Album.Scenes.TryGetValue(sc, out var a) ? a : null;
                double committed = Part(Part(scene, "committed"), "fans").Value + Part(Part(scene, "committed"), "public").Value;
                Assert.That(committed, Is.EqualTo(aud?.LastNewCommitted ?? 0).Within(1e-6));
                Assert.That(Part(scene, "continuation").Parts, Has.Count.EqualTo(rel.Tracks.Count), "how many samplers reach each track");

                // The contacts handed to each recording are what each recording got.
                var handed = Part(scene, "track contacts");
                for (int i = 0; i < rel.Tracks.Count; i++)
                {
                    var rec = after.Recordings.Single(r => r.Id == rel.Tracks[i]);
                    double got = rec.Scenes.TryGetValue(sc, out var ra) ? ra.PendingFromAlbum + ra.PendingFans : 0; // T142: song talk waits in Pending too
                    var was = before.Recordings.Single(r => r.Id == rel.Tracks[i]);
                    double had = was.Scenes.TryGetValue(sc, out var wa) ? wa.PendingFromAlbum + wa.PendingFans : 0;
                    Assert.That(Part(handed, "track " + (i + 1)).Value, Is.EqualTo(got - had).Within(1e-6), sc + " track " + (i + 1));
                }
            }
        }

        [Test]
        public void EveryReviewDecisionIsExplained()
        {
            var (c, _, after, id, monday) = ReleaseMonday();
            var press = Part(Part(monday, "press"), "release " + id);
            var reviews = c.Reviews(after, id).Reviews;
            Assert.That(reviews, Is.Not.Empty);
            foreach (var pub in c.World.Publications)
            {
                var p = Part(press, "pub " + pub.Id);
                var chance = Part(p, "chance");
                foreach (var label in new[] { "relevance", "memory", "interest", "threshold", "taste", "roll" }) Part(chance, label);
                var review = reviews.FirstOrDefault(r => r.PublicationId == pub.Id);
                Assert.That(p.Value, Is.EqualTo(review == null ? 0 : 1), pub.Id + ": reviewed or passed");
                if (review == null) continue;
                var verdict = Part(p, "verdict");
                Assert.That(verdict.Value, Is.EqualTo(review.Verdict).Within(1e-9));
                foreach (var label in new[] { "taste", "generosity", "contrarianism", "fashion", "history", "noise", "loyalty", "stakes" }) Part(verdict, label);
            }
        }

        [Test]
        public void ReassessmentAndErasAreExplained()
        {
            var c = NewCareer();
            var s = Band(c, Keys("k", 1, 8).Concat(Keys("q", 1, 4)).ToArray());
            int id;
            (s, id) = IdentityTests.Out(c, s, ReleaseKind.Album, "Loud One", Keys("k", 1, 8));

            // The EP away from the album's sound: its era decision is in the breakdown.
            var start = c.StartProject(s, "Quiet Turn", ReleaseKind.EP);
            s = Record(c, start.State, start.Value.Id, Keys("q", 1, 4));
            foreach (var k in Keys("q", 1, 4)) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var fin = c.FinalizeProject(s, start.Value.Id, Project(s, start.Value.Id).LastSessionOn.Value.AddDays(14));
            s = fin.State;
            Breakdown decision = null;
            for (int i = 0; i < 10 && decision == null; i++)
            {
                var o = c.Continue(s, explain: true);
                s = o.State;
                decision = o.Value.Breakdowns.SelectMany(All).FirstOrDefault(b => b.Label == "release " + fin.Value.Id && b.Parts.Any(p => p.Label == "distance to era"));
            }

            Assert.That(decision, Is.Not.Null, "the era decision for the EP");
            Assert.That(Part(decision, "distance to era").Value, Is.GreaterThan(c.Tuning.Album.EraDistance));
            Assert.That(decision.Note, Does.Contain("waits"));

            // The three-year checkpoint: every input.
            s.Today = Rel(s, id).Date.AddDays(3 * 364).OnOrAfter(DayOfWeek.Monday).AddDays(-1);
            var three = c.Continue(s, explain: true);
            var r = Rel(three.State, id).Standing.Reassessments.Single();
            var cp = three.Value.Breakdowns.SelectMany(All).Single(b => b.Label == "checkpoint " + id);
            Assert.That(Part(cp, "caring").Value, Is.EqualTo(r.Caring));
            Assert.That(Part(cp, "attachment").Value, Is.EqualTo(r.Attachment));
            Assert.That(Part(cp, "rediscovery").Value, Is.EqualTo(r.Rediscovery));
            Assert.That(Part(cp, "reconsideration").Value, Is.EqualTo(r.Reconsideration));
            Assert.That(Part(cp, "development").Value, Is.EqualTo(r.Development));
            Assert.That(Part(cp, "after").Value, Is.EqualTo(r.After));
            Assert.That(Part(cp, "story").Note, Is.EqualTo(r.Story.ToString()));

            var identity = three.Value.Breakdowns.SelectMany(All).Single(b => b.Label == "public identity");
            Part(identity, "moved");
            Part(identity, "still to go");
        }

        [Test]
        public void ExplainingChangesNothing()
        {
            var c = NewCareer();
            var keys = Keys("k", 1, 8);
            var s = Band(c, keys);
            var start = c.StartProject(s, "Loud One", ReleaseKind.Album);
            s = Record(c, start.State, start.Value.Id, keys);
            foreach (var k in keys) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            s = c.FinalizeProject(s, start.Value.Id, Project(s, start.Value.Id).LastSessionOn.Value.AddDays(14)).State;
            CareerState a = s, b = s;
            for (int i = 0; i < 8; i++)
            {
                var plain = c.Continue(a);
                Assert.That(plain.Value.Breakdowns, Is.Null.Or.Empty, "nothing built unless asked");
                a = plain.State;
                b = c.Continue(b, explain: true).State;
            }

            Assert.That(b.ToJson(), Is.EqualTo(a.ToJson()));
        }
    }
}
