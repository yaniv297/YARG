using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>The gig night screen: the set told song by song, the feed and the vibe. It only shows; the gig's result never changes.</summary>
    public class GigNightTests
    {
        private Career _career;

        [SetUp]
        public void Setup() => _career = TestWorld.Career();

        private CareerState ToGigDay(CareerState s, string venue)
        {
            var o = _career.RequestBooking(s, venue, _career.BookingDates(s, venue).First());
            Assert.That(o.Value.Accepted, Is.True, venue + " should accept");
            s = o.State;
            for (int i = 0; i < 60 && _career.GigToday(s) == null; i++) s = _career.Continue(s).State;
            Assert.That(_career.GigToday(s), Is.Not.Null);
            return s;
        }

        /// <summary>A gig day where "loud" and "hook" can be simulated, and "quiet" and "middle" are played.</summary>
        private (CareerState state, GigPlan plan, RawSlotResult[] manual) SimNight()
        {
            var s = ToGigDay(TestWorld.NewBand(_career, 42, TestWorld.Loud, TestWorld.Quiet, TestWorld.Hook, TestWorld.Middle), "punk-pub");
            var first = new GigPlan { BookingId = _career.GigToday(s).Id };
            first.Slots.Add(new SlotPlan { SongKey = "loud", Mode = SlotMode.Play });
            first.Slots.Add(new SlotPlan { SongKey = "hook", Mode = SlotMode.Play });
            s = _career.PlayGig(s, first, new[]
            {
                new RawSlotResult { SongKey = "loud", BestHumanPercent = 1.0, BestHumanFullCombo = true },
                new RawSlotResult { SongKey = "hook", BestHumanPercent = 1.0, BestHumanFullCombo = true },
            }, false).State; // both mastered and debuted
            s = ToGigDay(s, "pop-bar");

            var plan = new GigPlan { BookingId = _career.GigToday(s).Id };
            plan.Slots.Add(new SlotPlan { SongKey = "loud", Mode = SlotMode.Sim });
            plan.Slots.Add(new SlotPlan { SongKey = "quiet", Mode = SlotMode.Play });
            plan.Slots.Add(new SlotPlan { SongKey = "hook", Mode = SlotMode.Sim });
            plan.Slots.Add(new SlotPlan { SongKey = "middle", Mode = SlotMode.Play });
            return (s, plan, new[] { new RawSlotResult { SongKey = "quiet", BestHumanPercent = 0.88 }, new RawSlotResult { SongKey = "middle", BestHumanPercent = 0.7, RealFail = true } });
        }

        [Test]
        public void ASimulatedSongIsToldAsTheGigWillCountIt()
        {
            var (s, plan, manual) = SimNight();
            var night = _career.GigNight(s, plan);
            var gig = _career.PlayGig(s, plan, manual, false).Value;

            Assert.That(night.Select(n => n.SongKey), Is.EqualTo(plan.Slots.Select(p => p.SongKey)));
            foreach (int i in new[] { 0, 2 })
            {
                Assert.That(night[i].Tonight, Is.Not.Null, night[i].SongKey);
                Assert.That(night[i].Tonight.Outcome, Is.EqualTo(SlotOutcome.Simulated));
                Assert.That(night[i].Tonight.Band, Is.EqualTo(Words.ReactionBandOf(_career.World.Tuning.Words, gig.Slots[i].Reaction.Reaction)), night[i].SongKey);
                Assert.That(night[i].Tonight.Words, Is.Not.Empty);
            }

            Assert.That(night[1].Tonight, Is.Null, "a played song is only told once it's been played");
            var played = _career.HowItWentDown(s, plan.BookingId, manual[0]);
            Assert.That(played.Band, Is.EqualTo(Words.ReactionBandOf(_career.World.Tuning.Words, gig.Slots[1].Reaction.Reaction)));
        }

        [Test]
        public void TellingTheNightLeavesTheGigsResultExactlyAsItWas()
        {
            var (s, plan, manual) = SimNight();
            string before = s.ToJson();
            var untold = _career.PlayGig(s.Clone(), plan, manual, false);

            var night = _career.GigNight(s, plan);
            foreach (var song in night)
            {
                GigNightWords.Start(s, plan.BookingId, song.SongKey, song.Position == 1, song.Mode == SlotMode.Play, null);
                GigNightWords.During(s, plan.BookingId, song.SongKey, song.Tonight?.Band, null);
                GigNightWords.End(s, plan.BookingId, song.SongKey, song.Tonight?.Band, null);
            }

            _career.HowItWentDown(s, plan.BookingId, manual[0]);
            GigVibe.Through(night.Select(n => n.Tonight?.Band).ToList());
            Assert.That(s.ToJson(), Is.EqualTo(before), "telling the night must not touch the state");

            var told = _career.PlayGig(s, plan, manual, false);
            Assert.That(told.State.ToJson(), Is.EqualTo(untold.State.ToJson()));
            Assert.That(told.Value.Breakdown.ToString(), Is.EqualTo(untold.Value.Breakdown.ToString()));
            Assert.That(told.Value.Reaction, Is.EqualTo(untold.Value.Reaction));
        }

        [Test]
        public void ASongThatCantBeSimulatedOrNoGigTodayIsNotTold()
        {
            var s = ToGigDay(TestWorld.NewBand(_career), "punk-pub");
            Assert.That(_career.HowItWillGoDown(s, _career.GigToday(s).Id, "loud"), Is.Null, "not mastered yet");
            Assert.That(_career.HowItWillGoDown(s, 999, "loud"), Is.Null);
            Assert.That(_career.HowItWillGoDown(s, _career.GigToday(s).Id, "no-such-song"), Is.Null);
        }

        [Test]
        public void TheFeedReadsTheSameEveryTimeAndFollowsTheCrowd()
        {
            var (s, plan, _) = SimNight();
            for (int b = 0; b < GigNightWordTemplates.During.Length; b++)
            {
                var band = (ReactionBand) b;
                string a = GigNightWords.During(s, plan.BookingId, "loud", band, null);
                Assert.That(GigNightWords.During(s, plan.BookingId, "loud", band, null), Is.EqualTo(a));
                Assert.That(GigNightWordTemplates.During[b], Does.Contain(a));
                Assert.That(GigNightWordTemplates.End[b], Does.Contain(GigNightWords.End(s, plan.BookingId, "loud", band, null)));
            }

            Assert.That(GigNightWords.End(s, plan.BookingId, "loud", null, null), Is.Null);
            Assert.That(GigNightWordTemplates.DuringUnknown, Does.Contain(GigNightWords.During(s, plan.BookingId, "loud", null, null)));
            Assert.That(GigNightWordTemplates.Opener, Does.Contain(GigNightWords.Start(s, plan.BookingId, "loud", true, false, null)));
            Assert.That(GigNightWordTemplates.YourTurn, Does.Contain(GigNightWords.Start(s, plan.BookingId, "quiet", false, true, null)));
            Assert.That(GigNightWordTemplates.Start, Does.Contain(GigNightWords.Start(s, plan.BookingId, "hook", false, false, null)));
        }

        [Test]
        public void TheFeedHasALineForEveryBand()
        {
            int bands = System.Enum.GetValues(typeof(ReactionBand)).Length;
            Assert.That(GigNightWordTemplates.During, Has.Length.EqualTo(bands));
            Assert.That(GigNightWordTemplates.End, Has.Length.EqualTo(bands));
            foreach (var pool in GigNightWordTemplates.During.Concat(GigNightWordTemplates.End))
                Assert.That(pool, Is.Not.Empty);
        }

        [Test]
        public void TheVibeGoesUpWithGoodSongsAndDownWithBadOnes()
        {
            double up = GigVibe.After(GigVibe.Start, new List<ReactionBand?>(), ReactionBand.Storm);
            double down = GigVibe.After(GigVibe.Start, new List<ReactionBand?>(), ReactionBand.Lost);
            Assert.That(up, Is.GreaterThan(GigVibe.Start));
            Assert.That(down, Is.LessThan(GigVibe.Start));
            Assert.That(GigVibe.After(0.5, new List<ReactionBand?>(), null), Is.EqualTo(0.5), "an untold song leaves it be");

            foreach (var levels in new[]
            {
                GigVibe.Through(Enumerable.Repeat((ReactionBand?) ReactionBand.Storm, 12).ToList()),
                GigVibe.Through(Enumerable.Repeat((ReactionBand?) ReactionBand.Lost, 12).ToList()),
            })
                Assert.That(levels, Has.All.InRange(0.0, 1.0));
        }

        [Test]
        public void ADudAfterTwoStrongSongsHurtsLessThanADudOpener()
        {
            var afterTwo = GigVibe.Through(new List<ReactionBand?> { ReactionBand.Storm, ReactionBand.Storm, ReactionBand.Poor });
            double dropAfterTwo = afterTwo[1] - afterTwo[2];
            double dropAsOpener = GigVibe.Start - GigVibe.Through(new List<ReactionBand?> { ReactionBand.Poor })[0];
            Assert.That(dropAfterTwo, Is.LessThan(dropAsOpener));
        }

        [Test]
        public void TheVibeWordGoesFromColdToHot()
        {
            Assert.That(GigVibe.Words(0), Is.EqualTo(GigNightWordTemplates.VibeLevels.First()));
            Assert.That(GigVibe.Words(1), Is.EqualTo(GigNightWordTemplates.VibeLevels.Last()));
            Assert.That(GigVibe.Words(-3), Is.EqualTo(GigNightWordTemplates.VibeLevels.First()));
        }
    }
}
