using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>S2: recording, releasing and the weekly listening model (specs/S2-singles.md).</summary>
    public class ReleaseTests
    {
        private static RawSlotResult Take(string key, double percent = 0.93, bool fc = false) =>
            new RawSlotResult { SongKey = key, BestHumanPercent = percent, BestHumanFullCombo = fc };

        private static Career NewCareer(Action<ReleaseTuning> tweak = null)
        {
            var t = new Tuning();
            tweak?.Invoke(t.Release);
            return TestWorld.Career(t);
        }

        /// <summary>A band whose songs are all mastered, with money and fans in one scene.</summary>
        private static CareerState Band(Career c, ulong seed = 42, string scene = "punk", int fans = 1000, int funds = 5000)
        {
            var s = TestWorld.NewBand(c, seed, TestWorld.Loud, TestWorld.Quiet, TestWorld.Hook, TestWorld.Twisty, TestWorld.Middle);
            s = c.RecordRehearsal(s, s.Repertoire.Keys.Select(k => Take(k, 1.0, true))).State;
            s.Funds = funds;
            if (fans > 0) s.Fans[scene] = new SceneFans { Established = fans }; // FANS T90: established fans follow releases at the base rate
            return s;
        }

        /// <summary>Records a single and puts it out two weeks later.</summary>
        private static (CareerState s, Recording a, Recording b) Release(Career c, CareerState s, string aSide, string bSide = null)
        {
            var rec = c.RecordSingle(s, aSide, bSide);
            Assert.That(rec.Value.Recordings, Is.Not.Empty);
            s = rec.State;
            var a = rec.Value.Recordings[0];
            var b = bSide != null ? rec.Value.Recordings[1] : null;
            s = c.ScheduleSingle(s, a.Id, b?.Id, c.EarliestRelease(s, a.Id, b?.Id)).State;
            return (s, a, b);
        }

        private static CareerState Weeks(Career c, CareerState s, int weeks)
        {
            for (int i = 0; i < weeks; i++) s = c.Continue(s).State;
            return s;
        }

        private static Recording Rec(CareerState s, int id) => s.Recordings.Single(r => r.Id == id);

        // ---- recording ----

        [Test]
        public void AnUnmasteredSongCantBeRecordedButStudioTakesEarnMastery()
        {
            var c = NewCareer();
            var s = TestWorld.NewBand(c, 42, TestWorld.Loud);
            s.Funds = 1000;

            var first = c.RecordSingle(s, "loud", null, new[] { Take("loud", 0.93) });
            Assert.That(first.Value.Recordings, Is.Empty);
            Assert.That(first.Value.NotMastered, Is.EqualTo(new[] { "loud" }));
            Assert.That(first.State.Funds, Is.EqualTo(1000), "nothing recorded, nothing paid");
            Assert.That(first.State.Repertoire["loud"].MasteryPoints, Is.GreaterThan(0), "the take counted as a rehearsal play");

            var second = c.RecordSingle(first.State, "loud", null, new[] { Take("loud", 1.0, true) });
            Assert.That(second.Value.Recordings, Has.Count.EqualTo(1));
            Assert.That(second.Value.Recordings[0].TakeSimulated, Is.False);
            Assert.That(second.State.Funds, Is.EqualTo(1000 - c.RecordingCost(s, "loud")));
        }

        [Test]
        public void AMasteredSongRecordsWithoutBeingPlayedAndNeverAsLive()
        {
            var c = NewCareer();
            var s = Band(c);
            Assert.That(s.Repertoire["loud"].Debuted, Is.False, "never played live");
            var o = c.RecordSingle(s, "loud");
            Assert.That(o.Value.Recordings.Single().TakeSimulated, Is.True);
            Assert.That(o.Value.Recordings.Single().TakePercent, Is.LessThanOrEqualTo(s.Repertoire["loud"].BestPercent));
        }

        [Test]
        public void AFullComboTakeIsOnlyALittleBetterThanANinetyPercentOne()
        {
            var c = NewCareer();
            var s = Band(c);
            var fc = c.RecordSingle(s, "loud", null, new[] { Take("loud", 1.0, true) }).Value.Recordings[0];
            var ok = c.RecordSingle(s, "loud", null, new[] { Take("loud", 0.91) }).Value.Recordings[0];
            Assert.That(fc.Quality, Is.GreaterThan(ok.Quality));
            Assert.That(fc.Quality - ok.Quality, Is.LessThanOrEqualTo(0.05), "a take never decides between a flop and a hit");
        }

        [Test]
        public void AReleaseNeedsTwoWeeksAfterRecording()
        {
            var c = NewCareer();
            var s = Band(c);
            var o = c.RecordSingle(s, "loud");
            Assert.Throws<ArgumentException>(() => c.ScheduleSingle(o.State, o.Value.Recordings[0].Id, null, o.State.Today.AddDays(7)));
        }

        // ---- people, not listens ----

        [Test]
        public void RepeatListensNeverCountAsNewPeopleOrMakeNewFans()
        {
            // No word of mouth, no promotion: only the band's own fans can hear it.
            var c = NewCareer(t => { t.Wom = 0; t.SparkBase = 0; t.RadioAddPitched = 0; });
            var (s, a, _) = Release(c, Band(c), "loud");
            s = Weeks(c, s, 30);
            var rec = Rec(s, a.Id);
            Assert.That(rec.WeeklyListens.Last(), Is.GreaterThan(0), "fans who like it keep listening");
            Assert.That(rec.Scenes.Values.Sum(x => x.PublicAware), Is.EqualTo(0).Within(1e-9), "nobody new heard it");
            Assert.That(rec.FansWon, Is.Zero, "the same people listening again win no fans");
        }

        [Test]
        public void NobodyHearsASongTwiceAsANewListener()
        {
            var c = NewCareer(t => t.WorldSize["punk"] = 3000);
            var (s, a, _) = Release(c, Band(c, fans: 200), "loud");
            for (int i = 0; i < 4; i++) s = c.Promote(s, a.Id, PromotionKind.CampaignBig).State;
            s = Weeks(c, s, 20);
            var aud = Rec(s, a.Id).Scenes["punk"];
            Assert.That(aud.FansHeard + aud.PublicAware, Is.LessThanOrEqualTo(3000 + 1e-6));
        }

        [Test]
        public void ALovedSongKeepsListenersAndAnUnlovedOneFades()
        {
            var c = NewCareer();
            var (s1, loved, _) = Release(c, Band(c), "loud");
            var (s2, unloved, _) = Release(c, Band(c), "quiet");
            s1 = Weeks(c, s1, 60);
            s2 = Weeks(c, s2, 60);
            int lovedNow = Rec(s1, loved.Id).LastListens, unlovedNow = Rec(s2, unloved.Id).LastListens;
            Assert.That(lovedNow, Is.GreaterThan(20), "a song people like keeps a core a year on");
            Assert.That(unlovedNow, Is.LessThan(lovedNow / 10), "a song nobody loved fades almost to nothing");
        }

        [Test]
        public void AVideoIsMadeOnceAndItsViewsKeepClimbing()
        {
            var c = NewCareer(t => { t.SparkBase = 0; t.RadioAddPitched = 0; });
            var (s, song, _) = Release(c, Band(c), "loud");
            var made = c.MakeVideo(s, song.Id, VideoStyle.Story, 500);
            Assert.That(made.State.Funds, Is.EqualTo(s.Funds - 500));
            Assert.Throws<InvalidOperationException>(() => c.MakeVideo(made.State, song.Id, VideoStyle.Odd, 100));
            var early = Weeks(c, made.State, 4);
            var later = Weeks(c, early, 20);
            int after = Career.VideoOf(early, song.Id).Views;
            Assert.That(after, Is.GreaterThan(0));
            Assert.That(Career.VideoOf(later, song.Id).Views, Is.GreaterThan(after));
            var chart = c.LocalChart(later);
            Assert.That(chart.Count, Is.LessThanOrEqualTo(Career.ChartLength));
            Assert.That(chart.Select(e => e.Place), Is.EqualTo(Enumerable.Range(1, chart.Count)));
        }

        [Test]
        public void PromotionBuysReachNotLiking()
        {
            var c = NewCareer(t => { t.SparkBase = 0; t.RadioAddPitched = 0; });
            var (s1, plain, _) = Release(c, Band(c), "loud");
            var (s2, pushed, _) = Release(c, Band(c), "twisty");
            s2 = c.Promote(s2, pushed.Id, PromotionKind.CampaignBig).State;
            s2 = c.Promote(s2, pushed.Id, PromotionKind.Video).State;
            s1 = Weeks(c, s1, 40);
            s2 = Weeks(c, s2, 40);
            var p = Rec(s2, pushed.Id);
            Assert.That(p.Scenes.Values.Sum(x => x.PublicAware), Is.GreaterThan(Rec(s1, plain.Id).Scenes.Values.Sum(x => x.PublicAware)), "promotion reached more people");
            Assert.That(p.FansWon, Is.LessThan(Rec(s1, plain.Id).FansWon), "but a song people don't connect with still wins fewer fans");
        }

        // ---- 12-16 hits: word of mouth slows as a record leaves the band's own circle ----

        private static double Heard(Career c, CareerState s, string key, int weeks)
        {
            var (s1, a, _) = Release(c, s, key);
            s1 = Weeks(c, s1, weeks);
            return Rec(s1, a.Id).Scenes.Values.Sum(x => x.PublicAware);
        }

        [Test]
        public void TalkAboutARecordSlowsOnceItIsOutAmongStrangers()
        {
            Action<ReleaseTuning> quiet = t => { t.SparkBase = 0; t.RadioAddPitched = 0; t.RadioUnpitchedFactor = 0; t.Wom = 3; };
            var slowed = NewCareer(t => { quiet(t); t.WomBeyond = 0.6; });
            var free = NewCareer(t => { quiet(t); t.WomBeyond = 1; });
            double earlySlowed = Heard(slowed, Band(slowed), "loud", 6), earlyFree = Heard(free, Band(free), "loud", 6);
            double lateSlowed = Heard(slowed, Band(slowed), "loud", 40), lateFree = Heard(free, Band(free), "loud", 40);
            Assert.That(earlySlowed, Is.GreaterThan(earlyFree * 0.8), "among the band's own circle talk carries nearly as before");
            Assert.That(lateSlowed, Is.LessThan(lateFree * 0.7), "out among strangers it slows");
            Assert.That(lateSlowed, Is.GreaterThan(earlySlowed * 1.5), "slower, not stopped");
        }

        [Test]
        public void ABiggerBandsCircleCarriesTheSameRecordFurther()
        {
            Action<ReleaseTuning> quiet = t => { t.SparkBase = 0; t.RadioAddPitched = 0; t.RadioUnpitchedFactor = 0; t.Wom = 3; };
            var slowed = NewCareer(t => { quiet(t); t.WomBeyond = 0.6; });
            var free = NewCareer(t => { quiet(t); t.WomBeyond = 1; });
            double Kept(int fans) => Heard(slowed, Band(slowed, fans: fans), "loud", 40) / Heard(free, Band(free, fans: fans), "loud", 40);
            Assert.That(Kept(5000), Is.GreaterThan(Kept(200) + 0.05));
        }

        // ---- T78: live familiarity helps reach, not appeal ----

        /// <summary>The band's punk fans know a song from gigs: how many, and how they feel about it.</summary>
        private static CareerState KnownLive(CareerState s, string key, double known, double attachment)
        {
            s.ReputationOf(key).Scenes["punk"] = new SceneSongMemory { Known = known, Attachment = attachment, Evidence = 12 };
            return s;
        }

        [Test]
        public void FansWhoLoveASongLiveHearTheRecordSooner()
        {
            var c = NewCareer(t => { t.SparkBase = 0; t.RadioAddPitched = 0; });
            var (plain, a, _) = Release(c, Band(c), "loud");
            var (live, b, _) = Release(c, KnownLive(Band(c), "loud", 800, 0.8), "loud");
            plain = Weeks(c, plain, 3);
            live = Weeks(c, live, 3);
            double heardPlain = Rec(plain, a.Id).Scenes["punk"].FansHeard, heardLive = Rec(live, b.Id).Scenes["punk"].FansHeard;
            Assert.That(heardLive, Is.GreaterThan(heardPlain * 1.2), "fans who already love it live listen early");
        }

        [Test]
        public void LiveFamiliarityChangesReachOnlyNeverLiking()
        {
            // With the head start switched off, a song the crowd loves live does exactly what an unheard song does on record:
            // nothing in the record's liking reads its live history.
            var c = NewCareer(t => { t.SparkBase = 0; t.RadioAddPitched = 0; t.LiveFamiliarFollow = 0; t.LiveFamiliarWom = 0; });
            var (plain, a, _) = Release(c, Band(c), "loud");
            var (live, b, _) = Release(c, KnownLive(Band(c), "loud", 800, 0.8), "loud");
            plain = Weeks(c, plain, 12);
            live = Weeks(c, live, 12);
            var p = Rec(plain, a.Id).Scenes["punk"];
            var l = Rec(live, b.Id).Scenes["punk"];
            Assert.That(l.FansHeard, Is.EqualTo(p.FansHeard).Within(1e-9));
            Assert.That(l.Engaged + l.Core, Is.EqualTo(p.Engaged + p.Core).Within(1e-9));
            Assert.That(Rec(live, b.Id).FansWon, Is.EqualTo(Rec(plain, a.Id).FansWon));
        }

        [Test]
        public void ASongTheCrowdDidntLikeGetsNoHeadStart()
        {
            var c = NewCareer(t => { t.SparkBase = 0; t.RadioAddPitched = 0; });
            var (plain, a, _) = Release(c, Band(c), "loud");
            var (cold, b, _) = Release(c, KnownLive(Band(c), "loud", 800, -0.4), "loud");
            plain = Weeks(c, plain, 3);
            cold = Weeks(c, cold, 3);
            Assert.That(Rec(cold, b.Id).Scenes["punk"].FansHeard, Is.EqualTo(Rec(plain, a.Id).Scenes["punk"].FansHeard).Within(1e-9));
        }

        // ---- radio and sparks ----

        [Test]
        public void APitchMakesAirplayFarLikelier()
        {
            var c = NewCareer(t => t.SparkBase = 0);
            int pitched = 0, unpitched = 0;
            for (ulong seed = 1; seed <= 40; seed++)
            {
                var (sp, ap, _) = Release(c, Band(c, seed, fans: 3000), "loud");
                sp = c.Promote(sp, ap.Id, PromotionKind.RadioPitch).State;
                pitched += Weeks(c, sp, 12).Airplay.Count(x => x.RecordingId == ap.Id);
                var (su, au, _) = Release(c, Band(c, seed, fans: 3000), "loud");
                unpitched += Weeks(c, su, 12).Airplay.Count(x => x.RecordingId == au.Id);
            }

            Assert.That(pitched, Is.GreaterThan(0));
            Assert.That(pitched, Is.GreaterThan(3 * unpitched));
        }

        [Test]
        public void RepeatSparksForOneSongGetRarer()
        {
            var c = NewCareer(t => { t.SparkBase = 1; t.SparkRepeatFactor = 0.2; });
            var (s, a, _) = Release(c, Band(c), "loud");
            s = Weeks(c, s, 104);
            Assert.That(Rec(s, a.Id).Sparks, Is.InRange(1, 6), "the first spark is near-certain here, later ones get rarer");
        }

        // ---- fans ----

        [Test]
        public void OnlyTheLondonShareOfReleaseFansComesToGigs()
        {
            var c = NewCareer();
            var (s, a, _) = Release(c, Band(c), "loud");
            s = c.Promote(s, a.Id, PromotionKind.CampaignBig).State;
            s = Weeks(c, s, 30);
            int won = Rec(s, a.Id).FansWon;
            var f = s.Fans["punk"];
            Assert.That(won, Is.GreaterThan(20));
            int londonGain = f.Total + f.Lost - 1000; // FANS T89: dormant and lost fans still count as people won
            Assert.That(londonGain, Is.EqualTo(won * c.Tuning.Release.LondonShare).Within(won * 0.05 + 3));
            Assert.That(f.ElsewhereCasual, Is.GreaterThan(londonGain));
        }

        [Test]
        public void NewFansFindTheOlderSongsTheyLike()
        {
            var c = NewCareer(t => { t.SparkBase = 0; t.RadioAddPitched = 0; t.Wom = 0; });
            var (s, a, _) = Release(c, Band(c), "loud");
            s = Weeks(c, s, 52);
            int quiet = Rec(s, a.Id).LastListens;
            s.Fans["punk"].Casual += 20000; // as if a later hit brought them
            s = Weeks(c, s, 2);
            Assert.That(Rec(s, a.Id).LastListens, Is.GreaterThan(2 * quiet), "the newcomers go back to the old single");
        }

        [Test]
        public void FansAreCountedOnceAcrossTheWholeCatalogue()
        {
            // Tiny scenes, loud promotion and strong word of mouth for five singles in a row: the scenes run out of people.
            const int world = 2000;
            var c = NewCareer(t =>
            {
                foreach (var k in t.WorldSize.Keys.ToList()) t.WorldSize[k] = world;
                t.DefaultWorldSize = world;
                t.Wom = 3;
                t.FanConv = 0.5;
            });
            var s = Band(c, fans: 200, funds: 100000);
            var ids = new List<int>();
            foreach (var key in new[] { "loud", "hook", "middle", "twisty", "quiet" })
            {
                var (next, a, _) = Release(c, s, key);
                next = c.Promote(next, a.Id, PromotionKind.CampaignBig).State;
                next = c.Promote(next, a.Id, PromotionKind.CampaignBig).State;
                s = Weeks(c, next, 12);
                ids.Add(a.Id);
            }

            s = Weeks(c, s, 20);
            foreach (var sc in c.World.Scenes.Select(x => x.Id))
            {
                // Fans who lapsed over a change of sound (S3) are still people won once.
                int fans = s.Fans.TryGetValue(sc, out var f) ? f.Everywhere + f.Lapsed + f.ElsewhereLapsed : 0;
                Assert.That(fans, Is.LessThanOrEqualTo(world), "a scene never has more fans than people: " + sc);
            }

            int won = s.Recordings.Sum(r => r.FansWon);
            int gained = s.Fans.Values.Sum(f => f.Everywhere + f.Lapsed + f.ElsewhereLapsed + f.Lost + f.ElsewhereLost) - 200;
            Assert.That(won, Is.GreaterThan(0));
            Assert.That(won, Is.LessThanOrEqualTo(c.World.Scenes.Count * world - 200), "nobody converts twice");
            Assert.That(gained, Is.EqualTo(won).Within(2), "every release fan was counted once");
        }

        [Test]
        public void AFanFromOneSingleIsANewListenerOfTheNextButNeverANewFan()
        {
            // Single one wins fans; single two gets no promotion and no word of mouth, so only the band's fans hear it.
            var c = NewCareer(t => { t.SparkBase = 0; t.RadioAddPitched = 0; t.RadioUnpitchedFactor = 0; });
            var (s, first, _) = Release(c, Band(c, fans: 0, funds: 100000), "loud");
            s = c.Promote(s, first.Id, PromotionKind.CampaignBig).State;
            s = Weeks(c, s, 26);
            int fansAfterFirst = s.Fans.Values.Sum(f => f.Everywhere);
            Assert.That(fansAfterFirst, Is.GreaterThan(20), "the first single made some fans");

            c.Tuning.Release.Wom = 0;
            var (s2, second, _) = Release(c, s, "hook");
            s2 = Weeks(c, s2, 26);
            var rec = Rec(s2, second.Id);
            Assert.That(rec.Scenes.Values.Sum(x => x.FansHeard), Is.GreaterThan(fansAfterFirst * 0.5), "the fans heard the new single, as new listeners");
            Assert.That(rec.FansWon, Is.Zero, "people who are already fans can't become fans again");
            Assert.That(s2.Fans.Values.Sum(f => f.Everywhere + f.Lapsed + f.ElsewhereLapsed + f.Lost + f.ElsewhereLost), Is.EqualTo(fansAfterFirst), "some may lapse over the change of sound (S3) or move on (FANS T89), none are new");
        }

        [Test]
        public void SinglesReleasedCloseTogetherSplitTheFansAttention()
        {
            var c = NewCareer(t => { t.SparkBase = 0; t.RadioAddPitched = 0; t.RadioUnpitchedFactor = 0; t.Wom = 0; });
            // Alone: one single, eight weeks.
            var (alone, a, _) = Release(c, Band(c, fans: 5000), "loud");
            alone = Weeks(c, alone, 8);
            // Crowded: two other singles out the same week.
            var crowded = Band(c, fans: 5000);
            var (crowdedNext, b, _) = Release(c, crowded, "loud");
            crowdedNext = Release(c, crowdedNext, "hook").s;
            crowdedNext = Release(c, crowdedNext, "middle").s;
            crowdedNext = Weeks(c, crowdedNext, 8);
            double heardAlone = Rec(alone, a.Id).Scenes.Values.Sum(x => x.FansHeard);
            double heardCrowded = Rec(crowdedNext, b.Id).Scenes.Values.Sum(x => x.FansHeard);
            Assert.That(heardCrowded, Is.LessThan(heardAlone * 0.8), "fans skip some singles when several come out together");
        }

        [Test]
        public void ABandsSparkChanceIsSharedAcrossItsCatalogue()
        {
            // With the share at one recording, five singles out together get about as many sparks as one single alone.
            int Sparks(int singles)
            {
                var c = NewCareer(t => { t.SparkBase = 0.03; t.SparkRepeatFactor = 1; t.SparkCatalogue = 1; t.RadioAddPitched = 0; t.RadioUnpitchedFactor = 0; });
                int total = 0;
                for (ulong seed = 1; seed <= 20; seed++)
                {
                    var s = Band(c, seed, funds: 100000);
                    foreach (var key in new[] { "loud", "hook", "middle", "twisty", "quiet" }.Take(singles)) s = Release(c, s, key).s;
                    s = Weeks(c, s, 52);
                    total += s.Recordings.Sum(r => r.Sparks);
                }

                return total;
            }

            int one = Sparks(1), five = Sparks(5);
            Assert.That(one, Is.GreaterThan(0));
            Assert.That(five, Is.LessThan(2.5 * one), "more singles are not many more lottery tickets");
        }

        // ---- popularity and determinism ----

        [Test]
        public void PopularityRisesAndFadesWithThePeopleWhoCare()
        {
            var c = NewCareer(t => { t.SparkBase = 0; t.RadioAddPitched = 0; });
            var (s, a, _) = Release(c, Band(c), "hook");
            double peak = 0;
            for (int i = 0; i < 80; i++)
            {
                s = c.Continue(s).State;
                peak = Math.Max(peak, Rec(s, a.Id).Popularity);
            }

            Assert.That(peak, Is.GreaterThan(0));
            Assert.That(Rec(s, a.Id).Popularity, Is.LessThan(peak), "it isn't a points total: it fades as people move on");
        }

        [Test]
        public void TheSameSaveGivesTheSameReleaseHistory()
        {
            var c = NewCareer();
            List<int> History(ulong seed)
            {
                var (s, a, _) = Release(c, Band(c, seed), "loud");
                s = c.Promote(s, a.Id, PromotionKind.CampaignSmall).State;
                return Rec(Weeks(c, s, 26), a.Id).WeeklyListens;
            }

            Assert.That(History(7), Is.EqualTo(History(7)));
            Assert.That(History(7), Is.Not.EqualTo(History(8)));
        }

        [Test]
        public void TheInboxGetsTheFirstWeekAndEventsNotWeeklyNumbers()
        {
            var c = NewCareer(t => t.SparkBase = 0);
            var (s, a, _) = Release(c, Band(c), "loud");
            int before = s.Inbox.Count;
            s = Weeks(c, s, 12);
            var release = s.Inbox.Skip(before).Where(m => m.Kind == "release").ToList();
            Assert.That(release, Is.Not.Empty);
            Assert.That(release.Count, Is.LessThan(6), "no message every week");
            Assert.That(release[0].Body, Does.Contain("listens"));
        }

        [Test]
        public void ABSideGetsLessEarlyExposureButTheSameAppeal()
        {
            // The same song as an A-side in one save and a B-side in another: fewer fans hear it early as a B-side, but
            // how people take it (appeal, so liking, attachment and word of mouth per listener) is identical. The small
            // per-recording appeal noise is switched off so the two recordings compare exactly.
            var c = NewCareer(t => t.AppealNoise = 0);
            var (sa, a, _) = Release(c, Band(c), "hook", "loud");
            var (sb, _, b) = Release(c, Band(c), "loud", "hook");
            sa = Weeks(c, sa, 4);
            sb = Weeks(c, sb, 4);
            var asA = Rec(sa, a.Id);
            var asB = Rec(sb, b.Id);
            Assert.That(asB.Scenes["punk"].FansHeard, Is.LessThan(asA.Scenes["punk"].FansHeard * 0.5));
            foreach (var scene in new[] { "punk", "folk", "pop" })
                Assert.That(Listening.Appeal(c.World, sb, asB, scene), Is.EqualTo(Listening.Appeal(c.World, sa, asA, scene)).Within(1e-9));
        }

        [Test]
        public void ABSideCanBePromotedOnItsOwnLater()
        {
            var c = NewCareer();
            var (s, a, b) = Release(c, Band(c), "loud", "hook");
            s = Weeks(c, s, 10);
            int before = Rec(s, b.Id).Scenes.Values.Sum(x => (int) x.PublicAware);
            s = c.Promote(s, b.Id, PromotionKind.CampaignBig).State;
            s = Weeks(c, s, 3);
            Assert.That(Rec(s, b.Id).BSide, Is.True);
            Assert.That(Rec(s, b.Id).Scenes.Values.Sum(x => (int) x.PublicAware), Is.GreaterThan(before));
        }
    }
}
