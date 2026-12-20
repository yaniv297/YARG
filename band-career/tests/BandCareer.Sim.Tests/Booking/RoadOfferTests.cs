using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>The road, step three (2026-12-20): promoters in other cities invite the band, bigger acts take it on tour.</summary>
    public class RoadOfferTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static World LiveWorld()
        {
            var dir = Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", "cities");
            var others = Directory.GetFiles(dir, "*.json").Where(f => Path.GetFileName(f) != "london.json").Select(File.ReadAllText).ToList();
            var w = WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"), null,
                Enumerable.Empty<LibrarySong>(), Live("publications.json"), null, null, Live("real_artists.json"), null, null, others);
            w.RoadLines = RoadOfferLines.Parse(Live("road_offers.json"));
            return w;
        }

        /// <summary>A band a dozen gigs in, with fans at home and in Leeds, and an indie world of acts around it.</summary>
        private static (World w, Career c, CareerState s) Band()
        {
            var w = LiveWorld();
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, new GameDate(0), Enumerable.Empty<LibrarySong>());
            foreach (var scene in w.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = scene.Id == "indie" ? 900 : 100, Devoted = 60 };
            s.FansAway["leeds"] = w.Scenes.ToDictionary(x => x.Id, x => x.Id == "indie" ? 150.0 : 20.0);
            var pub = w.City.Venues.OrderBy(v => v.Capacity).First();
            for (int i = 0; i < 12; i++) s.Gigs.Add(new GigRecord { Id = 1000 + i, VenueId = pub.Id, Date = new GameDate(i), Attendance = 50, Capacity = pub.Capacity });
            foreach (var a in w.RealArtists.Where(a => a.Scene == "indie").Take(30))
                s.MusicWorld.Artists[a.Key] = new WorldArtist { Active = true, Heat = 0.4 };
            s.Funds = 5000;
            return (w, c, s);
        }

        private static CareerState Weeks(Career c, CareerState s, int weeks, System.Func<CareerState, bool> until)
        {
            for (int i = 0; i < weeks && !until(s); i++)
            {
                s = s.Clone();
                s.Today = s.Today.AddDays(7);
                c.RoadWeek(s);
            }

            return s;
        }

        [Test]
        public void APromoterWhereTheBandHasFansInvitesItAndPaysForTheVan()
        {
            var (w, c, s) = Band();
            s = Weeks(c, s, 80, x => x.RoadOffers.Any(o => o.Kind == RoadOfferKinds.Invite));
            var offer = s.RoadOffers.First(o => o.Kind == RoadOfferKinds.Invite);
            var venue = w.City.Find(offer.Dates.Single().VenueId);
            Assert.That(w.IsAway(venue));
            var said = s.Inbox.Single(m => m.RoadOfferId == offer.Id);
            Assert.That(said.Title + said.Body, Does.Not.Contain("{"), "every placeholder filled");
            Assert.That(w.RoadLines.Invite.Lines.Any(l => said.Body.StartsWith(l.Substring(0, System.Math.Min(10, l.IndexOf('{') < 0 ? 10 : l.IndexOf('{'))))), "a line from the data");
            Assert.That(offer.Dates[0].Date.DaysSince(s.Today), Is.InRange(Career.InviteLeadMin, Career.InviteLeadMax));

            var o = c.AcceptRoadOffer(s, offer.Id);
            Assert.That(o.Value.Accepted, o.Value.Problem);
            var b = o.State.Bookings.Single(x => x.VenueId == venue.Id);
            Assert.That(b.Deal.Costs, Is.EqualTo(0), "the promoter pays for the van");
            Assert.That(c.OpenRoadOffers(o.State), Is.Empty);
            Assert.That(c.AcceptRoadOffer(o.State, offer.Id).Value.Accepted, Is.False, "only once");
        }

        [Test]
        public void ABiggerActTakesTheBandOnTourInFrontOfItsOwnCrowd()
        {
            var (w, c, s) = Band();
            s = Weeks(c, s, 120, x => x.RoadOffers.Any(o => o.Kind == RoadOfferKinds.Support));
            var offer = s.RoadOffers.First(o => o.Kind == RoadOfferKinds.Support);
            Assert.That(offer.Dates.Count, Is.InRange(4, 7));
            var said = s.Inbox.Single(m => m.RoadOfferId == offer.Id);
            Assert.That(said.Title + said.Body, Does.Not.Contain("{"));
            Assert.That(said.Title + said.Body, Does.Contain(w.RealArtist(offer.ArtistKey).Name));
            Assert.That(w.RealArtist(offer.ArtistKey).Scene, Is.EqualTo("indie"));
            Assert.That(offer.Dates.Select(d => w.CityOf(w.City.Find(d.VenueId)).Id).Distinct().Count(), Is.EqualTo(offer.Dates.Count));
            Assert.That(offer.Dates.All(d => w.IsAway(w.City.Find(d.VenueId))));

            var o = c.AcceptRoadOffer(s, offer.Id);
            Assert.That(o.Value.Accepted, o.Value.Problem);
            var tour = o.State.Tours.Single();
            var dates = o.State.Bookings.Where(b => b.TourId == tour.Id).ToList();
            Assert.That(dates.Count, Is.EqualTo(offer.Dates.Count));
            Assert.That(dates.All(b => b.Supporting == offer.ArtistKey));
            Assert.That(c.SlotMinutes(o.State, dates[0]), Is.EqualTo(Career.SupportTourMinutes));
            Assert.That(c.BillingOf(o.State, dates[0]), Is.EqualTo(Billing.Support));

            // The act's crowd fills the place, far more than the band would draw there alone.
            var venue = w.City.Find(dates[0].VenueId);
            var full = Attendance.Compute(w, o.State, venue, dates[0].Date, true);
            var alone = Attendance.Compute(w, s, venue, dates[0].Date, true);
            Assert.That(full.Attendance, Is.GreaterThanOrEqualTo((int) (venue.Capacity * 0.85)));
            Assert.That(full.Attendance, Is.GreaterThan(alone.Attendance * 2));
            Assert.That(c.OnTour(o.State, dates[0].Date));
        }
    }
}
