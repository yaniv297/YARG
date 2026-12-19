using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class FullSimulationTests
    {
        private Career _career;

        [SetUp]
        public void Setup() => _career = TestWorld.Career();

        private CareerState GigDay(CareerState s)
        {
            var dates = _career.BookingDates(s, "punk-pub");
            s = _career.RequestBooking(s, "punk-pub", dates.First()).State;
            for (int i = 0; i < 60 && _career.GigToday(s) == null; i++) s = _career.Continue(s).State;
            Assert.That(_career.GigToday(s), Is.Not.Null);
            return s;
        }

        /// <summary>A band that has played <paramref name="gigs"/> gigs and knows every song, played <paramref name="plays"/> times each.</summary>
        private static CareerState Seasoned(CareerState s, int gigs, int plays = 3)
        {
            s = s.Clone();
            foreach (var e in s.Repertoire.Values)
            {
                e.MasteryPoints = 100;
                e.DebutOn = s.Today;
                e.TimesPlayed = plays;
                e.Recent = Enumerable.Range(0, 3).Select(_ => new ManualResult { Percent = 0.95, Date = s.Today }).ToList();
            }

            for (int i = 0; i < gigs; i++) s.Gigs.Add(new GigRecord { Id = 1000 + i });
            return s;
        }

        private static List<string> Keys(CareerState s) => s.Repertoire.Keys.ToList();

        private GigPlan Plan(CareerState s, SlotMode mode, int playFirst = 0)
        {
            var plan = new GigPlan { BookingId = _career.GigToday(s).Id };
            var keys = Keys(s);
            for (int i = 0; i < keys.Count; i++)
                plan.Slots.Add(new SlotPlan { SongKey = keys[i], Mode = i < playFirst ? SlotMode.Play : mode });
            return plan;
        }

        [Test]
        public void AFreshBandStillPlaysItsShare()
        {
            var s = GigDay(TestWorld.NewBand(_career));
            var check = FullSimulation.Check(_career.World.Tuning, s, Keys(s));
            Assert.That(check.Available, Is.False);
            Assert.That(Career.ManualSlotsNeeded(_career.World.Tuning, s, Keys(s)), Is.EqualTo(Career.ManualSlotsNeeded(_career.World.Tuning, Keys(s).Count)));
        }

        [Test]
        public void EveryConditionIsNeeded()
        {
            var t = _career.World.Tuning;
            var good = GigDay(TestWorld.NewBand(_career));
            Assert.That(FullSimulation.Check(t, Seasoned(good, 3), Keys(good)).Available, Is.True);
            Assert.That(FullSimulation.Check(t, Seasoned(good, 2), Keys(good)).GigsOk, Is.False, "too few gigs");

            var notMastered = Seasoned(good, 3);
            notMastered.Repertoire[Keys(good)[0]].MasteryPoints = 10;
            Assert.That(FullSimulation.Check(t, notMastered, Keys(good)).Available, Is.False);

            var notLive = Seasoned(good, 3);
            notLive.Repertoire[Keys(good)[0]].DebutOn = null;
            Assert.That(FullSimulation.Check(t, notLive, Keys(good)).Available, Is.False);

            // Seasoning is switched off (SeasonedShare 0): songs played only once still count.
            var thin = Seasoned(good, 3, plays: 1);
            Assert.That(FullSimulation.Check(t, thin, Keys(good)).SeasonedOk, Is.True);
        }

        [Test]
        public void OnlyTheSetCounts_ANewSongOutsideItDoesNotTakeItAway()
        {
            var t = _career.World.Tuning;
            var s = Seasoned(GigDay(TestWorld.NewBand(_career)), 3);
            var set = Keys(s).Take(2).ToList();
            s.Repertoire[Keys(s)[2]].MasteryPoints = 0;
            s.Repertoire[Keys(s)[2]].DebutOn = null;
            Assert.That(FullSimulation.Check(t, s, set).Available, Is.True);
            Assert.That(FullSimulation.Check(t, s, Keys(s)).Available, Is.False);
        }

        [Test]
        public void AnEarnedGigNeedsNoSongPlayedAndTwoInARowIsTheLimit()
        {
            var t = _career.World.Tuning;
            // The game has no limit now; the rule itself still works when one is set.
            int limit = t.Resolution.FullSimulation.MaxInARow;
            t.Resolution.FullSimulation.MaxInARow = 2;
            try
            {
            var s = Seasoned(GigDay(TestWorld.NewBand(_career)), 3);
            Assert.That(Career.ManualSlotsNeeded(t, s, Keys(s)), Is.EqualTo(0));

            var played = _career.PlayGig(s, Plan(s, SlotMode.Sim), new RawSlotResult[0], false);
            Assert.That(played.State.SimulatedInARow, Is.EqualTo(1));

            s.SimulatedInARow = 2;
            Assert.That(Career.ManualSlotsNeeded(t, s, Keys(s)), Is.EqualTo(1), "after two, one song is enough");
            Assert.Throws<ArgumentException>(() => _career.PlayGig(s, Plan(s, SlotMode.Sim), new RawSlotResult[0], false));

            var key = Keys(s)[0];
            var oneSong = _career.PlayGig(s, Plan(s, SlotMode.Sim, playFirst: 1), new[] { new RawSlotResult { SongKey = key, BestHumanPercent = 0.95 } }, false);
            Assert.That(oneSong.State.SimulatedInARow, Is.EqualTo(0));
            }
            finally { t.Resolution.FullSimulation.MaxInARow = limit; }
        }

        [Test]
        public void ASimulatedGigEarnsWhatAPlayedOneWould()
        {
            var s = Seasoned(GigDay(TestWorld.NewBand(_career)), 3);
            var simulated = _career.PlayGig(s, Plan(s, SlotMode.Sim), new RawSlotResult[0], false).Value;
            Assert.That(simulated.GatePassed, Is.True);
            Assert.That(simulated.Slots.All(sl => sl.Performance.Outcome != SlotOutcome.NotReached), Is.True);
        }
    }
}
