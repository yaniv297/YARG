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
            if (fans > 0) s.Fans[scene] = new SceneFans { Casual = fans };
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
            s = c.ScheduleSingle(s, a.Id, b?.Id, s.Today.AddDays(c.Tuning.Release.MinDaysToRelease)).State;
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
            Assert.That(second.State.Funds, Is.EqualTo(1000 - c.Tuning.Release.RecordingCost));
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
            int londonGain = f.Devoted + f.Casual - 1000;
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
