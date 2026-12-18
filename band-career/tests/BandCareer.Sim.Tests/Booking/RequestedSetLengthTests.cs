using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>A band can ask for a shorter set than the slot when it books.</summary>
    public class RequestedSetLengthTests
    {
        private Career _career;

        [SetUp]
        public void Setup() => _career = TestWorld.Career();

        private VenueDef Pub => _career.World.City.Venue("punk-pub");

        private CareerState WithGigs(int n)
        {
            var s = TestWorld.NewBand(_career, 42).Clone();
            for (int i = 0; i < n; i++) s.Gigs.Add(new GigRecord { Id = i + 1, VenueId = "punk-pub", Date = new GameDate(i), Capacity = 100 });
            return s;
        }

        [Test]
        public void TheChoicesGoInTensUpToTheSlot()
        {
            Assert.That(Career.SetLengths(30), Is.EqualTo(new[] { 10, 20, 30 }));
            Assert.That(Career.SetLengths(15), Is.EqualTo(new[] { 10, 15 }));
            Assert.That(Career.SetLengths(75), Is.EqualTo(new[] { 10, 20, 30, 40, 50, 60, 70, 75 }));
            Assert.That(Career.SetLengths(10), Is.EqualTo(new[] { 10 }));
            Assert.That(Career.SetLengths(0), Is.Empty);
        }

        [Test]
        public void AShorterRequestIsTheSlotAndTheHeadlineCrowdExpectsIt()
        {
            var s = WithGigs(8);
            var day = new GameDate(100);
            int full = _career.SlotMinutes(s, Pub, day);
            Assert.That(full, Is.GreaterThan(20), "the test venue's own-show slot is longer than twenty minutes");
            var b = new Booking { Id = 60, VenueId = "punk-pub", Date = day, Status = BookingStatus.Booked, SetMinutes = 20 };
            s.Bookings.Add(b);
            Assert.That(_career.BillingOf(s, b), Is.EqualTo(Billing.Own));
            Assert.That(_career.SlotMinutes(s, b), Is.EqualTo(20));
            Assert.That(_career.ExpectedMinutes(s, b), Is.EqualTo(20));
            b.SetMinutes = null;
            Assert.That(_career.SlotMinutes(s, b), Is.EqualTo(full), "no request: the slot as before");
        }

        [Test]
        public void TheCrowdNeverExpectsMoreThanTheRequest()
        {
            foreach (int gigs in new[] { 0, 4, 8 })
            {
                var s = WithGigs(gigs);
                var b = new Booking { Id = 61, VenueId = "punk-pub", Date = new GameDate(100), Status = BookingStatus.Booked, SetMinutes = 10 };
                s.Bookings.Add(b);
                Assert.That(_career.SlotMinutes(s, b), Is.EqualTo(10), gigs + " gigs");
                Assert.That(_career.ExpectedMinutes(s, b), Is.LessThanOrEqualTo(10), gigs + " gigs");
            }
        }

        [Test]
        public void ARequestLongerThanTheSlotIsTheSlot()
        {
            var s = WithGigs(0);
            var b = new Booking { Id = 62, VenueId = "punk-pub", Date = new GameDate(100), Status = BookingStatus.Booked, SetMinutes = 90 };
            s.Bookings.Add(b);
            b.SetMinutes = null;
            int full = _career.SlotMinutes(s, b);
            b.SetMinutes = 90;
            Assert.That(_career.SlotMinutes(s, b), Is.EqualTo(full));
        }

        [Test]
        public void BookingWithAShorterSetKeepsIt()
        {
            var s = TestWorld.NewBand(_career);
            var date = _career.BookingDates(s, "punk-pub").First();
            int slot = _career.SlotMinutes(s, Pub, date);
            Assert.That(slot, Is.GreaterThan(10));
            var o = _career.RequestBooking(s, "punk-pub", date, false, 10);
            Assert.That(o.Value.Accepted, Is.True);
            Assert.That(o.Value.Booking.SetMinutes, Is.EqualTo(10));
            Assert.That(_career.SlotMinutes(o.State, o.Value.Booking), Is.EqualTo(10));
            Assert.That(o.State.Clone().Bookings.Single().SetMinutes, Is.EqualTo(10), "the copy keeps it");

            var full = _career.RequestBooking(s, "punk-pub", date, false, slot);
            Assert.That(full.Value.Booking.SetMinutes, Is.Null, "asking for the full slot is no request");
            var plain = _career.RequestBooking(s, "punk-pub", date);
            Assert.That(plain.Value.Booking.SetMinutes, Is.Null);
        }
    }
}
