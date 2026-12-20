using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>Festivals, step one (2026-12-20): editions, posters, applying, the stage crowd.</summary>
    public class FestivalTests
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

        /// <summary>A rock band a dozen gigs in, in a world where every known act is active.</summary>
        private static (World w, Career c, CareerState s) Band()
        {
            var w = LiveWorld();
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, new GameDate(0), Enumerable.Empty<LibrarySong>());
            foreach (var scene in w.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = scene.Id == "rock" || scene.Id == "punk" ? 500 : 60, Devoted = 40 };
            var pub = w.City.Venues.OrderBy(v => v.Capacity).First();
            for (int i = 0; i < 15; i++) s.Gigs.Add(new GigRecord { Id = 1000 + i, VenueId = pub.Id, Date = new GameDate(i), Attendance = 50, Capacity = pub.Capacity });
            var rng = Rng.For(7, "test-heat");
            foreach (var a in w.RealArtists) s.MusicWorld.Artists[a.Key] = new WorldArtist { Active = true, Heat = rng.NextDouble() };
            s.Funds = 5000;
            return (w, c, s);
        }

        [Test]
        public void EveryFestivalHasAnEditionEachYearInItsMonthsOnAWeekend()
        {
            var (w, c, s) = Band();
            Assert.That(w.Festivals.Count, Is.GreaterThanOrEqualTo(30));
            foreach (var f in w.Festivals)
            {
                Assert.That(f.CityId, Is.Not.Null);
                Assert.That(f.Stages.All(st => w.City.Find(st.Venue.Id) == st.Venue));
                for (int year = 2002; year <= 2004; year++)
                {
                    var e = c.Edition(s, f.Id, year);
                    Assert.That(e.Year, Is.EqualTo(year));
                    Assert.That(f.Months, Does.Contain(e.First.Calendar.Month), f.Id);
                    Assert.That(e.Last.Calendar.DayOfWeek, Is.EqualTo(e.Days == 1 ? DayOfWeek.Saturday : DayOfWeek.Sunday), f.Id);
                    Assert.That(c.Edition(s, f.Id, year).First, Is.EqualTo(e.First), "the same every time");
                }
            }

            Assert.That(w.City.Venues.Any(v => v.FestivalId != null), Is.False, "stages are not venues you can book");
        }

        [Test]
        public void APosterBillsActiveActsThatFitWithTheBiggestOnTop()
        {
            var (w, c, s) = Band();
            var f = w.Festival("bloodstock");
            var poster = c.Poster(s, f.Id, 2003);
            Assert.That(poster.Days.Count, Is.EqualTo(c.Edition(s, f.Id, 2003).Days));
            var main = poster.Days[0].Stages.First(st => f.Stage(st.StageId).Kind == "main");
            var top = w.RealArtist(main.Keys[0]);
            Assert.That(top, Is.Not.Null);
            Assert.That(top.Affinity("metal"), Is.GreaterThanOrEqualTo(2), "a metal festival is headlined by a metal act: " + top.Name);
            Assert.That(s.MusicWorld.Artists[main.Keys[0]].Heat, Is.GreaterThan(s.MusicWorld.Artists[main.Keys.Last(k => k != null)].Heat * 0.8));
            Assert.That(JsonOf(c.Poster(s, f.Id, 2003)), Is.EqualTo(JsonOf(poster)), "the same poster every time");
            var keys = poster.Days.SelectMany(d => d.Stages).SelectMany(st => st.Keys).Where(k => k != null).ToList();
            Assert.That(keys.Distinct().Count(), Is.EqualTo(keys.Count), "nobody twice");

            s.MusicWorld.Artists[main.Keys[0]].Active = false;
            Assert.That(c.Poster(s, f.Id, 2003).Days.SelectMany(d => d.Stages).SelectMany(st => st.Keys), Does.Not.Contain(main.Keys[0]), "inactive acts never play");
        }

        [Test]
        public void NoActPlaysTwoFestivalsOnTheSameDate()
        {
            var (w, c, s) = Band();
            int shared = 0;
            for (int year = 2003; year <= 2004; year++)
            {
                var seen = new System.Collections.Generic.Dictionary<(string, int), string>();
                foreach (var f in w.Festivals.Where(f => f.Runs(year)))
                    foreach (var day in c.Poster(s, f.Id, year).Days)
                        foreach (var key in day.Stages.SelectMany(st => st.Keys).Where(k => k != null).Distinct())
                        {
                            Assert.That(seen.TryGetValue((key, day.Date.Day), out var other), Is.False, key + " at " + f.Id + " and " + other + " on " + day.Date);
                            seen[(key, day.Date.Day)] = f.Id;
                        }

                var byAct = seen.Keys.GroupBy(k => k.Item1);
                shared += byAct.Count(g => g.Select(k => seen[k]).Distinct().Count() > 1);
            }

            Assert.That(shared, Is.GreaterThan(0), "acts still play more than one festival a summer, on different dates");

            // An act on tour with the band that night isn't on a festival bill.
            var f2 = w.Festival("reading");
            var e = c.NextEdition(s, f2.Id);
            var top = c.Poster(s, f2.Id, e.Year).Days[0].Stages[0].Keys[0];
            s.Bookings.Add(new Booking { Id = s.TakeId(), VenueId = w.City.Venues[0].Id, Date = e.First, Status = BookingStatus.Booked, Supporting = top });
            Assert.That(c.Poster(s, f2.Id, e.Year).Days[0].Stages.SelectMany(st => st.Keys), Does.Not.Contain(top));
        }

        private static string JsonOf(object o) => Newtonsoft.Json.JsonConvert.SerializeObject(o);

        [Test]
        public void ASmallFestivalTakesAnApplicationAndPutsTheBandOnItsSmallestStage()
        {
            var (w, c, s) = Band();
            Assert.That(c.CantApply(s, "glastonbury"), Is.Not.Null, "too big to apply to");
            var f = w.Festival("2000trees");
            s.Today = new GameDate((int) (new System.DateTime(2008, 1, 1) - new System.DateTime(2001, 1, 1)).TotalDays); // it started in 2007
            var e = c.NextEdition(s, f.Id);
            s.Today = e.First.AddDays(-100);
            Assert.That(c.CantApply(s, f.Id), Is.Null);
            var o = c.ApplyToFestival(s, f.Id);
            s = o.State;
            Assert.That(c.CantApply(s, f.Id), Does.StartWith("You've applied"));

            s.Today = o.Value.AnswerOn;
            c.RoadWeek(s);
            var app = c.ApplicationFor(s, f.Id, e.Year);
            Assert.That(app.Status, Is.EqualTo(ApplicationStatus.Accepted), app.Reason);
            var b = s.Bookings.Single(x => x.Id == app.BookingId);
            Assert.That(b.Festival, Is.EqualTo(f.Id));
            Assert.That(e.Dates, Does.Contain(b.Date));
            var smallest = f.Stages.OrderByDescending(x => FestivalStageDef.Rank(x.Kind)).ThenBy(x => x.Capacity).First();
            Assert.That(b.VenueId, Is.EqualTo(smallest.Venue.Id));
            Assert.That(c.SlotMinutes(s, b), Is.EqualTo(Career.FestivalMinutes(smallest.Kind)));

            var crowd = Attendance.Compute(w, s, smallest.Venue, b.Date, true);
            Assert.That(crowd.Attendance, Is.GreaterThanOrEqualTo((int) (smallest.Capacity * Career.SlotFill(smallest.Kind) * 0.8)));
            Assert.That(crowd.Count(CrowdGroup.Curious), Is.GreaterThan(crowd.Attendance / 2), "mostly new faces");
            var poster = c.Poster(s, f.Id, e.Year);
            Assert.That(poster.Days.SelectMany(d => d.Stages).Count(st => st.Band >= 0), Is.EqualTo(1), "the band is on the poster");
        }

        [Test]
        public void ABandThatDoesNotFitHearsWhy()
        {
            var (w, c, s) = Band();
            foreach (var scene in w.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = scene.Id == "metal" ? 30 : 0 };
            s.Gigs.RemoveRange(2, s.Gigs.Count - 2);
            var f = w.Festival("cambridge-folk");
            var e = c.NextEdition(s, f.Id);
            s.Today = e.First.AddDays(-100);
            s = c.ApplyToFestival(s, f.Id).State;
            s.Today = s.Today.AddDays(Career.ApplyAnswerDays);
            c.RoadWeek(s);
            var app = c.ApplicationFor(s, f.Id, e.Year);
            Assert.That(app.Status, Is.EqualTo(ApplicationStatus.Declined));
            Assert.That(app.Reason, Is.Not.Empty);
            Assert.That(s.Bookings, Is.Empty);
        }
    }
}
