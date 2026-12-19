using System.Linq;
using System.Text.RegularExpressions;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>The rules that came out of Yaniv's first playtest (2026-12-17).</summary>
    public class PlaytestTests
    {
        private static readonly Regex Banned = new Regex(@"\b(landed|land|room|moment|electric|testament|palpable|unforgettable)\b|[\u2013\u2014]|\d", RegexOptions.IgnoreCase);

        [Test]
        public void GoldStarsMasterASongAndNinetyEightThenNinetyDoToo()
        {
            var t = new Tuning().Mastery;
            Assert.That(RepertoireRules.PointsFor(SlotOutcome.Performed, 0.97, false, t, true), Is.GreaterThanOrEqualTo(t.MasteredAt));
            Assert.That(RepertoireRules.PointsFor(SlotOutcome.Rough, 0.97, false, t, true), Is.EqualTo(0), "not when it fell apart");
            Assert.That(RepertoireRules.PointsFor(SlotOutcome.Performed, 0.98, false, t) + RepertoireRules.PointsFor(SlotOutcome.Performed, 0.9, false, t), Is.GreaterThanOrEqualTo(t.MasteredAt));
        }

        [Test]
        public void FriendsAreThereFromTheStartAndDriftAway()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c, 7).Clone();
            Assert.That(c.FriendsNow(s), Is.EqualTo(c.Tuning.Start.Friends));
            // They stay fans for good: only their turnout fades (Attendance), so the count doesn't move.
            s.FriendsGigs = c.Tuning.Start.FriendsFadeAfterGigs + 3;
            Assert.That(c.FriendsNow(s), Is.EqualTo(c.Tuning.Start.Friends));
        }

        [Test]
        public void ThereIsNoMerchUntilShirtsAreMade()
        {
            var tuning = new Tuning();
            var world = TestWorld.Build(tuning);
            tuning.Money.ShirtsCost = 100;
            var c = new Career(world);
            var s = TestWorld.NewBand(c, 7);
            Assert.That(c.HasMerch(s), Is.False);
            var made = c.MakeShirts(s).State;
            Assert.That(c.HasMerch(made), Is.True);
            Assert.That(made.Funds, Is.EqualTo(s.Funds - 100));
            Assert.That(CareerState.FromJson(made.ToJson()).ShirtsMadeOn, Is.EqualTo(made.ShirtsMadeOn), "it's saved");
        }

        [Test]
        public void LettersComeNowAndThenKeepToTheVoiceAndChangeNothingElse()
        {
            CareerState Run(bool on)
            {
                var tuning = new Tuning();
                var world = TestWorld.Build(tuning);
                tuning.Letters.Enabled = on;
                var c = new Career(world);
                var s = TestWorld.NewBand(c, 99);
                for (int i = 0; i < 40; i++) s = c.Continue(s).State;
                return s;
            }

            var with = Run(true);
            var without = Run(false);
            var letters = with.Inbox.Where(m => m.Kind == "letter").ToList();
            Assert.That(letters.Count, Is.InRange(5, 40));
            Assert.That(with.Inbox.Select(m => m.Id), Is.Unique);
            foreach (var m in letters) Assert.That(Banned.IsMatch((m.Title + " " + m.Body).Replace("folk-room", "")), Is.False, m.Title + ": " + m.Body);
            with.Inbox.RemoveAll(m => m.Kind == "letter");
            Assert.That(with.ToJson(), Is.EqualTo(without.ToJson()));
        }
    }
}
