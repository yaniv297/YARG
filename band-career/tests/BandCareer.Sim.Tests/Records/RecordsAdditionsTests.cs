using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// T52: what the Records screens need from the Sim (DECISIONS "Recording screens answers (2026-12-15)",
    /// specs/S2-records-screens.md sections 6.2 and 7): studio days, Friday releases, moving and cancelling a release,
    /// the usual take, each song's sung-back history, popularity words and standing among fans, moments and message links.
    /// </summary>
    public class RecordsAdditionsTests
    {
        private static RawSlotResult Take(string key, double percent = 0.93, bool fc = false) =>
            new RawSlotResult { SongKey = key, BestHumanPercent = percent, BestHumanFullCombo = fc };

        private static Career NewCareer(Action<Tuning> tweak = null)
        {
            var t = new Tuning();
            tweak?.Invoke(t);
            return TestWorld.Career(t);
        }

        /// <summary>Only live play and the band's own fans reach people: no word of mouth, sparks or radio.</summary>
        private static Career Quiet(Action<Tuning> tweak = null) => NewCareer(t =>
        {
            t.Release.Wom = 0;
            t.Release.SparkBase = 0;
            t.Release.RadioAddPitched = 0;
            tweak?.Invoke(t);
        });

        /// <summary>A band whose songs are all mastered (from a few rehearsal plays), with money and fans in one scene.</summary>
        private static CareerState Band(Career c, ulong seed = 42, string scene = "punk", int fans = 1000, int funds = 5000)
        {
            var s = TestWorld.NewBand(c, seed, TestWorld.Loud, TestWorld.Quiet, TestWorld.Hook, TestWorld.Twisty, TestWorld.Middle);
            s = c.RecordRehearsal(s, s.Repertoire.Keys.Select(k => Take(k, 0.97)).Concat(s.Repertoire.Keys.Select(k => Take(k, 0.95)))
                .Concat(s.Repertoire.Keys.Select(k => Take(k, 0.96)))).State;
            Assert.That(s.Repertoire.Values.All(e => RepertoireRules.IsMastered(e, c.Tuning)), Is.True);
            s.Funds = funds;
            if (fans > 0) s.Fans[scene] = new SceneFans { Established = fans }; // FANS T90: established fans follow releases at the base rate
            return s;
        }

        private static Booking Gig(CareerState s, int inDays) =>
            new Booking { Id = s.TakeId(), VenueId = "punk-pub", Date = s.Today.AddDays(inDays), BookedOn = s.Today, Status = BookingStatus.Booked };

        /// <summary>Records a single and schedules it on the first allowed Friday.</summary>
        private static (CareerState s, Recording a, Recording b, Release rel) Scheduled(Career c, CareerState s, string aSide, string bSide = null)
        {
            var rec = c.RecordSingle(s, aSide, bSide);
            Assert.That(rec.Value.Recordings, Is.Not.Empty, rec.Value.Refusal);
            s = rec.State;
            var a = rec.Value.Recordings[0];
            var b = bSide != null ? rec.Value.Recordings[1] : null;
            var o = c.ScheduleSingle(s, a.Id, b?.Id, c.EarliestRelease(s, a.Id, b?.Id));
            return (o.State, a, b, o.Value);
        }

        private static (CareerState s, Recording a, Recording b) Released(Career c, CareerState s, string aSide, string bSide = null)
        {
            var (next, a, b, _) = Scheduled(c, s, aSide, bSide);
            while (!Rec(next, a.Id).IsOut(next.Today)) next = c.Continue(next).State;
            return (next, a, b);
        }

        private static CareerState Days(Career c, CareerState s, int days)
        {
            var end = s.Today.AddDays(days);
            while (s.Today < end) s = c.Continue(s).State;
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

        // ---- 1. studio days ----

        [Test]
        public void ASingleSessionTakesTodayAndTomorrowAndTheStateKeepsThem()
        {
            var c = NewCareer();
            var s = Band(c);
            var o = c.RecordSingle(s, "loud", "hook");
            Assert.That(o.Value.Recordings, Has.Count.EqualTo(2));
            Assert.That(o.Value.FirstDay, Is.EqualTo(s.Today));
            Assert.That(o.Value.LastDay, Is.EqualTo(s.Today.AddDays(1)));
            Assert.That(o.State.StudioSessions, Has.Count.EqualTo(1));
            Assert.That(c.InStudio(o.State, s.Today), Is.True);
            Assert.That(c.InStudio(o.State, s.Today.AddDays(1)), Is.True);
            Assert.That(c.InStudio(o.State, s.Today.AddDays(2)), Is.False);
            Assert.That(o.State.Today, Is.EqualTo(s.Today), "the date doesn't jump");
        }

        [Test]
        public void ASingleSessionNeverOverwritesABookedGigAndSaysWhenTheBandIsNextFree()
        {
            var c = NewCareer();
            var s = Band(c);
            s.Bookings.Add(Gig(s, 1));
            string before = s.ToJson();

            var o = c.RecordSingle(s, "loud", null, new[] { Take("loud", 0.99) });
            Assert.That(o.Value.Recordings, Is.Empty);
            Assert.That(o.Value.Refusal, Does.Contain(s.Today.AddDays(1).Spoken(s.Today)), "names the gig day");
            Assert.That(o.Value.NextFree, Is.EqualTo(s.Today.AddDays(2)));
            Assert.That(o.Value.Refusal, Does.Contain(s.Today.AddDays(2).Spoken(s.Today)), "says when the band is next free");
            Assert.That(o.State.ToJson(), Is.EqualTo(before), "nothing recorded, nothing paid, the gig still on");

            var today = s.Clone();
            today.Bookings[0].Date = s.Today;
            Assert.That(c.RecordSingle(today, "loud").Value.Refusal, Is.Not.Null, "a gig today is in the way too");
        }

        [Test]
        public void NoGigCanBeBookedOnAStudioDay()
        {
            var c = NewCareer();
            var s = Band(c);
            var date = c.BookingDates(s, "punk-pub").First();
            s.StudioSessions.Add(new StudioSession { First = date.AddDays(-1), Last = date });

            Assert.That(c.BookingDates(s, "punk-pub"), Does.Not.Contain(date));
            var o = c.RequestBooking(s, "punk-pub", date);
            Assert.That(o.Value.Accepted, Is.False);
            Assert.That(o.Value.Reason, Is.EqualTo(BookingRefusal.InTheStudio));
            Assert.That(o.State.Bookings, Is.Empty);
            Assert.That(Words.RefusalReason(c.World, s, c.World.City.Venue("punk-pub"), date, BookingRefusal.InTheStudio), Does.Contain("studio"));
        }

        [Test]
        public void AnAlbumSessionKeepsItsStudioDaysToo()
        {
            var c = AlbumWorld.Career();
            var s = AlbumWorld.Band(c, "m1", "m2", "m3");
            var p = c.StartProject(s, "R", ReleaseKind.EP);
            var o = c.RecordForProject(p.State, p.Value.Id, new[] { "m1", "m2", "m3" });
            var session = o.State.StudioSessions.Single();
            Assert.That(session.First, Is.EqualTo(s.Today));
            Assert.That(session.Last, Is.EqualTo(o.Value.LastDay));
            Assert.That(session.ProjectId, Is.EqualTo(p.Value.Id));
            Assert.That(c.InStudio(o.State, o.Value.LastDay.Value), Is.True);
        }

        // ---- 2. Friday releases ----

        [Test]
        public void SinglesComeOutOnFridaysFromTheFirstFridayAfterTwoWeeks()
        {
            var c = NewCareer();
            var s = Band(c);
            Assert.That(s.Today.Weekday, Is.EqualTo(DayOfWeek.Monday));
            var o = c.RecordSingle(s, "loud");
            s = o.State;
            int id = o.Value.Recordings[0].Id;

            var first = c.EarliestRelease(s, id);
            Assert.That(first.Weekday, Is.EqualTo(DayOfWeek.Friday));
            Assert.That(first, Is.EqualTo(new GameDate(18)), "day 14 is a Monday; the first Friday after it");

            Assert.Throws<ArgumentException>(() => c.ScheduleSingle(s, id, null, new GameDate(14)), "not a Friday");
            Assert.Throws<ArgumentException>(() => c.ScheduleSingle(s, id, null, new GameDate(11)), "a Friday, but too soon");
            Assert.Throws<ArgumentException>(() => c.ScheduleSingle(s, id, null, new GameDate(19)), "a Saturday");
            Assert.That(c.ScheduleSingle(s, id, null, first).Value.Date, Is.EqualTo(first));
            Assert.That(c.ScheduleSingle(s, id, null, first.AddDays(14)).Value.Date, Is.EqualTo(first.AddDays(14)));

            var days = c.ReleaseDays(s, id, null, 12);
            Assert.That(days, Has.Count.EqualTo(12));
            Assert.That(days[0], Is.EqualTo(first));
            Assert.That(days.All(d => d.Weekday == DayOfWeek.Friday), Is.True);
            for (int i = 1; i < days.Count; i++) Assert.That(days[i].DaysSince(days[i - 1]), Is.EqualTo(7));
        }

        // ---- 3. moving or cancelling a release ----

        [Test]
        public void AReleaseCanBeMovedForFreeAndItsPromotionMovesWithIt()
        {
            var c = NewCareer();
            var (s, a, b, rel) = Scheduled(c, Band(c), "loud", "hook");
            s = c.Promote(s, a.Id, PromotionKind.CampaignSmall).State;
            int funds = s.Funds;
            var later = rel.Date.AddDays(14);

            var o = c.MoveRelease(s, rel.Id, later);
            Assert.That(o.Value.Date, Is.EqualTo(later));
            Assert.That(Rec(o.State, a.Id).ReleasedOn, Is.EqualTo(later));
            Assert.That(Rec(o.State, b.Id).ReleasedOn, Is.EqualTo(later));
            Assert.That(o.State.Promotions.Single().Start, Is.EqualTo(later), "booked promotion moves with it");
            Assert.That(o.State.Funds, Is.EqualTo(funds), "no fees");
            Assert.Throws<ArgumentException>(() => c.MoveRelease(s, rel.Id, later.AddDays(1)), "Fridays only");
            Assert.Throws<ArgumentException>(() => c.MoveRelease(s, rel.Id, rel.Date.AddDays(-7)), "never sooner than two weeks after recording");
        }

        [Test]
        public void AReleaseLocksSevenDaysBeforeItComesOut()
        {
            var c = NewCareer();
            var (s, _, _, rel) = Scheduled(c, Band(c), "loud");
            var lastFree = s.Clone();
            lastFree.Today = rel.Date.AddDays(-7);
            var locked = s.Clone();
            locked.Today = rel.Date.AddDays(-6);

            Assert.That(c.ReleaseLocked(lastFree, rel.Id), Is.False);
            Assert.That(c.ReleaseLocked(locked, rel.Id), Is.True);
            Assert.That(c.MoveRelease(lastFree, rel.Id, rel.Date.AddDays(7)).Value.Date, Is.EqualTo(rel.Date.AddDays(7)));
            Assert.Throws<InvalidOperationException>(() => c.MoveRelease(locked, rel.Id, rel.Date.AddDays(7)));
            Assert.Throws<InvalidOperationException>(() => c.CancelRelease(locked, rel.Id));
        }

        [Test]
        public void CancellingUnschedulesButKeepsTheRecordingAndItsPromotion()
        {
            var c = NewCareer();
            var (s, a, b, rel) = Scheduled(c, Band(c), "loud", "hook");
            s = c.Promote(s, a.Id, PromotionKind.CampaignSmall).State;
            int funds = s.Funds;

            var o = c.CancelRelease(s, rel.Id);
            s = o.State;
            Assert.That(s.Releases, Is.Empty);
            Assert.That(s.Funds, Is.EqualTo(funds), "no fees");
            foreach (var r in new[] { Rec(s, a.Id), Rec(s, b.Id) })
            {
                Assert.That(r.ReleasedOn, Is.Null);
                Assert.That(r.FirstReleaseId, Is.Null);
                Assert.That(r.AppearsOn, Is.Empty);
                Assert.That(r.BSide, Is.False);
            }

            Assert.That(s.Promotions, Has.Count.EqualTo(1), "the promotion stays booked");
            s = Days(c, s, 30);
            Assert.That(Rec(s, a.Id).WeeklyListens, Is.Empty, "nothing came out");

            var again = c.EarliestRelease(s, a.Id);
            s = c.ScheduleSingle(s, a.Id, null, again).State;
            Assert.That(s.Promotions.Single().Start, Is.EqualTo(again), "the promotion waits for the new date");
        }

        // ---- 4. the usual take ----

        [Test]
        public void TheUsualTakeIsDrawnOnceAndNeverRerolled()
        {
            var c = NewCareer();
            var s = Band(c);
            var o = c.DrawUsualTakes(s, new[] { "loud", "hook" });
            Assert.That(o.Value.Keys, Is.EquivalentTo(new[] { "loud", "hook" }));
            var usual = o.Value["loud"];
            Assert.That(usual.Percent, Is.LessThanOrEqualTo(s.Repertoire["loud"].BestPercent), "never above the band's best");
            Assert.That(c.DrawUsualTakes(s, new[] { "loud" }).Value["loud"].Percent, Is.EqualTo(usual.Percent), "same state, same take");

            // Leave the studio, play some more, come back days later: the same take, no reroll.
            s = c.RecordRehearsal(o.State, new[] { Take("loud", 0.5), Take("loud", 1.0, true) }).State;
            s = Days(c, s, 9);
            var again = c.DrawUsualTakes(s, new[] { "loud" });
            Assert.That(again.Value["loud"].Percent, Is.EqualTo(usual.Percent));
            Assert.That(again.Value["loud"].DrawnOn, Is.EqualTo(usual.DrawnOn));
        }

        [Test]
        public void AnUnmasteredSongHasNoUsualTake()
        {
            var c = NewCareer();
            var s = TestWorld.NewBand(c, 42, TestWorld.Loud);
            s = c.RecordRehearsal(s, new[] { Take("loud", 0.9) }).State;
            Assert.That(c.DrawUsualTakes(s, new[] { "loud" }).Value, Is.Empty);
        }

        [Test]
        public void ThePlayerCanUseEitherTakeSoPlayingNeverLeavesThemWorseOff()
        {
            var c = NewCareer();
            var s = Band(c);
            var drawn = c.DrawUsualTakes(s, new[] { "loud" });
            s = drawn.State;
            double usual = drawn.Value["loud"].Percent;
            var badTakes = new[] { Take("loud", 0.81), Take("loud", 0.8) };

            var own = c.RecordSingle(s, "loud", null, badTakes);
            var option = own.Value.TakeOptions.Single();
            Assert.That(option.Played.Percent, Is.EqualTo(0.81));
            Assert.That(option.Usual.Percent, Is.EqualTo(usual), "the usual take drawn before the session is still on offer");
            Assert.That(option.UsedUsual, Is.False);
            Assert.That(own.Value.Recordings[0].TakePercent, Is.EqualTo(0.81), "by default the player's own take is used");
            Assert.That(own.Value.Recordings[0].TakeSimulated, Is.False);

            var theirs = c.RecordSingle(s, "loud", null, badTakes, new[] { "loud" });
            Assert.That(theirs.Value.Recordings[0].TakePercent, Is.EqualTo(usual));
            Assert.That(theirs.Value.Recordings[0].TakeSimulated, Is.True);
            Assert.That(theirs.Value.TakeOptions.Single().UsedUsual, Is.True);
            Assert.That(theirs.State.UsualTakes.ContainsKey("loud"), Is.False, "done with once the song is recorded");
            Assert.That(theirs.State.Repertoire["loud"].TimesPlayed, Is.EqualTo(own.State.Repertoire["loud"].TimesPlayed), "the takes still count as practice");
        }

        [Test]
        public void WithoutTakesTheStoredUsualTakeIsTheOneRecorded()
        {
            var c = NewCareer();
            var s = Band(c);
            var drawn = c.DrawUsualTakes(s, new[] { "hook" });
            var later = Days(c, drawn.State, 3);
            var o = c.RecordSingle(later, "hook");
            Assert.That(o.Value.Recordings[0].TakePercent, Is.EqualTo(drawn.Value["hook"].Percent));
            Assert.That(o.Value.Recordings[0].TakeSimulated, Is.True);
        }

        // ---- 5. each song's sung-back history ----

        [Test]
        public void EverySingAlongIsLoggedOnTheSongButTheMilestoneComesOnce()
        {
            var c = Quiet();
            var (s, a, _) = Released(c, Band(c, fans: 600), "loud");
            s = Days(c, s, 21);
            s = ToGigDay(c, s, "punk-pub");
            var first = Play(c, s, Take("loud", 1.0, true));
            Assert.That(first.Value.SungBackSong, Is.EqualTo("loud"));
            Assert.That(first.Value.SungBackSongs, Is.EqualTo(new[] { "loud" }));
            var rep = first.State.Reputation["loud"];
            Assert.That(rep.TimesSungBack, Is.EqualTo(1));
            Assert.That(rep.SungBackOn, Is.EqualTo(first.State.Today));
            Assert.That(rep.SungBackGig, Is.EqualTo(first.Value.Record.Id));
            int milestones = first.State.Inbox.Count(m => m.Kind == "milestone");

            s = ToGigDay(c, Days(c, first.State, 10), "punk-pub");
            var second = Play(c, s, Take("loud", 1.0, true));
            Assert.That(second.Value.SungBackSong, Is.Null, "the milestone is once per career");
            Assert.That(second.Value.SungBackSongs, Is.EqualTo(new[] { "loud" }));
            rep = second.State.Reputation["loud"];
            Assert.That(rep.TimesSungBack, Is.EqualTo(2));
            Assert.That(rep.SungBackOn, Is.EqualTo(first.State.Today), "the first time stays");
            Assert.That(rep.SungBackGig, Is.EqualTo(first.Value.Record.Id));
            Assert.That(second.State.Inbox.Count(m => m.Kind == "milestone"), Is.EqualTo(milestones), "an ordinary sing-along is only logged");
        }

        [Test]
        public void ASongFirstSungBackLongAfterItsReleaseIsARareStory()
        {
            string[] Titles() => LiveReleaseWordTemplates.SungBackLateTitle;
            Outcome<GigResult> Run(int lateDays)
            {
                var c = Quiet(t => t.LiveRelease.SungBackLateDays = lateDays);
                var (s, a, _) = Released(c, Band(c, fans: 600), "loud");
                s.FirstSungBackDone = true; // the career milestone happened with another song
                s = Days(c, s, 28);
                s = ToGigDay(c, s, "punk-pub");
                return Play(c, s, Take("loud", 1.0, true));
            }

            var late = Run(14);
            Assert.That(late.Value.SungBackSongs, Is.EqualTo(new[] { "loud" }));
            Assert.That(late.Value.SungBackSong, Is.Null);
            bool IsStory(Message m) => m.Kind == "milestone" && (Titles().Contains(m.Title) || LiveReleaseWordTemplates.SungBackOverlookedTitle.Contains(m.Title));
            var story = late.State.Inbox.Where(IsStory).ToList();
            Assert.That(story, Has.Count.EqualTo(1));
            Assert.That(Titles(), Does.Contain(story[0].Title));
            Assert.That(story[0].Body, Does.Contain("Loud"));
            Assert.That(story[0].RecordingId, Is.EqualTo(late.State.Recordings.Single().Id));

            var soon = Run(10000);
            Assert.That(soon.Value.SungBackSongs, Is.EqualTo(new[] { "loud" }));
            Assert.That(soon.State.Inbox.Count(IsStory), Is.Zero, "sung back soon after release: only logged");
        }

        [Test]
        public void AnOverlookedTrackSungBackForTheFirstTimeIsARareStoryToo()
        {
            var c = Quiet(t => t.Release.BSideFollow = 1);
            var (s, _, b) = Released(c, Band(c, fans: 600), "hook", "loud");
            s.FirstSungBackDone = true;
            s = Days(c, s, 42);
            s = ToGigDay(c, s, "punk-pub");
            var o = Play(c, s, Take("loud", 1.0, true));
            Assert.That(o.Value.SungBackSongs, Does.Contain("loud"), o.Value.Breakdown.Find("Released songs")?.ToString());
            Assert.That(Rec(o.State, b.Id).PeakPopularity, Is.LessThan(c.Tuning.LiveRelease.CaughtOnPopularity));
            var story = o.State.Inbox.Where(m => m.Kind == "milestone" && m.RecordingId.HasValue).ToList();
            Assert.That(story, Has.Count.EqualTo(1));
            Assert.That(LiveReleaseWordTemplates.SungBackOverlookedTitle, Does.Contain(story[0].Title));
            Assert.That(story[0].RecordingId, Is.EqualTo(b.Id));
        }

        // ---- 6. popularity words and standing among fans ----

        [Test]
        public void PopularityHasWordsFromTheTuningThresholds()
        {
            var w = TestWorld.Build();
            Assert.That(Words.PopularityWords(w, 0), Is.Null, "shown as -");
            Assert.That(Words.PopularityWords(w, 0.5), Is.Null);
            Assert.That(Words.PopularityWords(w, 5), Is.EqualTo("barely known"));
            Assert.That(Words.PopularityWords(w, 10), Is.EqualTo("a few people care"));
            Assert.That(Words.PopularityWords(w, 30), Is.EqualTo("a small following"));
            Assert.That(Words.PopularityWords(w, 50), Is.EqualTo("getting around"));
            Assert.That(Words.PopularityWords(w, 60), Is.EqualTo("caught on"));
            Assert.That(Words.PopularityWords(w, 80), Is.EqualTo("popular"));
            Assert.That(Words.PopularityWords(w, 95), Is.EqualTo("huge"));

            var t = new Tuning();
            t.Words.PopularityCaughtOn = 50;
            Assert.That(Words.PopularityWords(TestWorld.Build(t), 55), Is.EqualTo("caught on"), "thresholds come from tuning");
        }

        /// <summary>A band with <paramref name="fans"/> punk fans and one live song its fans know and love.</summary>
        private static CareerState Loved(Career c, int fans, double known, double attachment, int debutDaysAgo = 400)
        {
            var s = TestWorld.NewBand(c, 42, TestWorld.Loud, TestWorld.Hook);
            s.Today = new GameDate(3000);
            s.Fans["punk"] = new SceneFans { Devoted = fans / 2, Casual = fans - fans / 2 };
            s.Repertoire["loud"].DebutOn = s.Today.AddDays(-debutDaysAgo);
            var rep = s.ReputationOf("loud");
            rep.TimesPlayedLive = 20;
            rep.Scenes["punk"] = new SceneSongMemory { Known = known, Attachment = attachment, Evidence = 20 };
            return s;
        }

        [Test]
        public void ASmallBandsSongCanBeAFanFavouriteWithoutCatchingOn()
        {
            var c = NewCareer();
            var small = Loved(c, 400, 300, 0.8);
            Assert.That(c.Standing(small, "loud"), Is.EqualTo(SongStanding.FanFavourite));
            Assert.That(c.Popularity(small, "loud"), Is.LessThan(c.Tuning.LiveRelease.CaughtOnPopularity), "not caught on: a separate measure");

            var big = Loved(c, 40000, 300, 0.8);
            Assert.That(c.Standing(big, "loud"), Is.Not.EqualTo(SongStanding.FanFavourite), "the same 300 people are a small part of a big band's following");
            Assert.That(c.Popularity(big, "loud"), Is.EqualTo(c.Popularity(small, "loud")).Within(1e-9), "popularity doesn't care about the band's size");

            Assert.That(c.Standing(Loved(c, 400, 300, 0.2), "loud"), Is.EqualTo(SongStanding.WellLiked));
            Assert.That(c.Standing(Loved(c, 400, 5, 0.9), "loud"), Is.EqualTo(SongStanding.None), "a handful of people isn't a following");
            Assert.That(c.Standing(small, "hook"), Is.EqualTo(SongStanding.None), "nobody knows it");
        }

        [Test]
        public void AFavouriteIsEmergingWhenNewAndABelovedClassicWhenOld()
        {
            var c = NewCareer();
            Assert.That(c.Standing(Loved(c, 400, 300, 0.8, debutDaysAgo: 30), "loud"), Is.EqualTo(SongStanding.EmergingFavourite));
            Assert.That(c.Standing(Loved(c, 400, 300, 0.8, debutDaysAgo: 400), "loud"), Is.EqualTo(SongStanding.FanFavourite));
            Assert.That(c.Standing(Loved(c, 400, 300, 0.8, debutDaysAgo: 2000), "loud"), Is.EqualTo(SongStanding.BelovedClassic));
        }

        [Test]
        public void ASongOneSceneLovesAndAnotherDislikesIsDivisive()
        {
            var c = NewCareer();
            var s = Loved(c, 2000, 150, 0.7);
            s.Fans["pop"] = new SceneFans { Casual = 2000 };
            s.Reputation["loud"].Scenes["pop"] = new SceneSongMemory { Known = 400, Attachment = -0.4, Evidence = 10 };
            Assert.That(c.Standing(s, "loud"), Is.EqualTo(SongStanding.Divisive));
        }

        [Test]
        public void StandingHasWords()
        {
            Assert.That(Words.StandingWords(SongStanding.None), Is.Null);
            var all = Enum.GetValues(typeof(SongStanding)).Cast<SongStanding>().Where(x => x != SongStanding.None).Select(Words.StandingWords).ToList();
            Assert.That(all, Is.All.Not.Empty);
            Assert.That(all.Distinct().Count(), Is.EqualTo(all.Count));
            Assert.That(Words.StandingWords(SongStanding.FanFavourite), Is.EqualTo("a fan favourite"));
        }

        [Test]
        public void EachRecordingKeepsItsPeakPopularity()
        {
            var c = NewCareer(t => { t.Release.SparkBase = 0; t.Release.RadioAddPitched = 0; });
            var (s, a, _) = Released(c, Band(c), "hook");
            double peak = 0;
            for (int i = 0; i < 60; i++)
            {
                s = c.Continue(s).State;
                peak = Math.Max(peak, Rec(s, a.Id).Popularity);
                Assert.That(Rec(s, a.Id).PeakPopularity, Is.EqualTo(peak));
            }

            Assert.That(Rec(s, a.Id).Popularity, Is.LessThan(Rec(s, a.Id).PeakPopularity), "a faded song still remembers how big it was");
        }

        // ---- 7. moments and message links ----

        [Test]
        public void ReleaseMessagesLinkToTheirRecording()
        {
            var c = NewCareer();
            var (s, a, _) = Released(c, Band(c), "loud");
            s = Days(c, s, 14);
            var release = s.Inbox.Where(m => m.Kind == "release").ToList();
            Assert.That(release, Is.Not.Empty);
            Assert.That(release.All(m => m.RecordingId == a.Id), Is.True);
            Assert.That(s.Inbox.Where(m => m.Kind != "release" && m.Kind != "milestone").All(m => m.RecordingId == null), Is.True);
        }

        [Test]
        public void SparksAndRadioBecomeMomentsInTheWeekTheyHappened()
        {
            var c = NewCareer(t => { t.Release.SparkBase = 1; t.Release.RadioAddPitched = 1; t.Release.RadioDropBase = 0.3; });
            var (s, a, _) = Released(c, Band(c, fans: 3000), "loud");
            s = c.Promote(s, a.Id, PromotionKind.RadioPitch).State;
            var events = new List<ListeningEvent>();
            for (int i = 0; i < 30; i++)
            {
                var o = c.Continue(s);
                events.AddRange(o.Value.Events.Where(e => e.RecordingId == a.Id && e.Kind != ListeningEventKind.Released));
                s = o.State;
            }

            var rec = Rec(s, a.Id);
            Assert.That(events.Any(e => e.Kind == ListeningEventKind.Spark), Is.True);
            Assert.That(events.Any(e => e.Kind == ListeningEventKind.RadioAdded), Is.True);
            Assert.That(events.Any(e => e.Kind == ListeningEventKind.RadioDropped), Is.True);
            Assert.That(rec.Moments.Select(m => (m.Kind.ToString(), m.SceneId)), Is.EquivalentTo(events.Select(e => (e.Kind.ToString(), e.SceneId))));
            foreach (var m in rec.Moments)
            {
                Assert.That(m.Week, Is.InRange(1, rec.WeeklyListens.Count));
                Assert.That(m.Date.IsMonday, Is.True, "worked out on the Monday of week " + m.Week);
                Assert.That(m.GigId, Is.Null);
            }
        }

        [Test]
        public void ASecondWaveIsANewPeakMomentButNoMessage()
        {
            var c = Quiet();
            var (s, a, _) = Released(c, Band(c, fans: 3000), "loud");
            s = Days(c, s, 7 * 12);
            var rec = Rec(s, a.Id);
            Assert.That(rec.Moments, Is.Empty);
            int peak = rec.PeakListens;
            rec.In("punk").Pending += 50000; // as if a big pickup happened

            int before = s.Inbox.Count;
            var o = c.Continue(s);
            while (!o.State.Today.IsMonday) o = c.Continue(o.State);
            rec = Rec(o.State, a.Id);
            Assert.That(rec.PeakListens, Is.GreaterThan(peak * c.Tuning.Release.NewPeakMargin));
            Assert.That(rec.Moments.Single().Kind, Is.EqualTo(RecordingMomentKind.NewPeak));
            Assert.That(rec.Moments.Single().Week, Is.EqualTo(rec.PeakWeek));
            Assert.That(o.Value.Events.Any(e => e.Kind == ListeningEventKind.NewPeak), Is.True);
            Assert.That(o.State.Inbox.Count, Is.EqualTo(before), "a growing song doesn't spam the inbox");
        }

        [Test]
        public void TheFirstLivePlayAfterReleaseAndTheFirstSingAlongAreMoments()
        {
            var c = Quiet();
            var (s, a, _) = Released(c, Band(c, fans: 600), "loud");
            s = Days(c, s, 21);
            s = ToGigDay(c, s, "punk-pub");
            var first = Play(c, s, Take("loud", 1.0, true));
            var moments = Rec(first.State, a.Id).Moments;
            Assert.That(moments.Select(m => m.Kind), Is.EquivalentTo(new[] { RecordingMomentKind.FirstLivePlay, RecordingMomentKind.SungBack }));
            Assert.That(moments.All(m => m.GigId == first.Value.Record.Id), Is.True);
            Assert.That(moments.All(m => m.Week == Rec(first.State, a.Id).WeeklyListens.Count + 1), Is.True, "counted in next Monday's figure");

            s = ToGigDay(c, Days(c, first.State, 10), "punk-pub");
            var second = Play(c, s, Take("loud", 1.0, true));
            Assert.That(Rec(second.State, a.Id).Moments, Has.Count.EqualTo(2), "only the first of each");
        }
    }
}
