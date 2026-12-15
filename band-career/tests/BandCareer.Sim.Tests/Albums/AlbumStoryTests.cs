using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BandCareer.Sim;
using NUnit.Framework;
using static BandCareer.Sim.Tests.AlbumWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// S3 T47: the album story and page data (specs/S3-albums.md "The album story and page data"), and the words for
    /// attention, acclaim, how a record is seen now, artistic reputation and being known for old material.
    /// </summary>
    public class AlbumStoryTests
    {
        private static string[] Keys(string prefix, int from, int to) => Enumerable.Range(from, to - from + 1).Select(i => prefix + i).ToArray();

        private static Career NewCareer(Action<Tuning> tweak = null, bool press = true)
        {
            var t = new Tuning();
            t.Release.SparkBase = 0;
            t.Release.RadioAddPitched = 0;
            t.Release.RadioUnpitchedFactor = 0;
            tweak?.Invoke(t);
            return new Career(Build(t, press ? Publications() : null));
        }

        private static CareerState Weeks(Career c, CareerState s, int weeks)
        {
            for (int i = 0; i < weeks; i++) s = c.Continue(s).State;
            return s;
        }

        private static Release Rel(CareerState s, int id) => s.Releases.Single(r => r.Id == id);

        /// <summary>Two advance singles, then the album with a track nine the punk crowd loves; a year on.</summary>
        private static (Career c, CareerState s, int id) ALife()
        {
            var c = NewCareer(t => t.Release.ResonanceSpread = 0.2);
            var order = Keys("m", 1, 8).Concat(new[] { "k1" }).ToArray();
            var s = Band(c, order.Concat(new[] { "m9" }).ToArray());
            s.Fans["punk"] = new SceneFans { Casual = 5000 };
            var start = c.StartProject(s, "Debut", ReleaseKind.Album);
            s = Record(c, start.State, start.Value.Id, order.Concat(new[] { "m9" }).ToArray());
            foreach (var k in order) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var friday = Project(s, start.Value.Id).LastSessionOn.Value.AddDays(14).OnOrAfter(DayOfWeek.Friday);
            s = c.ScheduleSingle(s, RecId(s, "m1"), RecId(s, "m9"), friday).State;
            s = c.ScheduleSingle(s, RecId(s, "m2"), null, friday.AddDays(28)).State;
            var fin = c.FinalizeProject(s, start.Value.Id, friday.AddDays(56));
            s = Weeks(c, fin.State, 60);
            return (c, s, fin.Value.Id);
        }

        [Test]
        public void TheAlbumStoryTellsItsLifeInOrder()
        {
            var (c, s, id) = ALife();
            var rel = Rel(s, id);
            var story = c.AlbumStory(s, id);

            Assert.That(story.Title, Is.EqualTo("Debut"));
            Assert.That(story.Kind, Is.EqualTo(ReleaseKind.Album));
            Assert.That(story.Date, Is.EqualTo(rel.Date));
            Assert.That(story.FormatWords, Is.Not.Empty);
            Assert.That(story.Minutes, Is.GreaterThan(30));
            Assert.That(story.Sound.Text, Is.Not.Empty, "its sound in words");
            Assert.That(story.Era, Is.Not.Null.And.Not.Empty, "its era");

            // The tracklist in running order, each with its listeners, popularity and standing in words.
            Assert.That(story.Tracks.Select(t => t.RecordingId), Is.EqualTo(rel.Tracks), "running order, never sorted by anything");
            Assert.That(story.Tracks.Select(t => t.Number), Is.EqualTo(Enumerable.Range(1, rel.Tracks.Count)));
            Assert.That(story.Tracks[0].Title, Is.EqualTo(Title("m1")));
            Assert.That(story.Tracks[0].AdvanceSingle, Is.True);
            Assert.That(story.Tracks[8].AdvanceSingle, Is.False);
            Assert.That(story.Tracks.Sum(t => t.Listeners), Is.GreaterThan(0));
            Assert.That(story.Tracks.Any(t => t.PopularityWords != null), Is.True);
            Assert.That(story.AdvanceSingles, Has.Count.EqualTo(2));

            // Listeners over time and fans won are the album's own.
            Assert.That(story.WeeklyListens, Is.EqualTo(rel.Album.WeeklyListens));
            Assert.That(story.FansWon, Is.EqualTo(rel.Album.FansWon));
            Assert.That(story.SurpriseFavourite, Is.EqualTo(RecId(s, "k1")));
            Assert.That(story.Reviews.Count, Is.EqualTo(c.Reviews(s, id).Attention));
            Assert.That(story.AttentionWords, Is.Not.Empty);
            Assert.That(story.SeenNow, Is.Not.Empty, "too soon to say, in words");

            // Dated events, in order: the singles came first, then the record, then what happened to it.
            var ev = story.Events;
            Assert.That(ev.Select(e => e.Date.Day), Is.Ordered);
            var kinds = ev.Select(e => e.Kind).ToList();
            Assert.That(kinds.IndexOf(AlbumStoryEventKind.AdvanceSingle), Is.LessThan(kinds.IndexOf(AlbumStoryEventKind.Released)));
            Assert.That(kinds.Count(k => k == AlbumStoryEventKind.AdvanceSingle), Is.EqualTo(2));
            Assert.That(kinds.Count(k => k == AlbumStoryEventKind.Review), Is.EqualTo(story.Reviews.Count));
            var surprise = ev.Single(e => e.Kind == AlbumStoryEventKind.SurpriseFavourite);
            Assert.That(surprise.RecordingId, Is.EqualTo(RecId(s, "k1")));
            Assert.That(surprise.Date, Is.EqualTo(rel.Album.SurpriseOn));
            if (rel.Album.PeakWeek > 1) Assert.That(kinds, Does.Contain(AlbumStoryEventKind.Peak));
            foreach (var e in ev) Assert.That(e.Text, Is.Not.Empty, e.Kind.ToString());
        }

        [Test]
        public void TheStoryRanksNothingAndItsWordsCarryNoScores()
        {
            var (c, s, id) = ALife();
            var story = c.AlbumStory(s, id);
            var words = new List<string> { story.FormatWords, story.AttentionWords, story.AcclaimWords, story.SeenNow, story.Era };
            words.AddRange(story.Events.Select(e => e.Text));
            words.AddRange(story.Tracks.Select(t => t.PopularityWords));
            words.AddRange(story.Tracks.Select(t => t.StandingWords));
            foreach (var w in words.Where(x => x != null))
                Assert.That(w, Does.Not.Match(@"\b(best|worst|rank|rated|score|out of)\b").IgnoreCase.And.Not.Match(@"\d+ ?/ ?\d+"), w);
            // Song titles here have digits in them ("Song M1"); the words around them never do.
            string Plain(string x) => story.Tracks.Aggregate(x, (acc, t) => acc.Replace(t.Title, "a song"));
            foreach (var e in story.Events.Where(e => e.Kind != AlbumStoryEventKind.Peak))
                Assert.That(Plain(e.Text), Does.Not.Match(@"\d"), "facts as words: " + e.Text);
        }

        [Test]
        public void HowARecordIsSeenNowFollowsItsReassessments()
        {
            var c = NewCareer();
            var keys = Keys("k", 1, 8);
            var s = Band(c, keys);
            int id;
            (s, id) = IdentityTests.Out(c, s, ReleaseKind.Album, "Loud One", keys);

            string Seen(double? reception, double? retro, ReassessmentStory story = ReassessmentStory.None)
            {
                var x = s.Clone();
                var rel = Rel(x, id);
                rel.Standing = new AlbumStanding { Reception = reception, Retrospective = retro };
                if (retro.HasValue)
                    rel.Standing.Reassessments.Add(new Reassessment
                    {
                        Years = 3, Date = x.Today, Before = reception, After = retro.Value, Story = story,
                        PublicationId = story == ReassessmentStory.None ? null : "big-mag",
                    });
                var st = c.AlbumStory(x, id);
                if (story != ReassessmentStory.None)
                {
                    var article = st.Events.Single(e => e.Kind == AlbumStoryEventKind.Reassessed);
                    Assert.That(article.PublicationId, Is.EqualTo("big-mag"));
                    Assert.That(st.Articles, Has.Count.EqualTo(1));
                }
                else Assert.That(st.Events.Any(e => e.Kind == AlbumStoryEventKind.Reassessed), Is.False, "a checkpoint without a story isn't an event");

                return st.SeenNow;
            }

            string soon = Seen(0.6, null), rose = Seen(0.3, 0.7, ReassessmentStory.Rose), fell = Seen(0.85, 0.5, ReassessmentStory.Fell);
            string same = Seen(0.6, 0.62), defining = Seen(0.6, 0.9, ReassessmentStory.Defining);
            TestContext.Out.WriteLine(string.Join(" | ", soon, rose, fell, same, defining));
            Assert.That(new[] { soon, rose, fell, same, defining }.Distinct().Count(), Is.EqualTo(5), "five different situations read differently");
        }

        [Test]
        public void ADepartureAndAnEraAreToldAsSuch()
        {
            var c = NewCareer(press: false);
            var s = Band(c, Keys("k", 1, 16).Concat(Keys("q", 1, 4)).ToArray());
            int a1, ep, a2;
            (s, a1) = IdentityTests.Out(c, s, ReleaseKind.Album, "Loud One", Keys("k", 1, 8));
            (s, ep) = IdentityTests.Out(c, s, ReleaseKind.EP, "Quiet Turn", Keys("q", 1, 4));
            (s, a2) = IdentityTests.Out(c, s, ReleaseKind.Album, "Loud Two", Keys("k", 9, 16));
            var era = s.Identity.Eras.Single();
            Assert.That(c.AlbumStory(s, a1).Era, Does.Contain(era.Name));
            Assert.That(c.AlbumStory(s, a1).Departure, Is.False);
            var quiet = c.AlbumStory(s, ep);
            Assert.That(quiet.Departure, Is.True, "a one-off inside its era");
            Assert.That(quiet.Era, Does.Contain(era.Name));
            Assert.That(quiet.FormatWords, Does.Contain("EP"));

            s = c.RenameEra(s, era.Id, "the garage years").State;
            Assert.That(c.AlbumStory(s, a2).Era, Does.Contain("the garage years"), "the player's name for it");
        }

        [Test]
        public void AttentionAcclaimAndReputationAreWordsThatMoveWithTheCritics()
        {
            var c = NewCareer();
            var keys = Keys("k", 1, 8);
            var s = Band(c, keys);
            int id;
            (s, id) = IdentityTests.Out(c, s, ReleaseKind.Album, "Loud One", keys);

            CareerState With(params (string pub, double verdict)[] reviews)
            {
                var x = s.Clone();
                x.Press.Clear();
                foreach (var (pub, v) in reviews)
                    x.Press[pub] = new PublicationMemory { Reviews = { new PressReview { ReleaseId = id, Date = x.Today, Verdict = v, Line = "A line." } }, LastImpression = v };
                Rel(x, id).Standing = null;
                return x;
            }

            var none = c.AlbumStory(With(), id);
            var loved = c.AlbumStory(With(("big-mag", 0.95), ("punk-zine", 0.92), ("blog", 0.9)), id);
            var split = c.AlbumStory(With(("big-mag", 0.95), ("folk-journal", 0.1), ("blog", 0.5)), id);
            var panned = c.AlbumStory(With(("big-mag", 0.05), ("punk-zine", 0.1), ("blog", 0.08)), id);
            TestContext.Out.WriteLine(string.Join(" | ", none.AttentionWords, loved.AcclaimWords, split.AcclaimWords, panned.AcclaimWords));
            Assert.That(none.AttentionWords, Is.Not.EqualTo(loved.AttentionWords));
            Assert.That(none.AcclaimWords, Is.Null, "no reviews: no acclaim either way");
            Assert.That(new[] { loved.AcclaimWords, split.AcclaimWords, panned.AcclaimWords }.Distinct().Count(), Is.EqualTo(3));

            string nobody = c.ReputationWords(With()), respected = c.ReputationWords(With(("big-mag", 0.99), ("punk-zine", 0.99), ("folk-journal", 0.99), ("pop-site", 0.99)));
            Assert.That(nobody, Is.Not.Empty);
            Assert.That(respected, Is.Not.EqualTo(nobody), "artistic reputation in words");
            Assert.That(respected, Does.Not.Match(@"\d"));
        }

        [Test]
        public void BeingKnownForOldMaterialIsSaidWhenTheBandHasMovedOn()
        {
            var c = NewCareer(press: false);
            var s = Band(c, Keys("k", 1, 8).Concat(Keys("s", 1, 8)).ToArray());
            s.Fans.Clear();
            s.Fans["punk"] = new SceneFans { Casual = 3000 };
            (s, _) = IdentityTests.Out(c, s, ReleaseKind.Album, "Loud One", Keys("k", 1, 8));
            s = Weeks(c, s, 8);
            Assert.That(c.IdentityWords(s), Is.Null, "known for what it makes now: nothing to say");

            // A sad record out this week: the band has moved on at once, the people who know it haven't yet.
            (s, _) = IdentityTests.Out(c, s, ReleaseKind.Album, "Sad Two", Keys("s", 1, 8));
            var view = c.IdentityOf(s);
            Assert.That(view.Gap, Is.GreaterThan(c.Tuning.Album.Words.KnownForOldGap));
            var line = c.IdentityWords(s);
            TestContext.Out.WriteLine(line);
            Assert.That(line, Does.Contain(s.Identity.Eras[0].Name), "people still know the band for its first era");
            Assert.That(line, Does.Not.Match(@"\d"));
        }
    }
}
