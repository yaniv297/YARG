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
        public void OnlyALegendaryBandWithTheSongsHeadlinesAndItsSetGrowsToAnHourAndAHalf()
        {
            var (w, c, s) = Band(60000);
            var f = w.Festival("reading");
            var main = f.Stages.Single(x => x.Kind == "main");
            Assert.That(c.Headliner(s, f, main), Is.False, "no songs out");
            for (int i = 0; i < 12; i++) s.Releases.Add(new Release { Id = 500 + i, Kind = ReleaseKind.Single, ASide = 900 + i });
            Assert.That(c.Headliner(s, f, main));
            Assert.That(Career.HeadlineMinutes(s), Is.EqualTo(60));
            s.Releases.Add(new Release { Id = 600, Kind = ReleaseKind.Album, Tracks = Enumerable.Range(950, 12).ToList() });
            Assert.That(Career.HeadlineMinutes(s), Is.EqualTo(90), "a big enough discography");
            s.Releases.Add(new Release { Id = 601, Kind = ReleaseKind.Album, Tracks = Enumerable.Range(950, 30).ToList() });
            Assert.That(Career.HeadlineMinutes(s), Is.EqualTo(90), "and never more");

            var e = c.NextEdition(s, f.Id);
            s.Today = e.First.AddDays(-100);
            var offer = new RoadOffer
            {
                Id = s.TakeId(), Kind = RoadOfferKinds.Festival, FestivalId = f.Id, Offered = s.Today, Closes = s.Today.AddDays(10), Status = OfferStatus.Open,
                Dates = { new RoadOfferDate { Date = e.First, VenueId = main.Venue.Id, Fee = Career.HeadlineFee(main), Headline = true } },
            };
            s.RoadOffers.Add(offer);
            s = c.AcceptRoadOffer(s, offer.Id).State;
            var b = s.Bookings.Single(x => x.Festival == f.Id);
            Assert.That(b.Headline);
            Assert.That(c.SlotMinutes(s, b), Is.EqualTo(90));
            Assert.That(c.BillingOf(s, b), Is.EqualTo(Billing.Own));
            var day = c.Poster(s, f.Id, e.Year).Days.First(d => d.Date == b.Date).Stages.First(st => st.StageId == main.Id);
            Assert.That(day.Band, Is.EqualTo(0), "top of the poster");
            Assert.That(Attendance.Compute(w, s, main.Venue, b.Date, true).Attendance, Is.GreaterThan(main.Capacity / 2));

            var (_, c2, small) = Band(1200);
            Assert.That(c2.Headliner(small, f, main), Is.False, "a band with a few fans never tops the bill");
        }

        private static (Booking b, Crowd crowd, FestivalCrowdFlow flow) Set(World w, Career c, CareerState s, string festival, int songs)
        {
            var f = w.Festival(festival);
            var stage = Career.Ladder(f)[0];
            var e = c.NextEdition(s, f.Id);
            var b = new Booking { Id = s.TakeId(), VenueId = stage.Venue.Id, Date = e.First, Status = BookingStatus.Booked, Festival = f.Id, Deal = new VenueDeal { Kind = DealKinds.Flat, Fee = 100 } };
            s.Bookings.Add(b);
            var crowd = Attendance.Compute(w, s, stage.Venue, b.Date, false);
            return (b, crowd, c.CrowdFlowFor(s, b, crowd, songs));
        }

        [Test]
        public void AFestivalCrowdGrowsWhenItGoesWellAndThinsWhenItDoesNotButFansStay()
        {
            var (w, c, s) = Band(1200);
            var (b, crowd, good) = Set(w, c, s, "reading", 8);
            Assert.That(good, Is.Not.Null);
            Assert.That(good.Watching, Is.EqualTo(crowd.Attendance));
            for (int i = 0; i < 8; i++) good.Step(0.65);
            Assert.That(good.Counts.Last(), Is.GreaterThan(good.Counts[0]), "word goes round");
            Assert.That(good.Watching, Is.LessThanOrEqualTo(good.Capacity));

            var bad = c.CrowdFlowFor(s, b, crowd, 8);
            for (int i = 0; i < 8; i++) bad.Step(0.05);
            Assert.That(bad.Counts.Last(), Is.LessThan(bad.Counts[0]));
            Assert.That(bad.Watching, Is.GreaterThanOrEqualTo((int) bad.Fans), "the band's own fans stay");
            Assert.That(bad.Counts.Last(), Is.GreaterThan(bad.Counts[0] / 5), "most people stay a set");

            var fine = c.CrowdFlowFor(s, b, crowd, 8);
            for (int i = 0; i < 8; i++) fine.Step(0.32);
            Assert.That(fine.Changes.All(ch => ch.Why.Contains(" on the ")), "a middling set only moves for the other stages");
            Assert.That(fine.Changes.Any(ch => ch.Delta < 0 && ch.Why.StartsWith("Some of them went off to catch ")), "another stage pulls some away");

            var again = c.CrowdFlowFor(s, b, crowd, 8);
            for (int i = 0; i < 8; i++) again.Step(0.65);
            Assert.That(again.Counts, Is.EqualTo(good.Counts), "the same every time");
            Assert.That(good.Watched(crowd).Attendance, Is.InRange(good.Counts.Min(), good.Counts.Max()));
            Assert.That(c.CrowdFlowFor(s, new Booking { VenueId = b.VenueId, Date = b.Date }, crowd, 8), Is.Null, "only at festivals");
        }

        [Test]
        public void AGoodSetEarnsTheNextStageUpAndABadOneNoCallBack()
        {
            var (w, c, s) = Band(1200);
            var f = w.Festival("2000trees");
            s.Today = new GameDate((int) (new System.DateTime(2008, 1, 1) - new System.DateTime(2001, 1, 1)).TotalDays); // it started in 2007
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
