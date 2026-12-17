using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class NewBandSetLengthTests
    {
        private Career _career;

        [SetUp]
        public void Setup() => _career = TestWorld.Career();

        private VenueDef Pub => _career.World.City.Venue("punk-pub");
        private int Normal => _career.World.SlotMinutes(Pub);
        private int Short => System.Math.Min(Normal, _career.World.Tuning.Tiers.NewBandSlotMinutes);

        private int Support => System.Math.Min(Normal, _career.World.Tuning.Tiers.SupportSlotMinutes);

        private CareerState WithGigs(int n)
        {
            var s = TestWorld.NewBand(_career, 42).Clone();
            for (int i = 0; i < n; i++) s.Gigs.Add(new GigRecord { Id = i + 1, VenueId = "punk-pub", Date = new GameDate(i), Capacity = 100 });
            return s;
        }

        [Test]
        public void TheFirstGigsAreShortThenTheVenuesOwn()
        {
            Assert.That(_career.World.Tuning.Tiers.NewBandGigs, Is.EqualTo(4));
            Assert.That(Short, Is.LessThan(Normal), "the test venue's slot is longer than a new band's");
            var day = new GameDate(100);
            Assert.That(_career.SlotMinutes(WithGigs(0), Pub, day), Is.EqualTo(Short));
            Assert.That(_career.SlotMinutes(WithGigs(3), Pub, day), Is.EqualTo(Short));
            Assert.That(_career.SlotMinutes(WithGigs(4), Pub, day), Is.EqualTo(Support));
            Assert.That(_career.SlotMinutes(WithGigs(7), Pub, day), Is.EqualTo(Support));
            Assert.That(_career.SlotMinutes(WithGigs(8), Pub, day), Is.EqualTo(Normal));
            Assert.That(_career.BillingOf(WithGigs(0), day), Is.EqualTo(Billing.Opening));
            Assert.That(_career.BillingOf(WithGigs(4), day), Is.EqualTo(Billing.Support));
            Assert.That(_career.BillingOf(WithGigs(8), day), Is.EqualTo(Billing.Own));
        }

        [Test]
        public void GigsAlreadyBookedEarlierCount()
        {
            var s = WithGigs(2);
            s.Bookings.Add(new Booking { Id = 50, VenueId = "punk-pub", Date = new GameDate(40), Status = BookingStatus.Booked });
            s.Bookings.Add(new Booking { Id = 51, VenueId = "punk-pub", Date = new GameDate(60), Status = BookingStatus.Booked });
            s.Bookings.Add(new Booking { Id = 52, VenueId = "punk-pub", Date = new GameDate(30), Status = BookingStatus.Cancelled });

            Assert.That(_career.SlotMinutes(s, s.Bookings[0]), Is.EqualTo(Short), "the 3rd gig");
            Assert.That(_career.SlotMinutes(s, s.Bookings[1]), Is.EqualTo(Short), "the 4th gig");
            Assert.That(_career.SlotMinutes(s, Pub, new GameDate(70)), Is.EqualTo(Support), "a 5th");
            Assert.That(_career.SlotMinutes(s, Pub, new GameDate(50)), Is.EqualTo(Short), "between them: the 4th in date order");
        }

        [Test]
        public void ASpecialGigKeepsItsOwnLength()
        {
            var s = WithGigs(0);
            var b = new Booking { Id = 9, VenueId = "punk-pub", Date = new GameDate(20), Status = BookingStatus.Booked, Special = new SpecialGig { SetMinutes = 45 } };
            Assert.That(_career.SlotMinutes(s, b), Is.EqualTo(45));
        }
    }
}
