using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class GigResolutionTests
    {
        private Career _career;

        [SetUp]
        public void Setup() => _career = TestWorld.Career();

        // ---- helpers: book a venue, Continue to the night, play every song for real ----

        private static RawSlotResult Played(string key, double percent = 0.93, bool fc = false) =>
            new RawSlotResult { SongKey = key, BestHumanPercent = percent, BestHumanFullCombo = fc };

        private static RawSlotResult Rough(string key) =>
            new RawSlotResult { SongKey = key, RealFail = true, BestHumanPercent = 0.55 };

        private CareerState ToGigDay(CareerState s, string venue, bool latest = false)
        {
            var dates = _career.BookingDates(s, venue);
            var o = _career.RequestBooking(s, venue, latest ? dates.Last() : dates.First());
            Assert.That(o.Value.Accepted, Is.True, venue + " should accept");
            s = o.State;
            for (int i = 0; i < 60 && _career.GigToday(s) == null; i++) s = _career.Continue(s).State;
            Assert.That(_career.GigToday(s), Is.Not.Null);
            return s;
        }

        private Outcome<GigResult> Play(CareerState s, IEnumerable<RawSlotResult> results, bool cutShort = false)
        {
            var list = results.ToList();
            var plan = new GigPlan { BookingId = _career.GigToday(s).Id };
            plan.Slots.AddRange(list.Select(r => new SlotPlan { SongKey = r.SongKey, Mode = SlotMode.Play }));
            return _career.PlayGig(s, plan, list, cutShort);
        }

        private static CareerState WithFans(CareerState s, string scene, int devoted, int casual)
        {
            s = s.Clone();
            s.Fans[scene] = new SceneFans { Devoted = devoted, Casual = casual };
            return s;
        }

        // ---- money ----

        [Test]
        public void AGoodGigPaysTheFeeMinusCosts()
        {
            var s = ToGigDay(TestWorld.NewBand(_career), "punk-pub");
            var venue = _career.World.City.Venue("punk-pub");
            var o = Play(s, new[] { Played("loud"), Played("hook") });

            Assert.That(o.Value.GatePassed, Is.True);
            Assert.That(o.Value.Fee, Is.EqualTo(_career.World.Fee(venue)));
            Assert.That(o.Value.Costs, Is.EqualTo(_career.World.GigCost(venue)));
            Assert.That(o.State.Funds, Is.EqualTo(s.Funds + o.Value.Fee - o.Value.Costs));
            Assert.That(o.State.Bookings.Single().Status, Is.EqualTo(BookingStatus.Played));
            Assert.That(o.State.Gigs, Has.Count.EqualTo(1));
            Assert.That(o.State.LastGigDate, Is.EqualTo(s.Today));
            Assert.That(o.State.Inbox.Last().Kind, Is.EqualTo("gig"));
            Assert.That(s.Bookings.Single().Status, Is.EqualTo(BookingStatus.Booked), "the given state is untouched");
        }

        [Test]
        public void ACutShortGigLosesItsCosts()
        {
            var s = ToGigDay(TestWorld.NewBand(_career), "punk-pub");
            var quit = new RawSlotResult { SongKey = "hook", Started = false };
            var o = Play(s, new[] { Played("loud"), quit }, cutShort: true);

            Assert.That(o.Value.GatePassed, Is.False);
            Assert.That(o.Value.Fee, Is.Zero);
            Assert.That(o.State.Funds, Is.EqualTo(s.Funds - o.Value.Costs));
            Assert.That(o.Value.Slots[1].Performance.Outcome, Is.EqualTo(SlotOutcome.NotReached));
            Assert.That(o.State.Repertoire["loud"].DebutOn, Is.EqualTo(s.Today), "completed slots keep their debut");
            Assert.That(o.State.Repertoire["hook"].Debuted, Is.False);
        }

        [Test]
        public void AnAllSkippedGigEarnsNothing()
        {
            var s = ToGigDay(TestWorld.NewBand(_career), "punk-pub");
            var o = Play(s, new[] { new RawSlotResult { SongKey = "loud", Skipped = true } });
            Assert.That(o.Value.GatePassed, Is.False);
            Assert.That(o.State.Funds, Is.LessThan(s.Funds));
            Assert.That(o.State.Repertoire["loud"].Debuted, Is.False);
        }

        // ---- bad gigs ----

        [Test]
        public void ABadGigCostsBuzzCasualFansAndTheVenuesKeenness()
        {
            var s = ToGigDay(TestWorld.NewBand(_career), "folk-room");
            s = WithFans(s, "folk", 30, 120);
            s.Buzz = 0.4;
            // Loud and rough in a folk room.
            var o = Play(s, new[] { Rough("loud") });

            Assert.That(o.Value.BadGig, Is.True, "reaction " + o.Value.Reaction);
            Assert.That(o.Value.BuzzAfter, Is.LessThan(o.Value.BuzzBefore));
            var folk = o.Value.Fans.Single(f => f.SceneId == "folk");
            Assert.That(folk.DriftedAway, Is.GreaterThan(0));
            Assert.That(o.State.Fans["folk"].Casual, Is.LessThan(120));
            Assert.That(o.State.Fans["folk"].Devoted, Is.EqualTo(30), "devoted fans never leave over one gig");
            Assert.That(o.State.Venues["folk-room"].WaryUntil, Is.EqualTo(s.Today.AddDays(_career.Tuning.Resolution.BadGigVenueDays)));
        }

        // ---- fans ----

        [Test]
        public void CasualToDevotedIsATransfer()
        {
            var s = ToGigDay(TestWorld.NewBand(_career), "punk-pub");
            s = WithFans(s, "punk", 10, 200);
            var o = Play(s, new[] { Played("loud", 1.0, true) });
            var punk = o.Value.Fans.Single(f => f.SceneId == "punk");

            Assert.That(punk.Promoted, Is.GreaterThan(0));
            Assert.That(punk.DevotedAfter, Is.EqualTo(punk.DevotedBefore + punk.Promoted));
            Assert.That(punk.CasualAfter, Is.EqualTo(punk.CasualBefore + punk.NewCasual - punk.Promoted - punk.DriftedAway));
        }

        [Test]
        public void SceneDevotionMakesMoreCasualFansDevotedButConvertsNoMoreNewcomers()
        {
            (int newCasual, int promoted) Night(double devotion)
            {
                _career = TestWorld.Career();
                _career.World.Scene("punk").Devotion = devotion;
                var s = WithFans(ToGigDay(TestWorld.NewBand(_career), "punk-pub"), "punk", 10, 200);
                var punk = Play(s, new[] { Played("loud", 1.0, true) }).Value.Fans.Single(f => f.SceneId == "punk");
                return (punk.NewCasual, punk.Promoted);
            }

            var plain = Night(1.0);
            var devoted = Night(1.5);
            Assert.That(devoted.promoted, Is.GreaterThan(plain.promoted));
            Assert.That(devoted.newCasual, Is.EqualTo(plain.newCasual), "conversion of newcomers is not devotion");
        }

        [Test]
        public void GrowthStopsAsASceneFillsUp()
        {
            var empty = ToGigDay(TestWorld.NewBand(_career), "punk-pub");
            empty = WithFans(empty, "punk", 10, 200);
            var full = WithFans(empty, "punk", 10000, 9990); // 19,990 of 20,000

            int grew(CareerState st)
            {
                var o = Play(st, new[] { Played("loud", 1.0, true) });
                var p = o.Value.Fans.Single(f => f.SceneId == "punk");
                return p.NewCasual + p.Promoted;
            }

            Assert.That(grew(empty), Is.GreaterThan(0));
            Assert.That(grew(full), Is.Zero);
        }

        // ---- song reputation ----

        [Test]
        public void SongReputationExistsOnlyWhereTheSongWasHeard()
        {
            var s = ToGigDay(TestWorld.NewBand(_career), "punk-pub");
            s = WithFans(s, "punk", 20, 60);
            s = WithFans(s, "folk", 20, 60);
            var o = Play(s, new[] { Played("loud") });
            TestContext.WriteLine(o.Value.Crowd.Breakdown.ToString());

            var rep = o.State.Reputation["loud"];
            Assert.That(rep.TimesPlayedLive, Is.EqualTo(1));
            Assert.That(rep.Scenes.Keys, Does.Not.Contain("pop"), "the band has no pop fans, so no pop memory");
            Assert.That(rep.Scenes["punk"].Evidence, Is.EqualTo(1));
            if (rep.Scenes.TryGetValue("folk", out var folk))
                Assert.That(folk.Known, Is.LessThan(rep.Scenes["punk"].Known), "few folk fans come to a punk pub");
            Assert.That(rep.Scenes["punk"].Known, Is.GreaterThan(0));
            Assert.That(o.State.Reputation.ContainsKey("hook"), Is.False, "unplayed songs have no reputation");
        }

        [Test]
        public void ASongPlayedOftenToASceneThatDislikesItNeverBecomesBeloved()
        {
            var s = WithFans(TestWorld.NewBand(_career), "punk", 40, 120);
            for (int gig = 0; gig < 25; gig++)
            {
                s = ToGigDay(s, "punk-pub");
                s = Play(s, new[] { Played("quiet", 1.0, true), Played("loud", 1.0, true) }).State;
                s = WithFans(s, "punk", 40, 120); // hold the fan base still, isolate attachment
            }

            double quiet = s.Reputation["quiet"].Scenes["punk"].Attachment;
            double loud = s.Reputation["loud"].Scenes["punk"].Attachment;
            Assert.That(quiet, Is.LessThan(0.1), "played 25 times with full combos, still not loved");
            Assert.That(loud, Is.GreaterThan(quiet + 0.3));
        }

        [Test]
        public void ReturnVisitsFillAVenueUpToASellOut()
        {
            // Eight punk songs (unrated ones fall back to the punk genre average): a full, well-fitting set.
            var songs = new[] { TestWorld.Loud }
                .Concat(Enumerable.Range(1, 7).Select(i => TestWorld.Lib("punk" + i, "Band " + i, "Punk " + i, "punk", 190)))
                .ToArray();
            var s = TestWorld.NewBand(_career, 42, songs);
            var gigs = new List<GigRecord>();
            for (int gig = 0; gig < 40 && !s.FirstSellOutDone; gig++)
            {
                // A real band moves around: the pub, then the bigger club once it will have them.
                string venue = gig % 2 == 0 || !_career.RequestBooking(s, "mixed-club", _career.BookingDates(s, "mixed-club").Last()).Value.Accepted
                    ? "punk-pub" : "mixed-club";
                s = ToGigDay(s, venue, latest: true);
                var o = Play(s, songs.Select((x, i) => Played(x.Key, 0.9 + 0.01 * (i % 8))));
                s = o.State;
                gigs.Add(o.Value.Record);
            }

            TestContext.WriteLine(string.Join(", ", gigs.Select(g => g.Attendance)));
            Assert.That(s.FirstSellOutDone, Is.True, "a good punk band sells out its pub within 40 gigs");
            Assert.That(gigs.Count, Is.GreaterThan(3), "but not straight away");
            Assert.That(s.Inbox.Any(m => m.Kind == "milestone"), Is.True);
        }

        [Test]
        public void PlayingOnlyTheSamePubLevelsOff()
        {
            var songs = new[] { TestWorld.Loud }
                .Concat(Enumerable.Range(1, 7).Select(i => TestWorld.Lib("punk" + i, "Band " + i, "Punk " + i, "punk", 190)))
                .ToArray();
            var s = TestWorld.NewBand(_career, 42, songs);
            var newFans = new List<int>();
            for (int gig = 0; gig < 30; gig++)
            {
                s = ToGigDay(s, "punk-pub", latest: true);
                var o = Play(s, songs.Select(x => Played(x.Key, 0.93)));
                s = o.State;
                newFans.Add(o.Value.Fans.Sum(f => f.NewCasual));
            }

            TestContext.WriteLine(string.Join(", ", newFans));
            Assert.That(newFans.Skip(20).Sum(), Is.LessThan(0.8 * newFans.Take(10).Sum()),
                "the pub's regulars have all seen you: new fans dry up (the gigs-only ceiling)");
        }

        [Test]
        public void AShortSetConvertsLessThanAFullOne()
        {
            var songs = new[] { TestWorld.Loud }
                .Concat(Enumerable.Range(1, 9).Select(i => TestWorld.Lib("punk" + i, "Band " + i, "Punk " + i, "punk", 190)))
                .ToArray();
            int full = 0, shortSet = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var s = WithFans(TestWorld.NewBand(_career, seed, songs), "punk", 30, 120);
                s = ToGigDay(s, "punk-pub");
                full += Play(s, songs.Select(x => Played(x.Key, 0.95))).Value.Fans.Sum(f => f.NewCasual + f.Promoted);
                shortSet += Play(s, songs.Take(2).Select(x => Played(x.Key, 0.95))).Value.Fans.Sum(f => f.NewCasual + f.Promoted);
            }

            Assert.That(shortSet, Is.LessThan(full * 0.5), "two songs in a 30-minute slot is about a fifth of the booked time");
        }

        [Test]
        public void OneBadGigNeverDamagesTheLiveReputationButSeveralDo()
        {
            var s = WithFans(TestWorld.NewBand(_career), "folk", 30, 120);
            var outcomes = new List<bool>();
            for (int gig = 0; gig < 4; gig++)
            {
                s = ToGigDay(s, gig % 2 == 0 ? "folk-room" : "punk-pub");
                var o = Play(s, new[] { Rough("loud"), Rough("hook") });
                s = o.State;
                Assert.That(o.Value.BadGig, Is.True, "gig " + gig);
                outcomes.Add(o.Value.LiveRepDamaged);
            }

            Assert.That(outcomes[0], Is.False, "one bad gig");
            Assert.That(outcomes[1], Is.False, "two bad gigs");
            Assert.That(outcomes[2], Is.True, "three bad gigs in a row");
            Assert.That(s.Inbox.Count(m => m.Kind == "reputation"), Is.EqualTo(1), "one message, not one per gig");
        }

        [Test]
        public void AStandoutSongWinsMoreFansThanAnEvenSetWithTheSameAverage()
        {
            // Same average reaction; one has a peak. Compare via the breakdown's conversion reaction.
            var s = WithFans(TestWorld.NewBand(_career, 42, TestWorld.Loud, TestWorld.Middle, TestWorld.Quiet), "punk", 20, 100);
            s = ToGigDay(s, "punk-pub");
            var peaky = Play(s, new[] { Played("loud", 1.0, true), Played("middle", 0.82), Played("quiet", 0.82) });
            var punk = peaky.Value.Fans.Single(f => f.SceneId == "punk");
            double mean = peaky.Value.Slots.Average(x => x.Reaction.Segments.Where(g => g.Segment.SceneId == "punk" && g.Segment.Group == CrowdGroup.Casual).Select(g => g.Total).DefaultIfEmpty(0).Average());
            Assert.That(punk.CasualReaction, Is.GreaterThan(mean), "the standout lifts the reaction that converts people above the plain average");
        }

        // ---- breakdown and determinism ----

        [Test]
        public void EveryReportNumberIsInTheBreakdown()
        {
            var s = ToGigDay(TestWorld.NewBand(_career), "punk-pub");
            var o = Play(s, new[] { Played("loud"), Played("hook") });
            var bd = o.Value.Breakdown;

            Assert.That(bd.Find("Attendance").Value, Is.EqualTo(o.Value.Record.Attendance));
            Assert.That(bd.Find("Money").Find("fee").Value, Is.EqualTo(o.Value.Fee));
            Assert.That(bd.Find("Money").Find("gig costs").Value, Is.EqualTo(-o.Value.Costs));
            Assert.That(bd.Find("gig reaction").Value, Is.EqualTo(o.Value.Reaction));
            Assert.That(bd.Find("Buzz").Value, Is.EqualTo(o.Value.BuzzAfter - o.Value.BuzzBefore).Within(1e-9));
            Assert.That(bd.Find("Set").Parts, Has.Count.EqualTo(2));
            Assert.That(bd.Note, Does.Contain("seed"));
        }

        [Test]
        public void TheSameGigResolvesTheSameWay()
        {
            var s = ToGigDay(WithFans(TestWorld.NewBand(_career), "punk", 10, 50), "punk-pub");
            var a = Play(s, new[] { Played("loud"), Played("hook") });
            var b = Play(s, new[] { Played("loud"), Played("hook") });
            Assert.That(a.State.ToJson(), Is.EqualTo(b.State.ToJson()));
            Assert.That(a.Value.Breakdown.ToString(), Is.EqualTo(b.Value.Breakdown.ToString()));
        }

        [Test]
        public void SimulatedSlotsNeedAMasteredDebutedSong()
        {
            var s = ToGigDay(TestWorld.NewBand(_career), "punk-pub");
            var plan = new GigPlan { BookingId = _career.GigToday(s).Id };
            plan.Slots.Add(new SlotPlan { SongKey = "hook", Mode = SlotMode.Play });
            plan.Slots.Add(new SlotPlan { SongKey = "quiet", Mode = SlotMode.Play });
            plan.Slots.Add(new SlotPlan { SongKey = "loud", Mode = SlotMode.Sim });
            Assert.Throws<InvalidOperationException>(() => _career.PlayGig(s, plan, new[] { Played("hook"), Played("quiet") }, false));
        }

        [Test]
        public void AnEligibleSongCanBeSimulated()
        {
            var s = ToGigDay(TestWorld.NewBand(_career), "punk-pub");
            s = Play(s, new[] { Played("loud", 1.0, true) }).State; // FC = 100 points: mastered and debuted
            s = ToGigDay(s, "pop-bar");
            var plan = new GigPlan { BookingId = _career.GigToday(s).Id };
            plan.Slots.Add(new SlotPlan { SongKey = "hook", Mode = SlotMode.Play });
            plan.Slots.Add(new SlotPlan { SongKey = "quiet", Mode = SlotMode.Play });
            plan.Slots.Add(new SlotPlan { SongKey = "loud", Mode = SlotMode.Sim });
            var o = _career.PlayGig(s, plan, new[] { Played("hook"), Played("quiet") }, false);

            Assert.That(o.Value.Slots[2].Performance.Outcome, Is.EqualTo(SlotOutcome.Simulated));
            Assert.That(o.State.Repertoire["loud"].TimesSimulated, Is.EqualTo(1));
            Assert.That(o.State.Reputation["loud"].TimesSimulated, Is.EqualTo(1));
            Assert.That(o.Value.GatePassed, Is.True);
        }

        [Test]
        public void AtLeastTwoSongsMustBePlayedForReal()
        {
            var s = ToGigDay(TestWorld.NewBand(_career), "punk-pub");
            s = Play(s, new[] { Played("loud", 1.0, true), Played("hook", 1.0, true) }).State; // both mastered and debuted
            s = ToGigDay(s, "pop-bar");
            var plan = new GigPlan { BookingId = _career.GigToday(s).Id };
            plan.Slots.Add(new SlotPlan { SongKey = "quiet", Mode = SlotMode.Play });
            plan.Slots.Add(new SlotPlan { SongKey = "loud", Mode = SlotMode.Sim });
            plan.Slots.Add(new SlotPlan { SongKey = "hook", Mode = SlotMode.Sim });
            Assert.Throws<ArgumentException>(() => _career.PlayGig(s, plan, new[] { Played("quiet") }, false));
        }

        [Test]
        public void TheGigMustBeToday()
        {
            var s = TestWorld.NewBand(_career);
            var o = _career.RequestBooking(s, "punk-pub", _career.BookingDates(s, "punk-pub").First());
            var plan = new GigPlan { BookingId = o.Value.Booking.Id };
            plan.Slots.Add(new SlotPlan { SongKey = "loud", Mode = SlotMode.Play });
            Assert.Throws<InvalidOperationException>(() => _career.PlayGig(o.State, plan, new[] { Played("loud") }, false));
        }
    }
}
