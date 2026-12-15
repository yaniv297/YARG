using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class BookingTests
    {
        private Career _career;

        [SetUp]
        public void Setup() => _career = TestWorld.Career();

        private CareerState Band() => TestWorld.NewBand(_career);

        private Booking Book(ref CareerState s, string venue, int? day = null)
        {
            var date = day.HasValue ? new GameDate(day.Value) : _career.BookingDates(s, venue).First();
            var o = _career.RequestBooking(s, venue, date);
            Assert.That(o.Value.Accepted, Is.True, "expected " + venue + " to accept");
            s = o.State;
            return o.Value.Booking;
        }

        [Test]
        public void BookingDatesAreInTheLeadWindowAndSkipBusyNights()
        {
            var s = Band();
            var v = _career.World.City.Venue("punk-pub");
            var dates = _career.BookingDates(s, "punk-pub");
            Assert.That(dates, Is.Not.Empty);
            Assert.That(dates.Min().Day, Is.GreaterThanOrEqualTo(s.Today.Day + _career.World.LeadDaysMin(v)));
            Assert.That(dates.Max().Day, Is.LessThanOrEqualTo(s.Today.Day + _career.World.LeadDaysMax(v)));
            int window = _career.World.LeadDaysMax(v) - _career.World.LeadDaysMin(v) + 1;
            Assert.That(dates.Count, Is.LessThan(window), "some nights are busy");
            Assert.That(_career.BookingDates(s, "punk-pub"), Is.EqualTo(dates));
        }

        [Test]
        public void ATierOneVenueAcceptsAFreeDate()
        {
            var s = Band();
            var o = _career.RequestBooking(s, "punk-pub", _career.BookingDates(s, "punk-pub").First());
            Assert.That(o.Value.Accepted, Is.True);
            Assert.That(o.Value.Reason, Is.EqualTo(BookingRefusal.None));
            Assert.That(o.Value.Booking.Status, Is.EqualTo(BookingStatus.Booked));
            Assert.That(o.State.Bookings, Has.Count.EqualTo(1));
            Assert.That(s.Bookings, Is.Empty, "the given state is untouched");
            Assert.That(o.State.Inbox, Has.Count.EqualTo(1));
            Assert.That(o.Value.Breakdown, Is.Not.Null);
        }

        [Test]
        public void ABigVenueRefusesANewBandForLackOfDraw()
        {
            var s = Band();
            var date = _career.BookingDates(s, "big-hall").First();
            var o = _career.RequestBooking(s, "big-hall", date);
            Assert.That(o.Value.Accepted, Is.False);
            Assert.That(o.Value.Reason, Is.EqualTo(BookingRefusal.NotEnoughDraw));
            Assert.That(o.Value.Forecast.Attendance, Is.LessThan(o.Value.PeopleNeeded));
            Assert.That(o.State.Bookings, Is.Empty);
            Assert.That(o.State.Inbox, Has.Count.EqualTo(1), "a refusal is posted too");
        }

        [Test]
        public void ABigVenueAcceptsOnceTheBandCanFillIt()
        {
            var s = Band();
            s.Fans["pop"] = new SceneFans { Devoted = 1000, Casual = 500 };
            s.Funds = 5000; // MONEY T128: a door split needs its costs up front
            var o = _career.RequestBooking(s, "big-hall", _career.BookingDates(s, "big-hall").First());
            Assert.That(o.Value.Accepted, Is.True);
        }

        [Test]
        public void ADateOutsideTheListIsUnavailable()
        {
            var s = Band();
            var o = _career.RequestBooking(s, "punk-pub", s.Today);
            Assert.That(o.Value.Accepted, Is.False);
            Assert.That(o.Value.Reason, Is.EqualTo(BookingRefusal.DateUnavailable));
        }

        [Test]
        public void NeverTwoGigsOnOneDay()
        {
            var s = Band();
            var shared = _career.BookingDates(s, "punk-pub").Intersect(_career.BookingDates(s, "pop-bar")).First();
            Book(ref s, "punk-pub", shared.Day);
            Assert.That(_career.BookingDates(s, "pop-bar"), Does.Not.Contain(shared));
            Assert.That(_career.BookingDates(s, "punk-pub"), Does.Not.Contain(shared));
            var o = _career.RequestBooking(s, "pop-bar", shared);
            Assert.That(o.Value.Accepted, Is.False);
            Assert.That(o.Value.Reason, Is.EqualTo(BookingRefusal.DateUnavailable));
        }

        [Test]
        public void SeveralFutureBookingsAreFine()
        {
            var s = Band();
            Book(ref s, "punk-pub");
            Book(ref s, "pop-bar");
            Book(ref s, "folk-room");
            Assert.That(s.Bookings.Select(b => b.Date.Day).Distinct().Count(), Is.EqualTo(3));
            Assert.That(s.Bookings.Select(b => b.Id).Distinct().Count(), Is.EqualTo(3));
        }

        [Test]
        public void CancellingBeforeTheDayIsFreeButTheVenueSaysNotYetForTheCooldown()
        {
            var s = Band();
            var booking = Book(ref s, "punk-pub");
            int funds = s.Funds;
            var o = _career.CancelBooking(s, booking.Id);
            Assert.That(o.Value.Late, Is.False);
            Assert.That(o.Value.Cost, Is.EqualTo(0));
            Assert.That(o.State.Funds, Is.EqualTo(funds));
            Assert.That(o.State.Bookings.Single().Status, Is.EqualTo(BookingStatus.Cancelled));
            Assert.That(s.Bookings.Single().Status, Is.EqualTo(BookingStatus.Booked), "the given state is untouched");
            Assert.That(o.State.Inbox.Count, Is.GreaterThan(s.Inbox.Count));

            var cooldown = _career.Tuning.Booking.CancelCooldownDays;
            Assert.That(o.State.VenueWith("punk-pub").RefuseUntil, Is.EqualTo(s.Today.AddDays(cooldown)));
            var date = _career.BookingDates(o.State, "punk-pub").First();
            var refused = _career.RequestBooking(o.State, "punk-pub", date);
            Assert.That(refused.Value.Accepted, Is.False);
            Assert.That(refused.Value.Reason, Is.EqualTo(BookingRefusal.CancelledOnUs));

            var later = o.State.Clone();
            later.Today = s.Today.AddDays(cooldown);
            var ok = _career.RequestBooking(later, "punk-pub", _career.BookingDates(later, "punk-pub").First());
            Assert.That(ok.Value.Accepted, Is.True);
        }

        [Test]
        public void CancellingOnTheGigDayCostsMoneyBuzzAndALongerCooldown()
        {
            var s = Band();
            var booking = Book(ref s, "pop-bar", null);
            s.Today = booking.Date;
            s.Buzz = 0.3;
            int funds = s.Funds;
            var o = _career.CancelBooking(s, booking.Id);
            var tun = _career.Tuning;
            int expected = (int) System.Math.Round(tun.Booking.LateCancelShare * _career.World.GigCost(_career.World.City.Venue("pop-bar")));
            Assert.That(o.Value.Late, Is.True);
            Assert.That(o.Value.Cost, Is.EqualTo(expected));
            Assert.That(o.State.Funds, Is.EqualTo(funds - expected));
            Assert.That(o.State.Buzz, Is.EqualTo(0.3 - tun.Booking.LateCancelBuzz).Within(1e-9));
            Assert.That(o.State.VenueWith("pop-bar").RefuseUntil, Is.EqualTo(s.Today.AddDays(tun.Booking.LateCancelCooldownDays)));
            Assert.That(o.State.Bookings.Single().Status, Is.EqualTo(BookingStatus.Cancelled));
        }

        [Test]
        public void LateCancelNeverDropsBuzzBelowZero()
        {
            var s = Band();
            var booking = Book(ref s, "punk-pub");
            s.Today = booking.Date;
            s.Buzz = 0.01;
            Assert.That(_career.CancelBooking(s, booking.Id).State.Buzz, Is.EqualTo(0));
        }

        [Test]
        public void ARecentBadShowMakesTheVenueWaryAndSaysSo()
        {
            var tuning = new Tuning();
            tuning.Resolution.BadGigAcceptPenalty = 0.5;
            var career = TestWorld.Career(tuning);
            var s = TestWorld.NewBand(career);
            s.VenueWith("punk-pub").WaryUntil = s.Today.AddDays(30);
            var o = career.RequestBooking(s, "punk-pub", career.BookingDates(s, "punk-pub").First());
            Assert.That(o.Value.Accepted, Is.False);
            Assert.That(o.Value.Reason, Is.EqualTo(BookingRefusal.BadLastShow));

            s.VenueWith("punk-pub").WaryUntil = s.Today; // over
            Assert.That(career.RequestBooking(s, "punk-pub", career.BookingDates(s, "punk-pub").First()).Value.Accepted, Is.True);
        }
    }
}
