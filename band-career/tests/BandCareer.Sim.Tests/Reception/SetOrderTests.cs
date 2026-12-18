using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>V4 set order (SetOrder.cs): the opener, the closer, momentum and crowd pacing move the gig a little.</summary>
    public class SetOrderTests
    {
        private World _world;
        private SetOrderTuning T => _world.Tuning.Reception.SetOrder;

        [SetUp]
        public void SetUp()
        {
            _world = TestWorld.Build();
            _world.Scene("punk").Pacing = new ScenePacing { EnjoysRun = SetOrder.Loud, TiresOfRun = SetOrder.Quiet, TiresAfter = 1, Closer = new Dictionary<string, double> { ["energy"] = 1 } };
            _world.Scene("folk").Pacing = new ScenePacing { EnjoysRun = SetOrder.Quiet, TiresOfRun = SetOrder.Loud, TiresAfter = 3, Closer = new Dictionary<string, double> { ["intimacy"] = 1 } };
        }

        private static SongReaction SR(double reaction, double minutes = 4) => new SongReaction { Reaction = reaction, Minutes = minutes, Outcome = SlotOutcome.Performed };

        private SetOrderResult Work(IEnumerable<double> reactions, Dictionary<string, double> shares = null, IList<string> songs = null)
        {
            var list = reactions.Select(r => SR(r)).ToList();
            var profiles = songs?.Select(k => _world.Songs.Profile(k)).ToList();
            return SetOrder.Work(_world, shares, list, profiles, true);
        }

        private double Gig(params double[] reactions) => Work(reactions).Total;

        [Test]
        public void AStrongOpenerBeatsAWeakOneWithTheSameSongs()
        {
            double strongFirst = Gig(0.6, 0.3, 0.3, 0.3, 0.3, 0.0, 0.3);
            double weakFirst = Gig(0.0, 0.3, 0.3, 0.3, 0.3, 0.6, 0.3);
            Assert.That(strongFirst, Is.GreaterThan(weakFirst));
            var o = Work(new[] { 0.6, 0.3, 0.3, 0.3, 0.3, 0.0, 0.3 });
            Assert.That(o.Opener, Is.GreaterThan(0), "a strong opener helps");
            Assert.That(Work(new[] { 0.0, 0.3, 0.3, 0.3, 0.3, 0.6, 0.3 }).Opener, Is.LessThan(0), "a weak one costs");
        }

        [Test]
        public void TheCloserCountsExtra()
        {
            var bigLast = Work(new[] { 0.3, 0.3, 0.3, 0.3, 0.6 });
            var bigMiddle = Work(new[] { 0.3, 0.3, 0.6, 0.3, 0.3 });
            Assert.That(bigLast.Closer, Is.GreaterThan(0));
            Assert.That(bigLast.Total - bigLast.Momentum, Is.GreaterThan(bigMiddle.Total - bigMiddle.Momentum), "the closer's weight, momentum aside");
            Assert.That(bigLast.CloserAt, Is.EqualTo(4));
            var cut = SetOrder.Work(_world, null, new[] { SR(0.3), SR(0.3), SR(0.6) }, null, false);
            Assert.That(cut.CloserAt, Is.EqualTo(-1), "a set that stopped early has no closer");
        }

        [Test]
        public void ACloserThatSuitsTheCrowdDoesBetter()
        {
            var punk = new Dictionary<string, double> { ["punk"] = 1 };
            var loudLast = Work(new[] { 0.3, 0.3, 0.3 }, punk, new[] { "middle", "hook", "loud" });
            var quietLast = Work(new[] { 0.3, 0.3, 0.3 }, punk, new[] { "middle", "hook", "quiet" });
            Assert.That(loudLast.CloserFit, Is.GreaterThan(quietLast.CloserFit));
            Assert.That(loudLast.Total, Is.GreaterThan(quietLast.Total));
        }

        [Test]
        public void MomentumFollowsTheCrowd()
        {
            Assert.That(SetOrder.MoodAfter(T, 0, 0.5, false), Is.GreaterThan(0));
            Assert.That(SetOrder.MoodAfter(T, 0.3, -0.2, false), Is.LessThan(0.3));
            Assert.That(0.3 - SetOrder.MoodAfter(T, 0.3, -0.2, false), Is.LessThan(SetOrder.MoodAfter(T, 0.3, 0.8, false) - 0.3), "falls slower than it rises");

            // a dud after strong songs hurts less than a dud opener
            double dudOpener = Gig(-0.2, 0.5, 0.5, 0.5, 0.5);
            double dudLater = Gig(0.5, 0.5, -0.2, 0.5, 0.5);
            Assert.That(dudLater, Is.GreaterThan(dudOpener));

            // the same songs: strong ones first carry the crowd through the weaker ones; strong ones last start from a cool crowd
            var strongFirst = Work(new[] { 0.6, 0.6, 0.2, 0.2, 0.4 });
            var strongLate = Work(new[] { 0.2, 0.2, 0.6, 0.6, 0.4 });
            Assert.That(strongFirst.Momentum, Is.GreaterThan(strongLate.Momentum));
        }

        [Test]
        public void NoOrderCanRescueAMuchWeakerSet()
        {
            // Every order of a weak set against every order of the same set a notch better: the better set always wins.
            var weak = new[] { 0.5, 0.0, 0.1, 0.2, 0.3, -0.1 };
            var great = weak.Select(r => r + 0.12).ToArray();
            var keys = new[] { "loud", "quiet", "hook", "twisty", "middle", "quiet" };
            var shares = new Dictionary<string, double> { ["punk"] = 0.5, ["folk"] = 0.5 };
            double bestWeak = double.MinValue, worstGreat = double.MaxValue;
            foreach (var order in Permutations(Enumerable.Range(0, weak.Length).ToList()))
            {
                bestWeak = Math.Max(bestWeak, Work(order.Select(i => weak[i]), shares, order.Select(i => keys[i]).ToList()).Total);
                worstGreat = Math.Min(worstGreat, Work(order.Select(i => great[i]), shares, order.Select(i => keys[i]).ToList()).Total);
            }

            Assert.That(worstGreat, Is.GreaterThan(bestWeak));
            Assert.That(bestWeak - weak.Average(), Is.LessThan(0.08), "order is a nudge, not a lever");
        }

        [Test]
        public void SlowRunsTireAPunkCrowdButNotAFolkOne()
        {
            var punk = new Dictionary<string, double> { ["punk"] = 1 };
            var folk = new Dictionary<string, double> { ["folk"] = 1 };
            var same = new[] { 0.3, 0.3, 0.3, 0.3, 0.3 };
            var bunched = new[] { "loud", "quiet", "quiet", "quiet", "loud" };
            var spread = new[] { "quiet", "loud", "quiet", "loud", "quiet" };
            var punkBunched = Work(same, punk, bunched);
            Assert.That(punkBunched.Tired, Is.LessThan(0));
            Assert.That(punkBunched.TiredScene, Is.EqualTo("punk"));
            Assert.That(punkBunched.TiredKind, Is.EqualTo(SetOrder.Quiet));
            Assert.That(Work(same, punk, spread).Tired, Is.EqualTo(0));
            var folkBunched = Work(same, folk, bunched);
            Assert.That(folkBunched.Tired, Is.EqualTo(0));
            Assert.That(folkBunched.Enjoyed, Is.GreaterThan(0), "a folk crowd enjoys a quiet run");
            Assert.That(Work(same, null, bunched).Effect, Is.EqualTo(Work(same, null, spread).Effect).Within(1e-12), "no crowd taste: no reward for variety or sameness");
        }

        [Test]
        public void TheVibeIsTheGigsMood()
        {
            double vibe = GigVibe.Start, mood = T.MoodStart;
            var reactions = new[] { 0.5, -0.2, 0.3, 0.6 };
            for (int i = 0; i < reactions.Length; i++)
            {
                vibe = GigVibe.After(T, vibe, i, reactions[i]);
                mood = SetOrder.MoodAfter(T, mood, reactions[i], i == 0);
                Assert.That(vibe, Is.EqualTo(GigVibe.Start + mood - T.MoodStart).Within(1e-12));
            }

            Assert.That(GigVibe.After(T, 0.5, 2, null), Is.EqualTo(0.5));
        }

        [Test]
        public void TheSetlistHintIsOneLineInWords()
        {
            var booking = new Booking { VenueId = "punk-pub" };
            string tired = Words.SetOrderHint(_world, null, booking, new[] { "loud", "quiet", "quiet", "loud" });
            Assert.That(tired, Does.Contain("slow ones"));
            string closer = Words.SetOrderHint(_world, null, booking, new[] { "loud", "quiet", "loud", "quiet" });
            Assert.That(closer, Does.Contain("finish").Or.Contain("flat out"));
            Assert.That(Words.SetOrderHint(_world, null, booking, new[] { "middle", "quiet", "loud" }), Is.Null);
            Assert.That(Words.SetOrderHint(_world, null, booking, new[] { "loud", "quiet" }), Is.Null, "too short to say");
            foreach (var line in new[] { tired, closer }) Assert.That(line, Does.Not.Match(@"\d"));
        }

        private static IEnumerable<List<int>> Permutations(List<int> items)
        {
            if (items.Count <= 1)
            {
                yield return items.ToList();
                yield break;
            }

            for (int i = 0; i < items.Count; i++)
            {
                var rest = items.Where((_, j) => j != i).ToList();
                foreach (var p in Permutations(rest))
                {
                    p.Insert(0, items[i]);
                    yield return p;
                }
            }
        }
    }
}
