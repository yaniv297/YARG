using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>PACKED-rooms T97: how full the room is becomes part of the night.</summary>
    public class PackedRoomTests
    {
        private static Crowd Crowd(string venue, int capacity, int people, int demand)
        {
            var c = new Crowd { VenueId = venue, Capacity = capacity, Demand = demand };
            c.Segments.Add(new CrowdSegment { SceneId = "punk", Group = CrowdGroup.Local, Count = people });
            return c;
        }

        private static SongPerformance Perf() => new SongPerformance { SongKey = TestWorld.Loud.Key, Outcome = SlotOutcome.Performed, Percent = 0.9 };

        [Test]
        public void TheSameCrowdReactsBetterPackedThanThin()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            double packed = Reception.React(c.World, s, Crowd("punk-pub", 100, 100, 130), Perf(), 3).Reaction;
            double comfy = Reception.React(c.World, s, Crowd("punk-pub", 100, 60, 60), Perf(), 3).Reaction;
            double thin = Reception.React(c.World, s, Crowd("punk-pub", 100, 15, 15), Perf(), 3).Reaction;
            Assert.That(packed, Is.GreaterThan(comfy));
            Assert.That(comfy, Is.GreaterThan(thin));
            Assert.That(packed - thin, Is.LessThan(0.12), "a nuance, never a big bonus");
        }

        [Test]
        public void NinetyEightPercentFullFeelsLikeFull()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            double full = Reception.React(c.World, s, Crowd("punk-pub", 100, 100, 100), Perf(), 3).Reaction;
            double nearly = Reception.React(c.World, s, Crowd("punk-pub", 100, 98, 98), Perf(), 3).Reaction;
            Assert.That(nearly, Is.EqualTo(full).Within(0.003));
        }

        [Test]
        public void ABigHallFeelsItsEmptinessLessThanAPub()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            double pubThin = Reception.React(c.World, s, Crowd("punk-pub", 100, 15, 15), Perf(), 3).Reaction;
            double pubComfy = Reception.React(c.World, s, Crowd("punk-pub", 100, 60, 60), Perf(), 3).Reaction;
            double hallThin = Reception.React(c.World, s, Crowd("big-hall", 900, 135, 135), Perf(), 3).Reaction;
            double hallComfy = Reception.React(c.World, s, Crowd("big-hall", 900, 540, 540), Perf(), 3).Reaction;
            Assert.That(hallComfy - hallThin, Is.LessThan(pubComfy - pubThin), "venue type moderates it");
        }

        [Test]
        public void ASellOutWarmsThePromoterAndTheTurnedAwayComeBackKeenerThenFade()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            s.Fans["punk"] = new SceneFans { Established = 300, Casual = 300 };
            var dates = c.BookingDates(s, "punk-pub");
            s = c.RequestBooking(s, "punk-pub", dates.First()).State;
            for (int i = 0; i < 60 && c.GigToday(s) == null; i++) s = c.Continue(s).State;
            var plan = new GigPlan { BookingId = c.GigToday(s).Id };
            plan.Slots.Add(new SlotPlan { SongKey = "loud", Mode = SlotMode.Play });
            var o = c.PlayGig(s, plan, new[] { new RawSlotResult { SongKey = "loud", BestHumanPercent = 0.95 } }, false);
            Assert.That(o.Value.Record.SoldOut, Is.True, "a 100-capacity pub with 600 fans sells out");
            s = o.State;
            Assert.That(s.Venues["punk-pub"].SoldOuts, Is.EqualTo(1));
            Assert.That(s.TurnedAway.TryGetValue("punk", out var turned) && turned > 0, Is.True, "the people turned away are remembered");
            var venue = c.World.City.Venue("mixed-club");
            int keen = Attendance.Compute(c.World, s, venue, s.Today.AddDays(14), true).Demand;
            var cold = s.Clone();
            cold.TurnedAway.Clear();
            int plain = Attendance.Compute(c.World, cold, venue, s.Today.AddDays(14), true).Demand;
            Assert.That(keen, Is.GreaterThan(plain), "they're keener to come next time");
            for (int i = 0; i < 400 && s.Today.Day < cold.Today.Day + 7 * 30; i++) s = c.Continue(s).State;
            Assert.That(s.TurnedAway.TryGetValue("punk", out var later) ? later : 0, Is.LessThan(turned * 0.1), "and it fades over weeks");
        }
    }
}
