using System;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class AttendanceTests
    {
        private World _world;
        private Career _career;

        [SetUp]
        public void Setup()
        {
            _career = TestWorld.Career();
            _world = _career.World;
        }

        private CareerState Band(ulong seed = 42)
        {
            var s = TestWorld.NewBand(_career, seed);
            s.Today = new GameDate(100);
            return s;
        }

        private static void Fans(CareerState s, string scene, int devoted, int casual)
        {
            s.Fans[scene] = new SceneFans { Devoted = devoted, Casual = casual };
        }

        private Crowd Forecast(CareerState s, string venue, int day = 100) =>
            Attendance.Compute(_world, s, _world.City.Venue(venue), new GameDate(day), true);

        // ---- who comes ----

        [Test]
        public void NewBandHasFriendsAndNoSceneFans()
        {
            var crowd = Forecast(Band(), "mixed-club");
            Assert.That(crowd.Count(CrowdGroup.Devoted), Is.EqualTo(0));
            Assert.That(crowd.Count(CrowdGroup.Casual), Is.EqualTo(0));
            Assert.That(crowd.Count(CrowdGroup.Friends), Is.InRange(10, 11));
            Assert.That(crowd.Segments.Single(x => x.Group == CrowdGroup.Friends).SceneId, Is.Null);
        }

        [Test]
        public void SceneLiveCommitmentBringsMoreOfItsFansAndNoMoreLocals()
        {
            var s = Band();
            Fans(s, "punk", 10, 40); // small enough that nobody is turned away
            var plain = Forecast(s, "punk-pub");
            _world.Scene("punk").LiveCommitment = 1.3;
            var keen = Forecast(s, "punk-pub");
            Assert.That(keen.Count(CrowdGroup.Devoted), Is.GreaterThan(plain.Count(CrowdGroup.Devoted)));
            Assert.That(keen.Count(CrowdGroup.Casual), Is.GreaterThan(plain.Count(CrowdGroup.Casual)));
            Assert.That(keen.Count(CrowdGroup.Local), Is.EqualTo(plain.Count(CrowdGroup.Local)));
            Assert.That(_world.Scene("pop").LiveCommitment, Is.EqualTo(1), "the default changes nothing");
        }

        [Test]
        public void LocalsComeOnlyFromTheVenuesScenes()
        {
            var crowd = Forecast(Band(), "punk-pub");
            var locals = crowd.Segments.Where(x => x.Group == CrowdGroup.Local).ToList();
            Assert.That(locals, Is.Not.Empty);
            Assert.That(locals.All(x => x.SceneId == "punk"));

            var mixed = Forecast(Band(), "mixed-club").Segments.Where(x => x.Group == CrowdGroup.Local).Select(x => x.SceneId);
            Assert.That(mixed, Is.EquivalentTo(new[] { "punk", "pop" }));
        }

        [Test]
        public void TheVenueDecidesWhichFansTurnUpCasualMostOfAll()
        {
            var s = Band();
            Fans(s, "punk", 40, 40); // small enough that neither room sells out: this is about who wants to come
            var punk = Forecast(s, "punk-pub");
            var folk = Forecast(s, "folk-room");
            double casualRatio = (double) punk.Count(CrowdGroup.Casual) / folk.Count(CrowdGroup.Casual);
            double devotedRatio = (double) punk.Count(CrowdGroup.Devoted) / folk.Count(CrowdGroup.Devoted);
            Assert.That(casualRatio, Is.GreaterThan(3));
            Assert.That(devotedRatio, Is.GreaterThan(1).And.LessThan(2));
            Assert.That(casualRatio, Is.GreaterThan(devotedRatio));
        }

        [Test]
        public void LocalsFollowBuzzAndIdentityFit()
        {
            var calm = Band();
            var buzzy = Band();
            buzzy.Buzz = 0.8;
            Assert.That(Forecast(buzzy, "mixed-club").Count(CrowdGroup.Local),
                Is.GreaterThan(Forecast(calm, "mixed-club").Count(CrowdGroup.Local)));

            var loud = TestWorld.NewBand(_career, 42, TestWorld.Loud);
            var quiet = TestWorld.NewBand(_career, 42, TestWorld.Quiet);
            var punk = _world.Scene("punk");
            Assert.That(Attendance.IdentityFit(_world, loud, punk), Is.GreaterThan(Attendance.IdentityFit(_world, quiet, punk)));
        }

        [Test]
        public void IdentityFitUsesOnlyTheLastThreeGigsOnceTheBandHasPlayed()
        {
            var s = TestWorld.NewBand(_career, 42, TestWorld.Quiet, TestWorld.Loud);
            var punk = _world.Scene("punk");
            double repertoire = Attendance.IdentityFit(_world, s, punk);
            for (int i = 0; i < 4; i++) s.Gigs.Add(new GigRecord { SongKeys = { TestWorld.Quiet.Key } });
            s.Gigs.Add(new GigRecord { SongKeys = { TestWorld.Loud.Key } });
            s.Gigs.Add(new GigRecord { SongKeys = { TestWorld.Loud.Key } });
            s.Gigs.Add(new GigRecord { SongKeys = { TestWorld.Loud.Key } });
            Assert.That(Attendance.IdentityFit(_world, s, punk), Is.GreaterThan(repertoire));
        }

        // ---- capacity ----

        [Test]
        public void ASoldOutRoomGoesMostlyToFansButNewcomersStillGetIn()
        {
            // 12-29: tickets go by keenness, not strictly in turn (a strict queue left sold-out rooms with nobody new to win).
            var s = Band();
            Fans(s, "punk", 100, 200);
            var c = Forecast(s, "punk-pub");
            Assert.That(c.Attendance, Is.EqualTo(100));
            Assert.That(c.SoldOut, Is.True);
            Assert.That(c.TurnedAway, Is.GreaterThan(0));
            int fans = c.Count(CrowdGroup.Devoted) + c.Count(CrowdGroup.Friends) + c.Count(CrowdGroup.Established);
            Assert.That(fans, Is.GreaterThan(c.Count(CrowdGroup.Casual) + c.Count(CrowdGroup.Brought)));
            Assert.That(c.Count(CrowdGroup.Casual) + c.Count(CrowdGroup.Brought), Is.GreaterThan(0));
        }

        [Test]
        public void TicketsAreSharedByKeennessAndNoGroupGetsMoreThanItWants()
        {
            Assert.That(Attendance.Admit(new[] { 50, 30, 10 }, Attendance.Keenness, 200), Is.EqualTo(new[] { 50, 30, 10 }), "everyone fits");
            var got = Attendance.Admit(new[] { 300, 150, 55 }, Attendance.Keenness, 150);
            Assert.That(got.Sum(), Is.EqualTo(150));
            Assert.That(got[0], Is.GreaterThan(got[1]).And.GreaterThan(100));
            Assert.That(got[2], Is.GreaterThan(0));
            var small = Attendance.Admit(new[] { 10, 500, 500 }, Attendance.Keenness, 100);
            Assert.That(small[0], Is.GreaterThanOrEqualTo(5), "a small keen group mostly gets in");
            Assert.That(small.Sum(), Is.EqualTo(100));
        }

        [Test]
        public void AnOverfullGroupIsScaledEvenlyToTheExactRoom()
        {
            var s = Band();
            Fans(s, "punk", 1000, 0);
            Fans(s, "pop", 500, 0);
            var c = Forecast(s, "mixed-club"); // 300 room; devoted demand far above it
            Assert.That(c.Attendance, Is.EqualTo(300));
            Assert.That(c.Count(CrowdGroup.Devoted) + c.Count(CrowdGroup.Friends), Is.GreaterThan(200), "fans get most of it");
            Assert.That(c.Count(CrowdGroup.Devoted, "punk"), Is.GreaterThan(c.Count(CrowdGroup.Devoted, "pop")));
            Assert.That(c.Demand, Is.GreaterThan(300));
        }

        [Test]
        public void AttendanceNeverExceedsCapacityAndSellOutNeedsDemandAboveIt()
        {
            foreach (var venue in _world.City.Venues)
            {
                for (ulong seed = 1; seed <= 15; seed++)
                {
                    var s = Band(seed);
                    Fans(s, "punk", 50 * (int) seed, 80 * (int) seed);
                    Fans(s, "pop", 30 * (int) seed, 20 * (int) seed);
                    var c = Attendance.Compute(_world, s, venue, new GameDate(100), false);
                    Assert.That(c.Attendance, Is.LessThanOrEqualTo(venue.Capacity));
                    Assert.That(c.Attendance, Is.LessThanOrEqualTo(c.Demand));
                    Assert.That(c.SoldOut, Is.EqualTo(c.Demand > venue.Capacity));
                }
            }

            Assert.That(Forecast(Band(), "big-hall").SoldOut, Is.False);
        }

        // ---- fatigue ----

        [Test]
        public void RotatingVenuesBarelyHurtsButTheSameVenueAgainDoes()
        {
            var baseline = Band();
            Fans(baseline, "punk", 70, 70);
            Fans(baseline, "pop", 50, 50);
            baseline.Buzz = 0.5;
            int fresh = Forecast(baseline, "mixed-club").Attendance;

            var rotated = baseline.Clone();
            rotated.LastGigDate = new GameDate(93);
            rotated.VenueWith("pop-bar").LastPlayed = new GameDate(93);
            int rotating = Forecast(rotated, "mixed-club").Attendance;

            var same = baseline.Clone();
            same.LastGigDate = new GameDate(93);
            same.VenueWith("mixed-club").LastPlayed = new GameDate(93);
            int again = Forecast(same, "mixed-club").Attendance;

            TestContext.Progress.WriteLine("rotation numbers: fresh=" + fresh + " rotating=" + rotating + " sameVenue=" + again);
            Assert.That(rotating, Is.GreaterThanOrEqualTo((int) (fresh * 0.9)));
            Assert.That(again, Is.LessThanOrEqualTo((int) (fresh * 0.85)));
            Assert.That(again, Is.LessThan(rotating));
        }

        [Test]
        public void ASecondShowAtTheSameVenueWithin30DaysDrawsFewerLocals()
        {
            var s = Band();
            int fresh = Forecast(s, "punk-pub").Count(CrowdGroup.Local);
            s.VenueWith("punk-pub").LastPlayed = new GameDate(80); // 20 days
            int twenty = Forecast(s, "punk-pub").Count(CrowdGroup.Local);
            s.VenueWith("punk-pub").LastPlayed = new GameDate(90); // 10 days
            int ten = Forecast(s, "punk-pub").Count(CrowdGroup.Local);
            s.VenueWith("punk-pub").LastPlayed = new GameDate(60); // 40 days
            int forty = Forecast(s, "punk-pub").Count(CrowdGroup.Local);
            Assert.That(ten, Is.LessThan(twenty));
            Assert.That(twenty, Is.LessThan(fresh));
            Assert.That(forty, Is.EqualTo(fresh));
        }

        [Test]
        public void FriendsFadeAfterTheFirstFewGigs()
        {
            var s = Band();
            int early = Forecast(s, "punk-pub").Count(CrowdGroup.Friends);
            s.FriendsGigs = 3;
            Assert.That(Forecast(s, "punk-pub").Count(CrowdGroup.Friends), Is.EqualTo(early));
            s.FriendsGigs = 8;
            Assert.That(Forecast(s, "punk-pub").Count(CrowdGroup.Friends), Is.LessThan(early));
        }

        // ---- forecast and noise ----

        [Test]
        public void AForecastIsDeterministicAndNoiseFree()
        {
            var s = Band(1);
            Fans(s, "punk", 120, 90);
            var a = Forecast(s, "mixed-club");
            Assert.That(Forecast(s, "mixed-club").Demand, Is.EqualTo(a.Demand));
            var other = s.Clone();
            other.Seed = 9999;
            Assert.That(Forecast(other, "mixed-club").Demand, Is.EqualTo(a.Demand));
            Assert.That(a.Breakdown.Find("noise factor").Value, Is.EqualTo(1.0));
        }

        [Test]
        public void NoiseVariesWithTheSeedButIsFixedForTheSame()
        {
            var venue = _world.City.Venue("big-hall");
            var demands = new System.Collections.Generic.List<int>();
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var s = Band(seed);
                Fans(s, "pop", 400, 400);
                Fans(s, "folk", 300, 300);
                var first = Attendance.Compute(_world, s, venue, new GameDate(100), false);
                var again = Attendance.Compute(_world, s, venue, new GameDate(100), false);
                Assert.That(again.Demand, Is.EqualTo(first.Demand));
                Assert.That(again.Attendance, Is.EqualTo(first.Attendance));
                demands.Add(first.Demand);
            }

            Assert.That(demands.Distinct().Count(), Is.GreaterThan(3));
            var noise = Tuning().Attendance.AttendanceNoise;
            Assert.That((double) (demands.Max() - demands.Min()) / demands.Min(), Is.LessThan(2 * noise + 0.05));
        }

        private static Tuning Tuning() => TestWorld.Build().Tuning;

        [Test]
        public void AForecastTreatsEarlierBookedGigsAsAlreadyPlayed()
        {
            var s = Band();
            Fans(s, "punk", 25, 25); // small enough that the room never fills
            int clean = Forecast(s, "punk-pub", 120).Demand;

            var withGig = s.Clone();
            withGig.Bookings.Add(new Booking { Id = 1, VenueId = "pop-bar", Date = new GameDate(115), Status = BookingStatus.Booked });
            int rotating = Forecast(withGig, "punk-pub", 120).Demand; // 5 days: fans tired
            Assert.That(rotating, Is.LessThan(clean));

            var sameVenue = s.Clone();
            sameVenue.Bookings.Add(new Booking { Id = 1, VenueId = "punk-pub", Date = new GameDate(115), Status = BookingStatus.Booked });
            Assert.That(Forecast(sameVenue, "punk-pub", 120).Count(CrowdGroup.Local),
                Is.LessThan(Forecast(withGig, "punk-pub", 120).Count(CrowdGroup.Local)));

            var later = s.Clone();
            later.Bookings.Add(new Booking { Id = 1, VenueId = "punk-pub", Date = new GameDate(125), Status = BookingStatus.Booked });
            Assert.That(Forecast(later, "punk-pub", 120).Attendance, Is.EqualTo(clean), "a gig after the date changes nothing");

            var cancelled = s.Clone();
            cancelled.Bookings.Add(new Booking { Id = 1, VenueId = "punk-pub", Date = new GameDate(115), Status = BookingStatus.Cancelled });
            Assert.That(Forecast(cancelled, "punk-pub", 120).Attendance, Is.EqualTo(clean));
        }

        [Test]
        public void ForecastBuzzDecaysToTheGigDate()
        {
            var s = Band();
            s.Buzz = 0.8;
            int soon = Forecast(s, "mixed-club", 101).Count(CrowdGroup.Local);
            int later = Forecast(s, "mixed-club", 160).Count(CrowdGroup.Local);
            Assert.That(later, Is.LessThan(soon));
        }

        [Test]
        public void TheBreakdownNamesEveryPart()
        {
            var s = Band();
            Fans(s, "punk", 10, 10);
            var b = Forecast(s, "mixed-club").Breakdown;
            foreach (var label in new[] { "Friends and family", "Fans", "Locals", "noise factor", "demand", "capacity", "attendance", "turned away" })
            {
                Assert.That(b.Find(label), Is.Not.Null, label);
            }
        }
    }
}
