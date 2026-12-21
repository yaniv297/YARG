using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>Tour setlists (2026-12-21): one main set, songs that take turns, every night cut to fit with the closer kept.</summary>
    public class TourSetTests
    {
        private static List<SlotPlan> Set(params string[] keys) => keys.Select(k => new SlotPlan { SongKey = k, Mode = SlotMode.Play }).ToList();
        private static double FourMinutes(string key) => 240;
        private static string Keys(IEnumerable<SlotPlan> set) => string.Join(" ", set.Select(s => s.SongKey));

        [Test]
        public void SongsThatTakeTurnsShareOnePlaceAndEachNightPlaysTheNext()
        {
            var set = Set("a", "b", "c", "d", "e");
            var turns = new HashSet<string> { "b", "c", "d" };
            Assert.That(TourSets.Places(set, turns).Count, Is.EqualTo(3));
            Assert.That(Keys(TourSets.Night(set, turns, 0, FourMinutes, 3600)), Is.EqualTo("a b e"));
            Assert.That(Keys(TourSets.Night(set, turns, 1, FourMinutes, 3600)), Is.EqualTo("a c e"));
            Assert.That(Keys(TourSets.Night(set, turns, 2, FourMinutes, 3600)), Is.EqualTo("a d e"));
            Assert.That(Keys(TourSets.Night(set, turns, 3, FourMinutes, 3600)), Is.EqualTo("a b e"), "round again");
            Assert.That(TourSets.LongestNight(set, turns, FourMinutes), Is.EqualTo(720));
        }

        [Test]
        public void TwoGroupsApartAreTwoPlaces()
        {
            var set = Set("a", "b", "x", "c", "d");
            var turns = new HashSet<string> { "a", "b", "c", "d" };
            Assert.That(TourSets.Places(set, turns).Select(p => p.Count), Is.EqualTo(new[] { 2, 1, 2 }));
            Assert.That(Keys(TourSets.Night(set, turns, 1, FourMinutes, 3600)), Is.EqualTo("b x d"));
        }

        [Test]
        public void AShortNightLosesSongsFromTheEndButKeepsTheCloser()
        {
            var set = Set("a", "b", "c", "d", "closer");
            var night = TourSets.Night(set, null, 0, FourMinutes, 12 * 60);
            Assert.That(Keys(night), Is.EqualTo("a b closer"));
            night[0].Mode = SlotMode.Sim;
            Assert.That(set[0].Mode, Is.EqualTo(SlotMode.Play), "a night is a copy: changing it leaves the tour set alone");
        }

        [Test]
        public void NightsAreCountedAlongTheTour()
        {
            var s = new CareerState();
            for (int i = 0; i < 4; i++)
                s.Bookings.Add(new Booking { Id = i + 1, TourId = 7, Date = new GameDate(10 + i), Status = i == 1 ? BookingStatus.Cancelled : i == 0 ? BookingStatus.Played : BookingStatus.Booked });
            s.Bookings.Add(new Booking { Id = 9, Date = new GameDate(11), Status = BookingStatus.Booked });
            Assert.That(TourSets.NightOf(s, s.Bookings[0]), Is.EqualTo(0));
            Assert.That(TourSets.NightOf(s, s.Bookings[2]), Is.EqualTo(1), "the cancelled date isn't a night");
            Assert.That(TourSets.NightOf(s, s.Bookings[3]), Is.EqualTo(2));
            Assert.That(TourSets.NightOf(s, s.Bookings[4]), Is.EqualTo(0), "not on a tour");
        }
    }
}
