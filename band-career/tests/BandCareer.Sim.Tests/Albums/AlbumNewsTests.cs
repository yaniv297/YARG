using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;
using static BandCareer.Sim.Tests.AlbumWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// S3 T47: album words and the inbox (specs/S3-albums.md "Words and inbox"). A release-week report per record, then
    /// messages only for events: reviews (bundled per week), the first champion, a surprise favourite, listeners past set
    /// points, an advance single catching on, a new era, a retrospective article, fans drifting and coming back.
    /// </summary>
    public class AlbumNewsTests
    {
        private static readonly string[] AlbumKinds = { "album", "press", "milestone", "fans-lapsed", "fans-returned" };

        private static string[] Keys(string prefix, int from, int to) => Enumerable.Range(from, to - from + 1).Select(i => prefix + i).ToArray();

        private static Career NewCareer(Action<Tuning> tweak = null, bool press = true)
        {
            var t = new Tuning();
            tweak?.Invoke(t);
            return new Career(Build(t, press ? Publications() : null));
        }

        private static void NoLuck(Tuning t)
        {
            t.Release.SparkBase = 0;
            t.Release.RadioAddPitched = 0;
            t.Release.RadioUnpitchedFactor = 0;
        }

        private static List<Message> News(CareerState s) => s.Inbox.Where(m => AlbumKinds.Contains(m.Kind)).ToList();

        private static CareerState Weeks(Career c, CareerState s, int weeks, List<ListeningEvent> events = null)
        {
            for (int i = 0; i < weeks; i++)
            {
                var o = c.Continue(s);
                events?.AddRange(o.Value.Events);
                s = o.State;
            }

            return s;
        }

        private static (CareerState s, int id) Finalise(Career c, CareerState s, string title, string[] keys, int extraDays = 0)
        {
            var start = c.StartProject(s, title, ReleaseKind.Album);
            s = Record(c, start.State, start.Value.Id, keys);
            foreach (var k in keys) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var day = Project(s, start.Value.Id).LastSessionOn.Value.AddDays(c.Tuning.Release.MinDaysToRelease + extraDays);
            var fin = c.FinalizeProject(s, start.Value.Id, day);
            return (fin.State, fin.Value.Id);
        }

        private static CareerState Known(Career c, ulong seed, int fansPerScene, params string[] keys)
        {
            var s = Band(c, keys);
            s.Seed = seed;
            s.Fans.Clear();
            foreach (var sc in c.World.Scenes) s.Fans[sc.Id] = new SceneFans { Casual = fansPerScene };
            return s;
        }

        private static Release Rel(CareerState s, int id) => s.Releases.Single(r => r.Id == id);

        // ---- only events reach the inbox ----

        [Test]
        public void TheReleaseWeekIsOneReportWithItsReviewsAndOnlyEventsFollow()
        {
            var c = NewCareer();
            var keys = Keys("k", 1, 8);
            var (s, id) = Finalise(c, Known(c, 3, 30000, keys), "Loud One", keys);
            int quietWeeks = 0;
            for (int w = 0; w < 30; w++)
            {
                int before = News(s).Count;
                var o = c.Continue(s);
                s = o.State;
                var posted = News(s).Skip(before).Where(m => m.Kind != "milestone").ToList(); // a new fan status is told whenever it comes
                if (o.Value.Events.Count == 0)
                {
                    Assert.That(posted, Is.Empty, "a week with nothing happening posts nothing");
                    quietWeeks++;
                }

                Assert.That(posted.Count, Is.LessThanOrEqualTo(o.Value.Events.Count), "never more messages than events");
                Assert.That(posted.Count(m => m.Kind == "press"), Is.LessThanOrEqualTo(posted.Select(m => m.ReleaseId).Distinct().Count()),
                    "reviews come bundled: one message a week per record");
            }

            var reports = News(s).Where(m => m.Kind == "album" && m.ReleaseId == id && m.Date == FirstMonday(Rel(s, id))).ToList();
            Assert.That(reports, Has.Count.EqualTo(1), "one release-week report");
            var report = reports[0];
            Assert.That(report.Title + report.Body, Does.Contain("Loud One"));
            var firstWeek = c.Reviews(s, id).Reviews.Where(r => r.Date == report.Date).ToList();
            Assert.That(firstWeek, Is.Not.Empty, "a known band gets reviewed on release");
            // The report quotes at most two of the week's reviews (the warmest, and the coolest when they differ); the rest
            // are counted, and all are on the record's page (12-21: fifteen quotes in a row were a wall of text).
            int quoted = firstWeek.Count(r => report.Body.Contains(r.Line));
            Assert.That(quoted, Is.EqualTo(Math.Min(2, firstWeek.Count)), "the report quotes one or two reviews");
            Assert.That(report.Body, Does.Contain(firstWeek.OrderByDescending(r => r.Verdict).First().Line), "the warmest is quoted");

            Assert.That(News(s).Count(m => m.Kind == "press" && m.Date == report.Date && m.ReleaseId == id), Is.Zero,
                "release-week reviews are in the report, not a message of their own");
            Assert.That(quietWeeks, Is.GreaterThan(0));
        }

        private static GameDate FirstMonday(Release rel) => rel.Date.OnOrAfter(DayOfWeek.Monday);

        [Test]
        public void LaterReviewsArriveBundledOneMessageAWeek()
        {
            // Nobody knows the band: a record that finds a few listeners anyway is growing, and the zines may come to it late.
            var c = NewCareer(t => t.Album.Press.LateFactor = 1);
            int bundles = 0;
            for (ulong seed = 1; seed <= 12 && bundles == 0; seed++)
            {
                var keys = Keys("k", 1, 8);
                var (s, id) = Finalise(c, Known(c, seed, 0, keys), "Loud One", keys);
                s = Weeks(c, s, 14);
                var late = c.Reviews(s, id).Reviews.Where(r => r.Late).GroupBy(r => r.Date).ToList();
                foreach (var week in late)
                {
                    var msgs = News(s).Where(m => m.Kind == "press" && m.Date == week.Key && m.ReleaseId == id).ToList();
                    Assert.That(msgs, Has.Count.EqualTo(1), "one message for the week's reviews");
                    foreach (var r in week) Assert.That(msgs[0].Body, Does.Contain(r.Name).And.Contain(r.Line));
                    bundles++;
                }
            }

            Assert.That(bundles, Is.GreaterThan(0), "a growing record picked up a late review somewhere");
        }

        [Test]
        public void TheFirstChampionIsAMilestone()
        {
            var c = NewCareer();
            int found = 0;
            for (ulong seed = 1; seed <= 20 && found == 0; seed++)
            {
                var keys = Keys("k", 1, 16);
                var s = Known(c, seed, 300, keys);
                var events = new List<ListeningEvent>();
                int first;
                (s, first) = Finalise(c, s, "Loud One", Keys("k", 1, 8));
                s = Weeks(c, s, 8, events);
                var champ = events.FirstOrDefault(e => e.Kind == ListeningEventKind.Championed);
                if (champ == null) continue;
                found++;
                var pub = c.World.Publication(champ.PublicationId);
                var milestones = s.Inbox.Where(m => m.Kind == "milestone" && m.ReleaseId == first).ToList();
                Assert.That(milestones, Has.Count.EqualTo(1));
                Assert.That(milestones[0].Title + milestones[0].Body, Does.Contain(pub.Name));

                int second;
                (s, second) = Finalise(c, s, "Loud Two", Keys("k", 9, 16));
                s = Weeks(c, s, 8);
                Assert.That(s.Inbox.Count(m => m.Kind == "milestone" && m.ReleaseId.HasValue), Is.EqualTo(1), "championed first only once a career");
            }

            Assert.That(found, Is.GreaterThan(0), "a zine got behind a small band somewhere");
        }

        [Test]
        public void ASurpriseFavouriteGetsItsOwnMessage()
        {
            var c = NewCareer(t =>
            {
                NoLuck(t);
                t.Release.ResonanceSpread = 0.2;
            }, press: false);
            var order = Keys("m", 1, 8).Concat(new[] { "k1" }).ToArray();
            var s = Band(c, order);
            s.Fans["punk"] = new SceneFans { Casual = 5000 };
            var start = c.StartProject(s, "Debut", ReleaseKind.Album);
            s = Record(c, start.State, start.Value.Id, order);
            foreach (var k in order) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var friday = Project(s, start.Value.Id).LastSessionOn.Value.AddDays(14).OnOrAfter(DayOfWeek.Friday);
            s = c.ScheduleSingle(s, RecId(s, "m1"), null, friday).State;
            s = c.ScheduleSingle(s, RecId(s, "m2"), null, friday.AddDays(28)).State;
            var fin = c.FinalizeProject(s, start.Value.Id, friday.AddDays(56));
            s = Weeks(c, fin.State, 60);

            var album = Rel(s, fin.Value.Id).Album;
            Assert.That(album.SurpriseFavourite, Is.EqualTo(RecId(s, "k1")));
            var msg = s.Inbox.Single(m => m.Kind == "album" && m.RecordingId == RecId(s, "k1"));
            Assert.That(msg.ReleaseId, Is.EqualTo(fin.Value.Id), "it opens the album page");
            Assert.That(msg.Date, Is.EqualTo(album.SurpriseOn));
            Assert.That(msg.Title + msg.Body, Does.Contain(Title("k1")));
            // Not every wording names the record (it opens the album page); T142 moved this one to a wording that doesn't.
            Assert.That(msg.Body, Does.Contain(Title("m1")).Or.Contain(Title("m2")), "says which single it outdid");
        }

        [Test]
        public void AlbumListenersPassingSetPointsAreNewsOnceEach()
        {
            // The same career twice: the words don't change the history, so set points can be put where this record goes.
            var keys = Keys("k", 1, 8);
            List<int> Listens(Career cc, out CareerState end, out int rid)
            {
                var band = Band(cc, keys);
                band.Seed = 4;
                band.Fans.Clear();
                band.Fans["punk"] = new SceneFans { Casual = 1500 };
                var (s, id) = Finalise(cc, band, "Loud One", keys);
                end = Weeks(cc, s, 40);
                rid = id;
                return Rel(end, id).Album.WeeklyListens;
            }

            var plain = Listens(NewCareer(NoLuck), out _, out _);
            int peakWeek = plain.IndexOf(plain.Max());
            Assert.That(peakWeek, Is.GreaterThan(0), "word of mouth grows the record after its first week");
            int rise = (plain[0] + plain.Max()) / 2;
            int lastAbove = plain.FindLastIndex(x => x >= rise * 9 / 10);
            int fall = plain.Skip(peakWeek).Min() < plain.Max() * 6 / 10 ? plain.Max() * 7 / 10 : -1;

            var c = NewCareer(t =>
            {
                NoLuck(t);
                t.Album.Words.SetPoints = fall > 0 ? new[] { rise, fall }.OrderBy(x => x).Distinct().ToArray() : new[] { rise };
            });
            var again = Listens(c, out var state, out var album);
            Assert.That(again, Is.EqualTo(plain), "words never change what happened");
            var msgs = state.Inbox.Where(m => m.Kind == "album" && m.ReleaseId == album && m.RecordingId == null).ToList();
            int risingWeek = plain.FindIndex(x => x >= rise);
            Assert.That(msgs.Count(m => m.Date == FirstMonday(Rel(state, album)).AddDays(7 * risingWeek)), Is.EqualTo(1), "rising past it is news");
            TestContext.Out.WriteLine("listens: " + string.Join(" ", plain) + $"; rise {rise}, fall {fall}; messages: " + string.Join(" | ", msgs.Select(m => m.Title)));
            Assert.That(msgs.Count, Is.LessThanOrEqualTo(4), "report, rising past each point once and settling below the top one once");
            Assert.That(lastAbove, Is.GreaterThanOrEqualTo(risingWeek));
        }

        [Test]
        public void AnAdvanceSingleCatchingOnBeforeTheAlbumIsNews()
        {
            var c = NewCareer(t =>
            {
                NoLuck(t);
                t.Album.Words.AdvancePopularity = 1;
            }, press: false);
            var keys = Keys("k", 1, 8);
            var s = Band(c, keys.Concat(new[] { "k9" }).ToArray());
            s.Fans["punk"] = new SceneFans { Casual = 3000 };
            var start = c.StartProject(s, "Debut", ReleaseKind.Album);
            s = Record(c, start.State, start.Value.Id, keys);
            foreach (var k in keys) s = c.AddTrack(s, start.Value.Id, RecId(s, k)).State;
            var friday = Project(s, start.Value.Id).LastSessionOn.Value.AddDays(14).OnOrAfter(DayOfWeek.Friday);
            s = c.ScheduleSingle(s, RecId(s, "k1"), null, friday).State;
            // A plain single from outside the project catches on too: that's S2 news, not this.
            var other = c.RecordSingle(s, "k9");
            s = other.State;
            s = c.ScheduleSingle(s, other.Value.Recordings[0].Id, null, c.EarliestRelease(s, other.Value.Recordings[0].Id)).State;
            var fin = c.FinalizeProject(s, start.Value.Id, friday.AddDays(56));
            s = Weeks(c, fin.State, 6);

            var msg = s.Inbox.Where(m => m.Kind == "album" && m.RecordingId == RecId(s, "k1")).ToList();
            Assert.That(msg, Has.Count.EqualTo(1), "once");
            Assert.That(msg[0].Date, Is.LessThan(Rel(s, fin.Value.Id).Date), "before the album is out");
            Assert.That(msg[0].Title + msg[0].Body, Does.Contain(Title("k1")));
            Assert.That(msg[0].Body, Does.Contain("Debut"));
            Assert.That(msg[0].ReleaseId, Is.EqualTo(fin.Value.Id));
            Assert.That(s.Inbox.Any(m => m.Kind == "album" && m.RecordingId == RecId(s, "k9")), Is.False);
        }

        [Test]
        public void ANewEraIsNews()
        {
            var c = NewCareer(NoLuck, press: false);
            var s = Band(c, Keys("k", 1, 8).Concat(Keys("m", 1, 8)).Concat(Keys("l", 1, 8)).ToArray());
            (s, _) = IdentityTests.Out(c, s, ReleaseKind.Album, "Loud One", Keys("k", 1, 8));
            int m1, m2;
            (s, m1) = IdentityTests.Out(c, s, ReleaseKind.Album, "Middle One", Keys("m", 1, 8));
            Assert.That(s.Inbox.Any(m => m.Kind == "album" && m.Body.Contains("Middle One years")), Is.False, "not an era yet");
            (s, m2) = IdentityTests.Out(c, s, ReleaseKind.Album, "Middle Two", Keys("l", 1, 8));
            Assert.That(s.Identity.Eras, Has.Count.EqualTo(2));

            var era = s.Identity.Eras[1];
            Assert.That(era.RecognisedOn, Is.EqualTo(s.Today), "recognised in hindsight, when the second record held the change");
            Assert.That(era.RecognisedOn.Value, Is.GreaterThanOrEqualTo(Rel(s, m2).Date));
            var msg = s.Inbox.Single(m => m.Kind == "album" && m.Date == era.RecognisedOn && m.ReleaseId == m1);
            Assert.That(msg.Title + msg.Body, Does.Contain(era.Name));
            Assert.That(msg.Body, Does.Contain(s.Identity.Eras[0].Name), "says what it moved on from");
            Assert.That(s.Identity.Eras[0].RecognisedOn, Is.Null, "the first era was never a change");
        }

        [Test]
        public void ARetrospectiveArticleIsNewsAndAnAnniversaryAloneIsNot()
        {
            var c = NewCareer();
            var keys = Keys("k", 1, 8);
            var (s, id) = Finalise(c, Known(c, 3, 300, keys), "Loud One", keys);
            s = Weeks(c, s, 6);

            CareerState ThreeYearsOn(double reception, double still, double attachment)
            {
                var x = s.Clone();
                var rel = Rel(x, id);
                rel.Standing = new AlbumStanding { Reception = reception, Baseline = 400 };
                rel.Album.Scenes.Clear();
                rel.Album.Scenes["punk"] = new AlbumAudience { FansHeard = 400, PublicHeard = 2000, Committed = still * 0.2, Core = still * 0.8, CommittedEver = 1000 };
                foreach (var key in keys)
                {
                    var rep = x.ReputationOf(key);
                    rep.Scenes.Clear();
                    rep.Scenes["punk"] = new SceneSongMemory { Known = 100, Attachment = attachment };
                }

                // The Sunday before the three-year checkpoint.
                x.Today = rel.Date.AddDays(3 * 364).OnOrAfter(DayOfWeek.Monday).AddDays(-1);
                return c.Continue(x).State;
            }

            var risen = ThreeYearsOn(0.3, 250, 0.8);
            var r = Rel(risen, id).Standing.Reassessments.Single();
            Assert.That(r.Story, Is.EqualTo(ReassessmentStory.Rose));
            var article = risen.Inbox.Single(m => m.Kind == "press" && m.Date == r.Date);
            Assert.That(article.ReleaseId, Is.EqualTo(id));
            Assert.That(article.Title + article.Body, Does.Contain(c.World.Publication(r.PublicationId).Name));
            Assert.That(article.Body, Does.Contain("Loud One"));
            Assert.That(article.Body, Does.Contain("three").IgnoreCase, "says how long on");

            var plain = ThreeYearsOn(c.ReassessPreview(s, id).Reconsideration, 50, c.Tuning.Album.Reassess.AttachmentMid);
            var p = Rel(plain, id).Standing.Reassessments.Single();
            if (p.Story == ReassessmentStory.None)
                Assert.That(plain.Inbox.Any(m => m.Kind == "press" && m.Date == p.Date), Is.False, "nothing written on a mere anniversary");
        }

        [Test]
        public void FansDriftingOverANewSoundAndComingBackAreNewsOncePerRelease()
        {
            var c = NewCareer(NoLuck, press: false);
            c.World.Scene("punk").ChangeTolerance = 0.4;
            var s = Band(c, Keys("k", 1, 6).Concat(new[] { "s1", "s2" }).ToArray());
            s.Fans.Clear();
            s.Fans["punk"] = new SceneFans { Casual = 2400, Devoted = 600 };
            (s, _) = IdentityTests.Out(c, s, ReleaseKind.EP, "Loud Tape", Keys("k", 1, 4));
            s = Weeks(c, s, 8);
            Assert.That(s.Inbox.Any(m => m.Kind == "fans-lapsed"), Is.False, "more of the same loses nobody");

            var rec = c.RecordSingle(s, "s1");
            s = rec.State;
            s = c.ScheduleSingle(s, rec.Value.Recordings[0].Id, null, c.EarliestRelease(s, rec.Value.Recordings[0].Id)).State;
            var events = new List<ListeningEvent>();
            s = Weeks(c, s, 10, events);
            Assert.That(events.Count(e => e.Kind == ListeningEventKind.FansLapsed), Is.GreaterThan(1), "they drift over several weeks");
            var drift = s.Inbox.Where(m => m.Kind == "fans-lapsed").ToList();
            Assert.That(drift, Has.Count.EqualTo(1), "one message for one change");
            Assert.That(drift[0].Body, Does.Contain("punk"));
            Assert.That(drift[0].Body, Does.Contain(Title("s1")), "names the release they didn't take to");

            var back = c.RecordSingle(s, "k5");
            s = back.State;
            s = c.ScheduleSingle(s, back.Value.Recordings[0].Id, null, c.EarliestRelease(s, back.Value.Recordings[0].Id)).State;
            events.Clear();
            s = Weeks(c, s, 10, events);
            Assert.That(events.Sum(e => e.Kind == ListeningEventKind.FansReturned ? e.Listens : 0), Is.GreaterThan(0));
            var returned = s.Inbox.Where(m => m.Kind == "fans-returned").ToList();
            Assert.That(returned, Has.Count.EqualTo(1));
            Assert.That(returned[0].Body, Does.Contain(Title("k5")));
        }

        [Test]
        public void TheDifficultFollowUpIsInTheReport()
        {
            // No word of mouth: the first record stops finding new listeners, so the share set below stays what the test set.
            var c = NewCareer(t => { NoLuck(t); t.Release.Wom = 0; }, press: false);
            var s = Band(c, Keys("k", 1, 8).Concat(Keys("s", 1, 8)).ToArray());
            s.Fans.Clear();
            s.Fans["punk"] = new SceneFans { Casual = 3000 };
            int first;
            (s, first) = IdentityTests.Out(c, s, ReleaseKind.Album, "Loud One", Keys("k", 1, 8));
            s = Weeks(c, s, 6);

            string Report(double loved)
            {
                var x = s.Clone();
                foreach (var a in x.Releases.Single(r => r.Id == first).Album.Scenes.Values) a.CommittedEver = loved * (a.FansHeard + a.PublicHeard);
                int second;
                (x, second) = IdentityTests.Out(c, x, ReleaseKind.Album, "Sad Two", Keys("s", 1, 8));
                return x.Inbox.Single(m => m.Kind == "album" && m.ReleaseId == second && m.RecordingId == null).Body;
            }

            Assert.That(Report(0.9), Does.Contain("Loud One"), "after a loved record, its fans hold the new one against it");
            Assert.That(Report(0.02), Does.Not.Contain("Loud One"));
        }
    }
}
