using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>T136: people who enjoyed a gig talk about it; friends and curious newcomers come to the next ones.</summary>
    public class WordOfMouthTests
    {
        private static CareerState GigAt(Career c, CareerState s, string venue, double percent, out GigResult result)
        {
            s = c.RequestBooking(s, venue, c.BookingDates(s, venue).First()).State;
            for (int i = 0; i < 80 && c.GigToday(s) == null; i++) s = c.Continue(s).State;
            var plan = new GigPlan { BookingId = c.GigToday(s).Id };
            plan.Slots.Add(new SlotPlan { SongKey = "loud", Mode = SlotMode.Play });
            var o = c.PlayGig(s, plan, new[] { new RawSlotResult { SongKey = "loud", BestHumanPercent = percent } }, false);
            result = o.Value;
            return o.State;
        }

        private static CareerState WithFans(Career c)
        {
            var s = TestWorld.NewBand(c);
            s.Fans["punk"] = new SceneFans { Established = 20, Casual = 40 };
            return s;
        }

        private static Crowd Next(Career c, CareerState s, string venue, int days) =>
            Attendance.Compute(c.World, s, c.World.City.Venue(venue), s.Today.AddDays(days), true);

        [Test]
        public void AGoodNightBringsFriendsAndCuriousPeopleToAnotherVenue()
        {
            var c = TestWorld.Career();
            var s = GigAt(c, WithFans(c), "punk-pub", 0.97, out var r);
            Assert.That(r.Reaction, Is.GreaterThan(0.1));
            Assert.That(s.TalkFriends["punk"], Is.GreaterThan(0));
            Assert.That(s.TalkCurious["punk"], Is.GreaterThan(0));
            var next = Next(c, s, "mixed-club", 14);
            Assert.That(next.Count(CrowdGroup.Brought) + next.Count(CrowdGroup.Curious), Is.GreaterThan(0), "they follow the band, not the venue");
        }

        [Test]
        public void ANewBandWithNoFansStillGetsTalkedAbout()
        {
            var c = TestWorld.Career();
            var s = GigAt(c, TestWorld.NewBand(c), "punk-pub", 0.97, out _);
            Assert.That(s.TalkCurious["punk"], Is.GreaterThan(0));
        }

        [Test]
        public void ABadNightStartsNoTalk()
        {
            var c = TestWorld.Career();
            var s0 = WithFans(c);
            s0 = c.RequestBooking(s0, "punk-pub", c.BookingDates(s0, "punk-pub").First()).State;
            for (int i = 0; i < 80 && c.GigToday(s0) == null; i++) s0 = c.Continue(s0).State;
            var plan = new GigPlan { BookingId = c.GigToday(s0).Id };
            plan.Slots.Add(new SlotPlan { SongKey = "quiet", Mode = SlotMode.Play });
            var o = c.PlayGig(s0, plan, new[] { new RawSlotResult { SongKey = "quiet", BestHumanPercent = 0.4 } }, false);
            Assert.That(o.Value.Reaction, Is.LessThan(0), "the fixture: quiet songs, played badly, in a punk pub");
            Assert.That(o.State.TalkFriends.Values.Sum() + o.State.TalkCurious.Values.Sum(), Is.EqualTo(0));
        }

        [Test]
        public void TheTalkFadesOverWeeksAndTheForecastKnowsIt()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            s.TalkCurious["punk"] = 100;
            int soon = Next(c, s, "punk-pub", 2).Count(CrowdGroup.Curious), later = Next(c, s, "punk-pub", 44).Count(CrowdGroup.Curious);
            Assert.That(later, Is.LessThan(soon * 0.6).And.GreaterThan(soon * 0.35), "about half after six weeks");
            int start = s.Today.Day;
            for (int i = 0; i < 400 && s.Today.Day < start + 365; i++) s = c.Continue(s).State;
            Assert.That(s.TalkCurious.TryGetValue("punk", out var left) ? left : 0, Is.LessThan(1));
        }

        [Test]
        public void SomePeopleComeNowAndTheRestLater()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            s.TalkCurious["punk"] = 60;
            var before = s.TalkCurious["punk"];
            s = GigAt(c, s, "punk-pub", 0.97, out var r);
            Assert.That(r.Crowd.Count(CrowdGroup.Curious), Is.GreaterThan(10));
            var change = r.Fans.Single(f => f.SceneId == "punk");
            Assert.That(change.Newcomers, Is.EqualTo(change.Locals + change.Curious).Within(0.01), "first night at this pub: everyone who isn't a fan is new");
            Assert.That(s.TalkCurious["punk"], Is.LessThan(before), "those who came are no longer waiting to come");
        }

        private static double TalkAfter(Career c, CareerState s)
        {
            s = GigAt(c, s, "punk-pub", 0.97, out _);
            return s.TalkFriends.Values.Sum() + s.TalkCurious.Values.Sum();
        }

        [Test]
        public void LatelyWonFansTalkMoreThanLongTimeOnes()
        {
            var c = TestWorld.Career();
            CareerState Band(double keen)
            {
                var s = TestWorld.NewBand(c);
                s.Fans["punk"] = new SceneFans { Casual = 60 };
                if (keen > 0) s.Keen["punk"] = keen;
                return s;
            }

            Assert.That(TalkAfter(c, Band(60)), Is.GreaterThan(TalkAfter(c, Band(0)) * 1.3));
        }

        [Test]
        public void WithNothingToHearTalkCarriesLessFarAsTheBandGrows()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c);
            s.Fans["punk"] = new SceneFans { Established = 900, Casual = 900 };
            double limited = TalkAfter(c, s);
            double before = c.World.Tuning.Talk.LiveCircle;
            try
            {
                c.World.Tuning.Talk.LiveCircle = 0;
                Assert.That(limited, Is.LessThan(TalkAfter(c, s) * 0.5), "1,800 fans and no record: well past the live circle");
            }
            finally { c.World.Tuning.Talk.LiveCircle = before; }
        }

        /// <summary>12-16: a record carries talk only through the people who liked it, not everyone who heard it.</summary>
        [Test]
        public void ARecordCarriesTalkOnlyThroughThePeopleWhoLikedIt()
        {
            var c = TestWorld.Career();
            CareerState Band(double? quality)
            {
                var s = TestWorld.NewBand(c);
                s.Fans["punk"] = new SceneFans { Established = 900, Casual = 900 };
                if (quality.HasValue)
                {
                    var rec = new Recording { Id = 900, SongKey = "loud", Quality = quality.Value, ReleasedOn = new GameDate(1) };
                    rec.Scenes["punk"] = new RecordingAudience { PublicAware = 150000 }; // heard by everyone in London
                    s.Recordings.Add(rec);
                }

                return s;
            }

            double none = TalkAfter(c, Band(null)), disliked = TalkAfter(c, Band(-1)), liked = TalkAfter(c, Band(1));
            Assert.That(disliked, Is.LessThan(none * 1.05), "heard by all and liked by nobody: no further than no record");
            Assert.That(liked, Is.GreaterThan(none * 2), "heard by all and liked: talk carries much further");
        }
    }
}
