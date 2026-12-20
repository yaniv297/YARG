using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>Festivals, step two (2026-12-20): festivals ask the band, and ask it back a stage higher.</summary>
    public class FestivalInviteTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static World LiveWorld()
        {
            var dir = Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", "cities");
            var others = Directory.GetFiles(dir, "*.json").Where(f => Path.GetFileName(f) != "london.json").Select(File.ReadAllText).ToList();
            var w = WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"), null,
                Enumerable.Empty<LibrarySong>(), Live("publications.json"), null, null, Live("real_artists.json"), null, null, others);
            w.SetFestivals(FestivalFile.Parse(Live("festivals.json")));
            return w;
        }

        private static (World w, Career c, CareerState s) Band(int rockFans)
        {
            var w = LiveWorld();
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, new GameDate(0), Enumerable.Empty<LibrarySong>());
            foreach (var scene in w.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = scene.Id == "rock" || scene.Id == "punk" ? rockFans : 20, Devoted = 20 };
            var pub = w.City.Venues.OrderBy(v => v.Capacity).First();
            for (int i = 0; i < 20; i++) s.Gigs.Add(new GigRecord { Id = 1000 + i, VenueId = pub.Id, Date = new GameDate(i), Attendance = 50, Capacity = pub.Capacity });
            foreach (var a in w.RealArtists) s.MusicWorld.Artists[a.Key] = new WorldArtist { Active = true, Heat = 0.4 };
            s.Funds = 5000;
            return (w, c, s);
        }

        private static RoadOffer WaitForOffer(Career c, CareerState s, int weeks)
        {
            for (int i = 0; i < weeks; i++)
            {
                s.Today = s.Today.AddDays(7);
                c.RoadWeek(s);
                var o = c.OpenRoadOffers(s).FirstOrDefault(x => x.Kind == RoadOfferKinds.Festival);
                if (o != null) return o;
            }

            return null;
        }

        [Test]
        public void AFestivalAsksTheBandOntoAStageItCouldFillAndAYesBooksIt()
        {
            var (w, c, s) = Band(1200);
            var offer = WaitForOffer(c, s, 104);
            Assert.That(offer, Is.Not.Null, "two years and nobody asked");
            var f = w.Festival(offer.FestivalId);
            var stage = f.Stages.Single(x => x.Venue.Id == offer.Dates[0].VenueId);
            Assert.That(stage.Capacity, Is.LessThanOrEqualTo(c.FestivalReach(s, f)));
            Assert.That(c.NextEdition(s, f.Id).Dates, Does.Contain(offer.Dates[0].Date));
            Assert.That(s.Inbox.Any(m => m.RoadOfferId == offer.Id));
            Assert.That(c.CantApply(s, f.Id), Does.StartWith("They've asked you"));

            var yes = c.AcceptRoadOffer(s, offer.Id);
            Assert.That(yes.Value.Accepted, yes.Value.Problem);
            s = yes.State;
            var b = s.Bookings.Single(x => x.Festival == f.Id);
            Assert.That(b.Deal.Fee, Is.EqualTo(Career.FestivalFee(stage.Kind)));
            Assert.That(c.SlotMinutes(s, b), Is.EqualTo(Career.FestivalMinutes(stage.Kind)));
            var app = c.ApplicationFor(s, f.Id, b.Date.Calendar.Year);
            Assert.That(app.Invited && app.Status == ApplicationStatus.Accepted && app.BookingId == b.Id);
            Assert.That(c.CantApply(s, f.Id), Is.Not.Null);
        }

        [Test]
        public void TheBigFestivalsWantAFollowingFirst()
        {
            var (w, c, s) = Band(100);
            Assert.That(c.StageFor(s, w.Festival("reading"), true), Is.Null);
            var small = c.StageFor(s, w.Festival("truck"), true);
            if (small != null) Assert.That(small.Capacity, Is.LessThanOrEqualTo(c.FestivalReach(s, w.Festival("truck"))));
        }

        [Test]
        public void AGoodSetEarnsTheNextStageUpAndABadOneNoCallBack()
        {
            var (w, c, s) = Band(1200);
            var f = w.Festival("2000trees");
            var ladder = Career.Ladder(f);
            var e = c.NextEdition(s, f.Id);
            s.FestivalHistory.Add(new FestivalAppearance { FestivalId = f.Id, Year = e.Year - 1, StageId = ladder[0].Id, Date = e.First.AddDays(-365), Reaction = 0.6 });
            Assert.That(c.StageFor(s, f, true).Id, Is.EqualTo(ladder[1].Id), "one up");

            s.Today = e.First.AddDays(-Career.FestInviteLeadMax);
            var offer = WaitForOffer(c, s, 15);
            Assert.That(offer, Is.Not.Null);
            Assert.That(offer.FestivalId, Is.EqualTo(f.Id), "the festival that knows you asks first");
            Assert.That(offer.Dates[0].VenueId, Is.EqualTo(ladder[1].Venue.Id));

            s.FestivalHistory[0].Reaction = 0.35;
            Assert.That(c.StageFor(s, f, true).Id, Is.EqualTo(ladder[0].Id), "the same stage again");
            s.FestivalHistory[0].Reaction = 0.1;
            Assert.That(c.StageFor(s, f, true), Is.Null, "not asked back");
        }
    }
}
