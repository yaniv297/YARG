using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>The score screen's words between songs: the crowd's reaction and the mastery a play brings, told before the gig is worked out.</summary>
    public class SongTonightTests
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

        [Test]
        public void TheCrowdLineAfterEachSongIsTheReactionTheGigWillCount()
        {
            var s = ToGigDay(TestWorld.NewBand(_career), "punk-pub");
            var results = new[]
            {
                new RawSlotResult { SongKey = "loud", BestHumanPercent = 0.99, BestHumanFullCombo = true },
                new RawSlotResult { SongKey = "quiet", BestHumanPercent = 0.62, RealFail = true },
                new RawSlotResult { SongKey = "hook", BestHumanPercent = 0.91 },
            };
            int bookingId = _career.GigToday(s).Id;
            var told = results.Select(r => _career.HowItWentDown(s, bookingId, r)).ToList();

            var plan = new GigPlan { BookingId = bookingId };
            plan.Slots.AddRange(results.Select(r => new SlotPlan { SongKey = r.SongKey, Mode = SlotMode.Play }));
            var gig = _career.PlayGig(s, plan, results, false).Value;

            for (int i = 0; i < results.Length; i++)
            {
                Assert.That(told[i], Is.Not.Null);
                Assert.That(told[i].Outcome, Is.EqualTo(gig.Slots[i].Performance.Outcome));
                Assert.That(told[i].Band, Is.EqualTo(Words.ReactionBandOf(_career.World.Tuning.Words, gig.Slots[i].Reaction.Reaction)), results[i].SongKey);
                Assert.That(told[i].Words, Is.Not.Empty);
            }
        }

        [Test]
        public void NoCrowdLineWithoutAGigToday()
        {
            var s = TestWorld.NewBand(_career);
            Assert.That(_career.HowItWentDown(s, 999, new RawSlotResult { SongKey = "loud", BestHumanPercent = 0.9 }), Is.Null);
        }

        [Test]
        public void TheProjectedMasteryIsWhatTheGigGives()
        {
            var s = ToGigDay(TestWorld.NewBand(_career), "punk-pub");
            var t = _career.World.Tuning;
            var raw = new RawSlotResult { SongKey = "loud", BestHumanPercent = 0.92 };
            var change = RepertoireRules.Projected(s, raw, t, true);
            var gig = _career.PlayGig(s, new GigPlan { BookingId = _career.GigToday(s).Id, Slots = { new SlotPlan { SongKey = "loud", Mode = SlotMode.Play }, new SlotPlan { SongKey = "hook", Mode = SlotMode.Play } } },
                new[] { raw, new RawSlotResult { SongKey = "hook", BestHumanPercent = 0.9 } }, false);

            Assert.That(change.Gained, Is.EqualTo(gig.Value.Slots[0].MasteryGained));
            Assert.That(change.After, Is.EqualTo(gig.State.Repertoire["loud"].MasteryPoints));
            Assert.That(change.Stage, Is.EqualTo(RepertoireRules.StageOf(gig.State.Repertoire["loud"].MasteryPoints, true, t)));
        }

        [Test]
        public void StagesGoFromNewThroughLearningToMastered()
        {
            var t = _career.World.Tuning;
            int needed = t.Mastery.MasteredAt;
            Assert.That(RepertoireRules.StageOf(0, false, t), Is.EqualTo(MasteryStage.New));
            Assert.That(RepertoireRules.StageOf(0, true, t), Is.EqualTo(MasteryStage.Learning));
            Assert.That(RepertoireRules.StageOf(needed - 1, false, t), Is.EqualTo(MasteryStage.Learning));
            Assert.That(RepertoireRules.StageOf(needed, false, t), Is.EqualTo(MasteryStage.Mastered));

            var change = RepertoireRules.Change(SlotOutcome.Performed, needed - 10, 40, true, true, t);
            Assert.That(change.JustMastered, Is.True);
            Assert.That(change.Gained, Is.EqualTo(40));
            Assert.That(RepertoireRules.Change(SlotOutcome.Performed, needed, 40, true, true, t).JustMastered, Is.False);
        }
    }
}
