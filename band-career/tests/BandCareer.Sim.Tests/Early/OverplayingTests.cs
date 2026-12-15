using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>T138: the same fans don't come every week. It is about the ticket, not the love.</summary>
    public class OverplayingTests
    {
        private static CareerState Band(Career c, int gap, int gigs, int today = 400)
        {
            var s = TestWorld.NewBand(c);
            s.Fans["punk"] = new SceneFans { Devoted = 20, Established = 20, Casual = 20 };
            s.Today = new GameDate(today);
            for (int i = gigs; i >= 1; i--) s.Gigs.Add(new GigRecord { VenueId = "pop-bar", Date = new GameDate(today + 1 - i * gap) });
            if (gigs > 0) s.LastGigDate = s.Gigs.Last().Date;
            return s;
        }

        private static Crowd Tomorrow(Career c, CareerState s) =>
            Attendance.Compute(c.World, s, c.World.City.Venue("punk-pub"), s.Today.AddDays(1), true);

        private static double Fans(Career c, CareerState s) =>
            Tomorrow(c, s).Breakdown.Find("Fans").Value;

        [Test]
        public void WeeklyGigsWearTheTicketOutMoreThanMonthlyOnes()
        {
            var c = TestWorld.Career();
            double rested = Fans(c, Band(c, 7, 0)), monthly = Fans(c, Band(c, 28, 6)), weekly = Fans(c, Band(c, 7, 20));
            Assert.That(monthly, Is.LessThan(rested).And.GreaterThan(rested * 0.8));
            Assert.That(weekly, Is.LessThan(monthly * 0.8));
        }

        [Test]
        public void DevotedFansTireLeastAndNobodyStopsBeingAFan()
        {
            var c = TestWorld.Career();
            var weekly = Band(c, 7, 20);
            var bd = Tomorrow(c, weekly).Breakdown.Find("Fans");
            double devoted = bd.Find("fan fatigue devoted").Value, established = bd.Find("fan fatigue established").Value, casual = bd.Find("fan fatigue casual").Value;
            Assert.That(devoted, Is.GreaterThan(established));
            Assert.That(established, Is.GreaterThan(casual));
            Assert.That(devoted, Is.LessThan(1));
            Assert.That(weekly.Fans["punk"].Total, Is.EqualTo(60));
        }

        [Test]
        public void ABreakBringsThemBack()
        {
            var c = TestWorld.Career();
            var s = Band(c, 7, 20);
            s.Today = new GameDate(400 + 60);
            Assert.That(Fans(c, s), Is.EqualTo(Fans(c, Band(c, 7, 0))).Within(0.01));
        }

        [Test]
        public void LatelyWonFansDontTireYet()
        {
            var c = TestWorld.Career();
            CareerState Keen(int gigs) { var s = Band(c, 7, gigs); s.Fans["punk"] = new SceneFans { Casual = 40 }; s.Keen["punk"] = 40; return s; }
            Assert.That(Fans(c, Keen(20)), Is.EqualTo(Fans(c, Keen(0))).Within(0.01));
        }

        [Test]
        public void ANewRecordMakesTheGigAnEvent()
        {
            var c = TestWorld.Career();
            var plain = Band(c, 7, 20);
            var launch = plain.Clone();
            launch.Recordings.Add(new Recording { Id = 900, SongKey = "quiet", ReleasedOn = new GameDate(395) });
            Assert.That(Fans(c, launch), Is.GreaterThan(Fans(c, plain) * 1.15));
        }

        /// <summary>T139: a pub expects bands it has never heard of; a big hall expects songs it knows. Fans mind the same anywhere.</summary>
        [Test]
        public void StrangersMindUnknownSongsLessInAPub()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            double NewMaterial(string venue, CrowdGroup group)
            {
                int cap = c.World.City.Venue(venue).Capacity;
                var crowd = new Crowd { VenueId = venue, Capacity = cap, Demand = cap / 2 };
                crowd.Segments.Add(new CrowdSegment { SceneId = "punk", Group = group, Count = cap / 2 });
                var r = Reception.React(c.World, s, crowd, new SongPerformance { SongKey = "loud", Outcome = SlotOutcome.Performed, Percent = 0.9 }, 3);
                return r.Breakdown.Parts.Single(p => p.Label.StartsWith("segment ")).Find("newMaterial").Value;
            }

            Assert.That(NewMaterial("punk-pub", CrowdGroup.Local), Is.GreaterThan(NewMaterial("big-hall", CrowdGroup.Local)), "a smaller cost");
            Assert.That(NewMaterial("punk-pub", CrowdGroup.Local), Is.LessThan(0), "but still one");
            Assert.That(NewMaterial("punk-pub", CrowdGroup.Casual), Is.EqualTo(NewMaterial("big-hall", CrowdGroup.Casual)).Within(1e-9));
        }
    }
}
