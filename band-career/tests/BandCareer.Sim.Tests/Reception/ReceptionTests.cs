using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class ReceptionTests
    {
        private World _world;
        private CareerState _state;

        [SetUp]
        public void SetUp()
        {
            _world = TestWorld.Build();
            _world.Tuning.Reception.GigSwing = 0; // these are about the songs and the rooms, not one night's luck (its own test below)
            _state = TestWorld.Career().CreateBand("Test Band", 42, new GameDate(0), new[] { TestWorld.Loud, TestWorld.Quiet, TestWorld.Hook });
            _state.Today = new GameDate(10);
        }

        private static Crowd CrowdOf(string venue, params (string scene, CrowdGroup group, int count)[] segs)
        {
            var c = new Crowd { VenueId = venue, Capacity = 500 };
            foreach (var s in segs) c.Segments.Add(new CrowdSegment { SceneId = s.scene, Group = s.group, Count = s.count });
            return c;
        }

        private static SongPerformance Perf(LibrarySong song, SlotOutcome o = SlotOutcome.Performed, double pct = 0.85, bool fc = false) =>
            new SongPerformance { SongKey = song.Key, Outcome = o, Percent = pct, FullCombo = fc };

        private double React(Crowd crowd, SongPerformance perf) => Reception.React(_world, _state, crowd, perf, 3).Reaction;

        /// <summary>The same band after <paramref name="gigs"/> gigs (the new-band boost is gone from 12).</summary>
        private CareerState After(int gigs)
        {
            var s = _state.Clone();
            for (int i = 0; i < gigs; i++) s.Gigs.Add(new GigRecord { Id = i + 1, VenueId = "punk-pub", Date = new GameDate(i), Capacity = 100 });
            return s;
        }

        private double ReactAfter(int gigs, Crowd crowd, SongPerformance perf) => Reception.React(_world, After(gigs), crowd, perf, 3).Reaction;

        private static Crowd Punk() => CrowdOf("punk-pub", ("punk", CrowdGroup.Local, 100));
        private static Crowd Folk() => CrowdOf("folk-room", ("folk", CrowdGroup.Local, 100));

        private void Know(LibrarySong song, string scene, int fans, double known, double attachment)
        {
            _state.Fans[scene] = new SceneFans { Casual = fans };
            _state.ReputationOf(song.Key).Scenes[scene] = new SceneSongMemory { Known = known, Attachment = attachment, Evidence = 3 };
        }

        [Test]
        public void SameSongLandsBetterWithPunkThanFolkAndViceVersa()
        {
            Assert.That(React(Punk(), Perf(TestWorld.Loud)), Is.GreaterThan(React(Folk(), Perf(TestWorld.Loud)) + 0.2));
            Assert.That(React(Folk(), Perf(TestWorld.Quiet)), Is.GreaterThan(React(Punk(), Perf(TestWorld.Quiet)) + 0.2));
        }

        [Test]
        public void SomeNightsAreBetterThanOthersForTheWholeSet()
        {
            // 12-29: the same set in the same room swings night to night, every song together.
            _world.Tuning.Reception.GigSwing = 0.12;
            var crowd = Punk();
            var nights = new List<double>();
            for (int day = 10; day < 40; day++)
            {
                _state.Today = new GameDate(day);
                nights.Add(React(crowd, Perf(TestWorld.Loud)) + React(crowd, Perf(TestWorld.Hook)));
            }

            Assert.That(nights.Max() - nights.Min(), Is.GreaterThan(0.2));
        }

        [Test]
        public void SongChoiceMattersMoreThanExecution()
        {
            var goodFitAt82 = React(Punk(), Perf(TestWorld.Loud, pct: 0.82));
            var badFitFc = React(Punk(), Perf(TestWorld.Quiet, pct: 1.0, fc: true));
            TestContext.WriteLine("good fit @82% = " + goodFitAt82 + ", bad fit FC = " + badFitFc);
            Assert.That(goodFitAt82, Is.GreaterThan(badFitFc));
        }

        [Test]
        public void ExecutionMovesReactionModeratelyBothWays()
        {
            // an established band: a new band's good playing counts for more (below)
            double fc = ReactAfter(12, Punk(), Perf(TestWorld.Middle, pct: 1, fc: true));
            double p80 = ReactAfter(12, Punk(), Perf(TestWorld.Middle, pct: 0.82));
            double below = ReactAfter(12, Punk(), Perf(TestWorld.Middle, pct: 0.6));
            double rough = ReactAfter(12, Punk(), Perf(TestWorld.Middle, SlotOutcome.Rough, 0.3));
            Assert.That(fc, Is.GreaterThan(p80));
            Assert.That(p80, Is.GreaterThan(below));
            Assert.That(below, Is.GreaterThan(rough));
            Assert.That(fc - rough, Is.InRange(0.3, 0.5));
            Assert.That(fc - p80, Is.InRange(0.15, 0.25));
        }

        private double Exec(double pct, bool fc = false) =>
            Reception.ExecutionOf(_world.Tuning.Reception.Execution, Perf(TestWorld.Middle, pct: pct, fc: fc));

        [Test]
        public void ExecutionFollowsTheApprovedCurve()
        {
            Assert.That(Exec(0.5), Is.EqualTo(-0.15).Within(1e-9), "held below 70%");
            Assert.That(Exec(0.70), Is.EqualTo(-0.15).Within(1e-9));
            Assert.That(Exec(0.85), Is.EqualTo(-0.03).Within(1e-9));
            Assert.That(Exec(0.90), Is.EqualTo(0.01).Within(1e-9));
            Assert.That(Exec(0.93), Is.EqualTo(0.034).Within(1e-9));
            Assert.That(Exec(0.97), Is.EqualTo(0.066).Within(1e-9));
            Assert.That(Exec(1.00), Is.EqualTo(0.09).Within(1e-9));
        }

        [Test]
        public void ExecutionCurveIsMonotonic()
        {
            double last = double.NegativeInfinity;
            for (int i = 0; i <= 1000; i++)
            {
                double e = Exec(i / 1000.0);
                Assert.That(e, Is.GreaterThanOrEqualTo(last), "at " + i / 10.0 + "%");
                last = e;
            }
        }

        [Test]
        public void ExecutionHasNoJumps()
        {
            // 94.9% and 95.0% get about the same reception; no step anywhere on the curve.
            Assert.That(Math.Abs(Exec(0.950) - Exec(0.949)), Is.LessThan(0.001));
            Assert.That(Math.Abs(React(Punk(), Perf(TestWorld.Middle, pct: 0.950)) - React(Punk(), Perf(TestWorld.Middle, pct: 0.949))), Is.LessThan(0.002));
            for (int i = 0; i < 1000; i++) Assert.That(Exec((i + 1) / 1000.0) - Exec(i / 1000.0), Is.LessThan(0.0011), "at " + i / 10.0 + "%");
        }

        [Test]
        public void FullComboBonusAppliesOnTopOfTheCurve()
        {
            var t = _world.Tuning.Reception.Execution;
            Assert.That(Exec(1.0, fc: true), Is.EqualTo(t.Fc));
            Assert.That(Exec(1.0, fc: true), Is.GreaterThan(Exec(1.0)), "an FC beats a perfect percent without one");
            Assert.That(React(Punk(), Perf(TestWorld.Middle, pct: 1.0, fc: true)), Is.GreaterThan(React(Punk(), Perf(TestWorld.Middle, pct: 1.0))));
            // Still modest: an FC is noticeable, never a different league from 97%.
            Assert.That(Exec(1.0, fc: true) - Exec(0.97), Is.LessThan(0.07));
            // Rough or slowed costs the same whatever the percent or combo.
            Assert.That(Reception.ExecutionOf(t, Perf(TestWorld.Middle, SlotOutcome.Rough, 1.0, true)), Is.EqualTo(t.RoughOrSlowed));
        }

        [Test]
        public void NinetyThreeVersusNinetySevenIsNoticeableNotDecisive()
        {
            double gap = ReactAfter(12, Punk(), Perf(TestWorld.Middle, pct: 0.97)) - ReactAfter(12, Punk(), Perf(TestWorld.Middle, pct: 0.93));
            Assert.That(gap, Is.InRange(0.02, 0.05));
        }

        [Test]
        public void ANewBandsGoodPlayingCountsDoubleThenFades()
        {
            var e = _world.Tuning.Reception.Execution;
            Assert.That(Enumerable.Range(0, 14).Select(g => Reception.NewBandBoost(e, g)),
                Is.EqualTo(new[] { 1, 1, 1, 1, 1, 1, 6 / 7.0, 5 / 7.0, 4 / 7.0, 3 / 7.0, 2 / 7.0, 1 / 7.0, 0, 0 }).Within(1e-9));

            var fc = Perf(TestWorld.Middle, pct: 1, fc: true);
            double extra = React(Punk(), fc) - ReactAfter(12, Punk(), fc);
            Assert.That(extra, Is.EqualTo(e.Fc).Within(1e-9), "a full combo's execution counts twice at a first gig");

            var rough = Perf(TestWorld.Middle, SlotOutcome.Rough, 0.3);
            Assert.That(React(Punk(), rough), Is.EqualTo(ReactAfter(12, Punk(), rough)).Within(1e-9), "mistakes never count extra");
        }

        [Test]
        public void SlowedCountsAsRough()
        {
            var crowd = Punk();
            Assert.That(React(crowd, Perf(TestWorld.Loud, SlotOutcome.Slowed)), Is.EqualTo(React(crowd, Perf(TestWorld.Loud, SlotOutcome.Rough))));
        }

        [Test]
        public void SkipGivesTheFixedReactionWhateverTheFit()
        {
            var t = _world.Tuning.Reception;
            foreach (var song in new[] { TestWorld.Loud, TestWorld.Quiet })
            foreach (var crowd in new[] { Punk(), Folk() })
            {
                var r = Reception.React(_world, _state, crowd, Perf(song, SlotOutcome.Skipped), 4);
                Assert.That(r.Reaction, Is.EqualTo(t.SkipReaction));
                Assert.That(r.Minutes, Is.EqualTo(t.SkipMinutes));
                Assert.That(r.Segments.All(s => s.Total == t.SkipReaction && s.Familiar == 0), Is.True);
            }
        }

        [Test]
        public void NotReachedThrows()
        {
            Assert.Throws<InvalidOperationException>(() => React(Punk(), Perf(TestWorld.Loud, SlotOutcome.NotReached)));
        }

        [Test]
        public void KnownAndLovedHelpsKnownAndUnlovedGivesAboutNothingKnownAndDislikedHurts()
        {
            var crowd = CrowdOf("punk-pub", ("punk", CrowdGroup.Casual, 50));
            var perf = Perf(TestWorld.Loud);
            _state.Fans["punk"] = new SceneFans { Casual = 100 };
            double unknown = React(crowd, perf);

            Know(TestWorld.Loud, "punk", 100, 100, 0.8);
            double loved = React(crowd, perf);
            Know(TestWorld.Loud, "punk", 100, 100, 0.0);
            double unloved = React(crowd, perf);
            Know(TestWorld.Loud, "punk", 100, 100, -0.8);
            double disliked = React(crowd, perf);

            Assert.That(loved, Is.GreaterThan(unknown + 0.15));
            // unknown also loses the new-material penalty (0.06) plus wRecog (0.03); nothing comes from attachment
            Assert.That(unloved - unknown, Is.InRange(0.0, 0.1));
            Assert.That(loved - unloved, Is.GreaterThan(0.15));
            Assert.That(disliked, Is.LessThan(unknown));
        }

        [Test]
        public void BaseExcludesFamiliarity()
        {
            Know(TestWorld.Loud, "punk", 100, 100, 0.8);
            var r = Reception.React(_world, _state, CrowdOf("punk-pub", ("punk", CrowdGroup.Casual, 50)), Perf(TestWorld.Loud), 3);
            Assert.That(r.Segments[0].Familiar, Is.GreaterThan(0));
            Assert.That(r.Segments[0].Total, Is.EqualTo(r.Segments[0].Base + r.Segments[0].Familiar).Within(1e-9));
        }

        [Test]
        public void RecognitionIsCappedAndZeroWithoutFans()
        {
            var crowd = CrowdOf("punk-pub", ("punk", CrowdGroup.Casual, 10));
            _state.ReputationOf(TestWorld.Loud.Key).Scenes["punk"] = new SceneSongMemory { Known = 50, Attachment = 1 };
            double noFans = Reception.React(_world, _state, crowd, Perf(TestWorld.Loud), 3).Segments[0].Familiar;
            Assert.That(noFans, Is.EqualTo(0));
            _state.Fans["punk"] = new SceneFans { Casual = 10 };
            double capped = Reception.React(_world, _state, crowd, Perf(TestWorld.Loud), 3).Segments[0].Familiar;
            Assert.That(capped, Is.EqualTo(_world.Tuning.Reception.WRecog + _world.Tuning.Reception.WAttach).Within(1e-9));
        }

        [Test]
        public void LocalsGetNoFamiliarityEvenForAKnownSong()
        {
            Know(TestWorld.Loud, "punk", 100, 100, 0.9);
            var r = Reception.React(_world, _state, CrowdOf("punk-pub", ("punk", CrowdGroup.Local, 50)), Perf(TestWorld.Loud), 3);
            Assert.That(r.Segments[0].Familiar, Is.EqualTo(0));
        }

        [Test]
        public void DevotedFansWarmUp()
        {
            var devoted = Reception.React(_world, _state, CrowdOf("punk-pub", ("punk", CrowdGroup.Devoted, 10)), Perf(TestWorld.Loud), 3).Segments[0];
            var casual = Reception.React(_world, _state, CrowdOf("punk-pub", ("punk", CrowdGroup.Casual, 10)), Perf(TestWorld.Loud), 3).Segments[0];
            Assert.That(devoted.Total - casual.Total, Is.EqualTo(_world.Tuning.Reception.DevotedWarmth).Within(1e-9));
        }

        [Test]
        public void UnknownSongsHurtMoreWithALowAppetiteScene()
        {
            // pop appetite 0.3 (wants hits), folk 0.55: compare the same Middle song (fit ~0 in both)
            double pop = React(CrowdOf("pop-bar", ("pop", CrowdGroup.Local, 100)), Perf(TestWorld.Middle));
            double folk = React(CrowdOf("folk-room", ("folk", CrowdGroup.Local, 100)), Perf(TestWorld.Middle));
            var w = _world.Tuning.Reception.WNew;
            double expectedGap = w * (0.55 - 0.3);
            double fitGap = _world.Tuning.Reception.WFit * (Fit.Of(_world.Songs.Profile(TestWorld.Middle), _world.Scene("folk")) - Fit.Of(_world.Songs.Profile(TestWorld.Middle), _world.Scene("pop")));
            // noise is +-0.05 per segment, so allow for it
            Assert.That(folk - pop, Is.EqualTo(expectedGap + fitGap).Within(0.1 + 1e-9));
            // and the penalty term itself is bigger for the low-appetite scene
            Assert.That(1 - _world.Scene("pop").NewMaterialAppetite, Is.GreaterThan(1 - _world.Scene("folk").NewMaterialAppetite));
        }

        [Test]
        public void NewMaterialPenaltyShrinksWithRecognition()
        {
            var crowd = CrowdOf("pop-bar", ("pop", CrowdGroup.Casual, 40));
            _state.Fans["pop"] = new SceneFans { Casual = 100 };
            double unknown = Reception.React(_world, _state, crowd, Perf(TestWorld.Hook), 3).Segments[0].Base;
            _state.ReputationOf(TestWorld.Hook.Key).Scenes["pop"] = new SceneSongMemory { Known = 100, Attachment = 0 };
            double known = Reception.React(_world, _state, crowd, Perf(TestWorld.Hook), 3).Segments[0].Base;
            Assert.That(known - unknown, Is.EqualTo(0.15 * (1 - 0.3)).Within(1e-9));
        }

        [Test]
        public void FriendsReactWarmlyAndKnowEverything()
        {
            var friends = CrowdOf(null, ("", CrowdGroup.Friends, 10));
            friends.Segments[0].SceneId = null;
            var r = Reception.React(_world, _state, friends, Perf(TestWorld.Middle), 3).Segments[0];
            Assert.That(r.Familiar, Is.EqualTo(0));
            var local = Reception.React(_world, _state, CrowdOf("pop-bar", ("pop", CrowdGroup.Local, 10)), Perf(TestWorld.Middle), 3).Segments[0];
            // friends: no new-material penalty and +warmth, so clearly warmer than a local crowd for a neutral song
            Assert.That(r.Base, Is.GreaterThan(local.Base));
        }

        [Test]
        public void DifferentSeedsChangeResonanceSameSeedNeverRerolls()
        {
            var crowd = Punk();
            var perf = Perf(TestWorld.Middle);
            double a1 = React(crowd, perf);
            double a2 = React(crowd, perf);
            Assert.That(a2, Is.EqualTo(a1));

            var songs = new[] { TestWorld.Loud, TestWorld.Quiet, TestWorld.Hook, TestWorld.Twisty, TestWorld.Middle };
            var tuning = _world.Tuning.Reception.Resonance;
            int differing = songs.Count(s => Resonance.Live(1, s.Key, tuning) != Resonance.Live(2, s.Key, tuning));
            Assert.That(differing, Is.GreaterThanOrEqualTo(4));

            var other = _state.Clone();
            other.Seed = 9999;
            var diff = Reception.React(_world, other, crowd, perf, 3).Reaction;
            Assert.That(diff, Is.Not.EqualTo(a1));
        }

        [Test]
        public void ReactDoesNotChangeStateOrCrowd()
        {
            var crowd = Punk();
            Know(TestWorld.Loud, "punk", 100, 50, 0.3);
            var before = _state.ToJson();
            Reception.React(_world, _state, crowd, Perf(TestWorld.Loud), 3);
            Assert.That(_state.ToJson(), Is.EqualTo(before));
            Assert.That(crowd.Segments.Count, Is.EqualTo(1));
        }

        [Test]
        public void ReactionIsTheHeadcountWeightedMeanAndClamped()
        {
            var crowd = CrowdOf("mixed-club", ("punk", CrowdGroup.Local, 90), ("folk", CrowdGroup.Local, 10));
            var r = Reception.React(_world, _state, crowd, Perf(TestWorld.Loud), 3);
            double expected = (r.Segments[0].Total * 90 + r.Segments[1].Total * 10) / 100;
            Assert.That(r.Reaction, Is.EqualTo(expected).Within(1e-9));
            Assert.That(r.Breakdown, Is.Not.Null);
            Assert.That(r.Minutes, Is.EqualTo(3));
            Assert.That(r.Reaction, Is.InRange(-1, 1));
        }

        [Test]
        public void RepertoireEntrySongIsUsedWhenAdopted()
        {
            var twin = TestWorld.Lib("loud", "Whoever", "Whatever", "country", 100);
            _state.Repertoire["loud"] = new RepertoireEntry { Song = twin };
            // The rated key still resolves by key, so the profile equals the rated Loud.
            Assert.That(React(Punk(), Perf(TestWorld.Loud)), Is.GreaterThan(React(Folk(), Perf(TestWorld.Loud))));
        }

        // ---- Simulate ----

        private RepertoireEntry EntryWith(params (double pct, bool fc)[] results)
        {
            var e = new RepertoireEntry { Song = TestWorld.Loud };
            foreach (var r in results) e.Recent.Add(new ManualResult { Percent = r.pct, FullCombo = r.fc });
            e.BestPercent = results.Length == 0 ? 0 : results.Max(r => r.pct);
            return e;
        }

        [Test]
        public void SimulateWithoutResultsThrows()
        {
            Assert.Throws<InvalidOperationException>(() => Reception.Simulate(_world, _state, EntryWith()));
        }

        [Test]
        public void SimulatedNeverAboveBestManualResult()
        {
            var entry = EntryWith((0.80, false), (0.82, false), (0.81, false));
            for (int day = 0; day < 200; day++)
            {
                _state.Today = new GameDate(day);
                var p = Reception.Simulate(_world, _state, entry);
                Assert.That(p.Outcome, Is.EqualTo(SlotOutcome.Simulated));
                Assert.That(p.Percent, Is.LessThanOrEqualTo(entry.BestPercent));
                Assert.That(p.Percent, Is.InRange(0, 1));
            }
        }

        [Test]
        public void SimulatedCatchesUpAfterEarlyBadAttempts()
        {
            var early = EntryWith((0.55, false), (0.60, false));
            var later = EntryWith((0.55, false), (0.60, false), (0.93, false), (0.94, false), (0.92, false), (0.93, false), (0.94, false));
            double avgEarly = 0, avgLater = 0;
            for (int day = 0; day < 100; day++)
            {
                _state.Today = new GameDate(day);
                avgEarly += Reception.Simulate(_world, _state, early).Percent;
                avgLater += Reception.Simulate(_world, _state, later).Percent;
            }

            Assert.That(avgEarly / 100, Is.LessThan(0.62));
            Assert.That(avgLater / 100, Is.GreaterThan(0.90));
        }

        [Test]
        public void SimulatedFullComboNeedsEnoughFcsInTheWindow()
        {
            Assert.That(Reception.Simulate(_world, _state, EntryWith((1, true), (0.96, false), (0.96, false))).FullCombo, Is.False);
            Assert.That(Reception.Simulate(_world, _state, EntryWith((1, true), (0.96, false), (1, true))).FullCombo, Is.True);
        }

        [Test]
        public void SimulateIsDeterministicPerDay()
        {
            var e = EntryWith((0.9, false), (0.9, false), (0.9, false));
            Assert.That(Reception.Simulate(_world, _state, e).Percent, Is.EqualTo(Reception.Simulate(_world, _state, e).Percent));
        }

        // ---- Gig reaction ----

        private static SongReaction SR(double reaction, double minutes) => new SongReaction { Reaction = reaction, Minutes = minutes };

        [Test]
        public void GigReactionIsWeightedByLength()
        {
            var songs = new List<SongReaction> { SR(0.8, 6), SR(0.0, 2) };
            Assert.That(Reception.GigReaction(_world, songs, 40, 40), Is.EqualTo(0.6).Within(1e-9));
        }

        [Test]
        public void ShortSetGetsThePenalty()
        {
            var songs = new List<SongReaction> { SR(0.5, 5) };
            double full = Reception.GigReaction(_world, songs, 30, 40);
            double shortSet = Reception.GigReaction(_world, songs, 29, 40, out var bd);
            Assert.That(full - shortSet, Is.EqualTo(_world.Tuning.Reception.ShortSetPenalty).Within(1e-9));
            Assert.That(bd.Find("momentum").Value, Is.EqualTo(0));
            Assert.That(bd.Value, Is.EqualTo(shortSet));
        }

        [Test]
        public void SkippedSongWeighsOneMinuteInTheGig()
        {
            var crowd = Punk();
            var good = Reception.React(_world, _state, crowd, Perf(TestWorld.Loud), 10);
            var skip = Reception.React(_world, _state, crowd, Perf(TestWorld.Loud, SlotOutcome.Skipped), 10);
            double g = Reception.GigReaction(_world, new[] { good, skip }, 40, 40);
            double expected = (good.Reaction * 10 + skip.Reaction * 1) / 11;
            Assert.That(g, Is.EqualTo(expected).Within(1e-9));
        }
    }
}
