using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>S2: released songs at gigs (specs/S2-singles.md "Gigs", "Live play"; T31) and popularity for every song (T32).</summary>
    public class LiveReleaseTests
    {
        private static RawSlotResult Take(string key, double percent = 0.93, bool fc = false) =>
            new RawSlotResult { SongKey = key, BestHumanPercent = percent, BestHumanFullCombo = fc };

        /// <summary>Only live play can reach new people: no word of mouth, sparks or radio.</summary>
        private static Career Quiet(Action<Tuning> tweak = null)
        {
            var t = new Tuning();
            t.Release.Wom = 0;
            t.Release.SparkBase = 0;
            t.Release.RadioAddPitched = 0;
            tweak?.Invoke(t);
            return TestWorld.Career(t);
        }

        private static CareerState Band(Career c, string scene = "punk", int fans = 0)
        {
            var s = TestWorld.NewBand(c, 42, TestWorld.Loud, TestWorld.Quiet, TestWorld.Hook, TestWorld.Twisty, TestWorld.Middle);
            s = c.RecordRehearsal(s, s.Repertoire.Keys.Select(k => Take(k, 1.0, true))).State;
            s.Funds = 5000;
            if (fans > 0) s.Fans[scene] = new SceneFans { Established = fans }; // FANS T90: established fans follow releases at the base rate
            return s;
        }

        /// <summary>Records a single (and B-side), puts it out two weeks later and Continues until it is out.</summary>
        private static (CareerState s, Recording a, Recording b) Released(Career c, CareerState s, string aSide, string bSide = null)
        {
            var rec = c.RecordSingle(s, aSide, bSide);
            s = rec.State;
            var a = rec.Value.Recordings[0];
            var b = bSide != null ? rec.Value.Recordings[1] : null;
            s = c.ScheduleSingle(s, a.Id, b?.Id, c.EarliestRelease(s, a.Id, b?.Id)).State;
            while (!s.Recordings.Single(r => r.Id == a.Id).IsOut(s.Today)) s = c.Continue(s).State;
            return (s, a, b);
        }

        private static CareerState Days(Career c, CareerState s, int days)
        {
            for (int i = 0; i < days; i++) s = c.Continue(s).State;
            return s;
        }

        private static CareerState ToGigDay(Career c, CareerState s, string venue)
        {
            var o = c.RequestBooking(s, venue, c.BookingDates(s, venue).First());
            Assert.That(o.Value.Accepted, Is.True, venue + " should accept");
            s = o.State;
            for (int i = 0; i < 60 && c.GigToday(s) == null; i++) s = c.Continue(s).State;
            Assert.That(c.GigToday(s), Is.Not.Null);
            return s;
        }

        private static Outcome<GigResult> Play(Career c, CareerState s, params RawSlotResult[] results)
        {
            var plan = new GigPlan { BookingId = c.GigToday(s).Id };
            plan.Slots.AddRange(results.Select(r => new SlotPlan { SongKey = r.SongKey, Mode = SlotMode.Play }));
            return c.PlayGig(s, plan, results, false);
        }

        private static Recording Rec(CareerState s, int id) => s.Recordings.Single(r => r.Id == id);

        private static double Contacts(GigResult r, string song) => r.LivePlay.Where(x => x.SongKey == song).Sum(x => x.Contacts);

        // ---- live play as exposure ----

        [Test]
        public void PlayingAReleasedSongLiveBringsNewListenersAndMoreWhenItGoesDownWell()
        {
            var c = Quiet();
            var (s, a, b) = Released(c, Band(c), "loud", "quiet");
            Assert.That(Rec(s, a.Id).Scenes.Values.Sum(x => x.PublicAware), Is.Zero, "nobody could hear it before the gig");

            s = ToGigDay(c, s, "punk-pub");
            var o = Play(c, s, Take("loud", 1.0, true), Take("quiet", 0.85));
            var loud = o.Value.Slots.Single(x => x.SongKey == "loud").Reaction.Reaction;
            var quiet = o.Value.Slots.Single(x => x.SongKey == "quiet").Reaction.Reaction;
            Assert.That(loud, Is.GreaterThan(quiet));
            Assert.That(Contacts(o.Value, "loud"), Is.GreaterThan(Contacts(o.Value, "quiet")), "a song that went down well sends more people to the record");
            Assert.That(Contacts(o.Value, "loud"), Is.GreaterThan(1));
            Assert.That(o.Value.LivePlay.All(x => x.SceneId != null), "friends never count");
            Assert.That(Rec(o.State, a.Id).In("punk").Pending, Is.EqualTo(Contacts(o.Value, "loud")).Within(1e-9));
            Assert.That(o.Value.Breakdown.Find("Live play (released songs)"), Is.Not.Null);

            s = Days(c, o.State, 8);
            Assert.That(Rec(s, a.Id).Scenes["punk"].PublicAware, Is.GreaterThan(0), "the people who looked it up are new listeners");
        }

        [Test]
        public void ReturningToTheSameVenueBringsFewerNewListenersEachTime()
        {
            // A small catchment makes the repeat crowd show within a few gigs.
            var c = Quiet(t => t.Resolution.CatchmentFactor = 1.5);
            var (s, _, _) = Released(c, Band(c), "loud");
            // A warm-up gig elsewhere with the same set, so the band's identity and buzz are settled before the count.
            s = ToGigDay(c, s, "pop-bar");
            s = Days(c, Play(c, s, Take("loud", 1.0, true)).State, 30);
            var newToIt = new List<double>();
            var contacts = new List<double>();
            for (int i = 0; i < 4; i++)
            {
                s = ToGigDay(c, s, "punk-pub");
                var o = Play(c, s, Take("loud", 1.0, true));
                newToIt.Add(o.Value.LivePlay.Sum(x => x.NewToIt));
                contacts.Add(Contacts(o.Value, "loud"));
                s = Days(c, o.State, 30);
            }

            // The regulars turn over slowly, so after a few visits the count levels off rather than falling forever (T52's
            // Friday releases moved these gigs by a few days and showed the plateau): every return brings fewer than the first.
            for (int i = 1; i < newToIt.Count; i++)
                Assert.That(newToIt[i], Is.LessThan(newToIt[0] * 0.8), "gig " + (i + 1) + ": " + string.Join(", ", newToIt) + " / contacts " + string.Join(", ", contacts));
            Assert.That(contacts.Skip(1).Average(), Is.LessThan(contacts.First() * 0.8), string.Join(", ", contacts));
        }

        // ---- locals know released songs ----

        [Test]
        public void ACrowdThatKnowsAReleasedSongTakesItBetterThanTheSameSongUnreleased()
        {
            var c = Quiet();
            var (s, a, _) = Released(c, Band(c), "loud");
            s = ToGigDay(c, s, "punk-pub");

            var known = s.Clone();
            Rec(known, a.Id).In("punk").PublicAware = 150000; // × London share 0.15 = more than the city's 20000: everyone knows it
            var unreleased = s.Clone();
            Rec(unreleased, a.Id).ReleasedOn = null;
            Rec(unreleased, a.Id).FirstReleaseId = null;

            var withRecord = Play(c, known, Take("loud", 0.93)).Value.Slots[0].Reaction;
            var without = Play(c, unreleased, Take("loud", 0.93)).Value.Slots[0].Reaction;
            double Local(SongReaction r) => r.Segments.Single(x => x.Segment.Group == CrowdGroup.Local && x.Segment.SceneId == "punk").Total;
            Assert.That(Local(withRecord), Is.GreaterThan(Local(without) + 0.03), "recognition shrinks the new-material cost and liking adds familiarity");
            Assert.That(withRecord.Reaction, Is.GreaterThan(without.Reaction));
        }

        [Test]
        public void OnlyTheLondonShareOfReleaseFansComesToGigs()
        {
            var c = TestWorld.Career();
            var (s, a, _) = Released(c, Band(c, fans: 150), "loud");
            s = c.Promote(s, a.Id, PromotionKind.CampaignBig).State;
            s = Days(c, s, 7 * 20);
            var f = s.Fans["punk"];
            Assert.That(f.ElsewhereCasual, Is.GreaterThan(0), "the release won fans elsewhere");

            var venue = c.World.City.Venue("big-hall");
            int Demand(CareerState x) => Attendance.Compute(c.World, x, venue, x.Today.AddDays(30), true).Demand;
            var noElsewhere = s.Clone();
            noElsewhere.Fans["punk"].ElsewhereCasual = 0;
            noElsewhere.Fans["punk"].ElsewhereDevoted = 0;
            var allLondon = s.Clone();
            allLondon.Fans["punk"].Casual += f.ElsewhereCasual;
            allLondon.Fans["punk"].ElsewhereCasual = 0;

            Assert.That(Demand(s), Is.EqualTo(Demand(noElsewhere)), "fans elsewhere never come to London gigs");
            Assert.That(Demand(allLondon), Is.GreaterThan(Demand(s)), "the same fans in London would");
        }

        // ---- words ----

        [Test]
        public void TheFirstSungBackGigIsAMilestoneOnce()
        {
            var c = Quiet();
            var (s, a, _) = Released(c, Band(c, fans: 600), "loud");
            s = Days(c, s, 21); // the fans hear it through the following
            s = ToGigDay(c, s, "punk-pub");
            var first = Play(c, s, Take("loud", 1.0, true));
            Assert.That(first.Value.SungBackSong, Is.EqualTo("loud"), first.Value.Breakdown.Find("Released songs")?.ToString());
            bool IsSungBack(Message m) => m.Kind == "milestone" && LiveReleaseWordTemplates.SungBackTitle.Contains(m.Title);
            Assert.That(first.State.Inbox.Count(IsSungBack), Is.EqualTo(1));
            var report = first.State.Inbox.Last(m => m.Kind == "gig").Body;
            Assert.That(LiveReleaseWordTemplates.SungBackLine.Any(l => report.Contains(l.Replace("{song}", "Loud"))), report);

            s = ToGigDay(c, Days(c, first.State, 10), "punk-pub");
            var second = Play(c, s, Take("loud", 1.0, true));
            Assert.That(second.Value.SungBackSong, Is.Null);
            Assert.That(second.State.Inbox.Count(IsSungBack), Is.EqualTo(1), "a milestone happens once");
        }

        [Test]
        public void ASingleThatCaughtOnGetsALineAtItsFirstLivePlay()
        {
            string Report(LiveReleaseTuning t)
            {
                var c = Quiet(x =>
                {
                    x.LiveRelease.CaughtOnPopularity = t.CaughtOnPopularity;
                });
                var (s, _, _) = Released(c, Band(c, fans: 300), "loud");
                s = Days(c, s, 14);
                s = ToGigDay(c, s, "punk-pub");
                var o = Play(c, s, Take("loud", 0.93), Take("hook", 0.93));
                Assert.That(o.Value.CaughtOnDebuts, t.CaughtOnPopularity <= 0 ? Is.EqualTo(new[] { "loud" }) : Is.Empty);
                return o.State.Inbox.Last(m => m.Kind == "gig").Body;
            }

            bool HasLine(string body) => LiveReleaseWordTemplates.FirstPlayCaughtOnLine.Any(l => body.Contains(l.Replace("{song}", "Loud")));
            Assert.That(HasLine(Report(new LiveReleaseTuning { CaughtOnPopularity = 0 })), Is.True);
            Assert.That(HasLine(Report(new LiveReleaseTuning { CaughtOnPopularity = 101 })), Is.False);
        }

        // ---- popularity for every song ----

        [Test]
        public void EverySongHasAPopularityFromThePeopleWhoCare()
        {
            var c = Quiet();
            var s = Band(c, fans: 300);
            Assert.That(c.Popularity(s, "hook"), Is.Zero, "nobody knows it yet");

            for (int i = 0; i < 3; i++)
            {
                s = ToGigDay(c, s, "punk-pub");
                s = Play(c, s, Take("loud", 1.0, true), Take("hook", 0.93)).State;
            }

            double live = c.Popularity(s, "loud");
            Assert.That(live, Is.GreaterThan(0), "fans who know it and like it live");
            Assert.That(c.Popularity(s, "twisty"), Is.Zero, "never played, never released");

            var (r, a, _) = Released(c, s, "loud");
            r = Days(c, r, 28);
            Assert.That(Rec(r, a.Id).Popularity, Is.GreaterThan(0));
            Assert.That(c.Popularity(r, "loud"), Is.EqualTo(Rec(r, a.Id).Popularity), "released: the recording's figure (it includes the live side)");
        }

        [Test]
        public void WithNothingReleasedGigsHaveNoReleaseTerms()
        {
            var c = TestWorld.Career();
            var s = ToGigDay(c, Band(c, fans: 100), "punk-pub");
            var o = Play(c, s, Take("loud"), Take("hook"));
            Assert.That(o.Value.LivePlay, Is.Empty);
            Assert.That(o.Value.SungBackSong, Is.Null);
            Assert.That(o.Value.CaughtOnDebuts, Is.Empty);
            Assert.That(o.Value.Breakdown.Find("Released songs"), Is.Null);
        }
    }
}
