using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>Asking a real act for a support slot (2026-12-21).</summary>
    public class ActAskTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static (World w, Career c, CareerState s) Band(int casual)
        {
            var dir = Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", "cities");
            var others = Directory.GetFiles(dir, "*.json").Where(f => Path.GetFileName(f) != "london.json").Select(File.ReadAllText).ToList();
            var w = WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"), null,
                Enumerable.Empty<LibrarySong>(), Live("publications.json"), null, null, Live("real_artists.json"), null, null, others);
            var c = new Career(w);
            var s = c.CreateBand("Test", 3, new GameDate(0), Enumerable.Empty<LibrarySong>());
            foreach (var scene in w.Scenes) s.Fans[scene.Id] = new SceneFans { Casual = scene.Id == "indie" ? casual : 50, Devoted = 40 };
            var pub = w.City.Venues.OrderBy(v => v.Capacity).First();
            for (int i = 0; i < 12; i++) s.Gigs.Add(new GigRecord { Id = 1000 + i, VenueId = pub.Id, Date = new GameDate(i), Attendance = 50, Capacity = pub.Capacity });
            foreach (var a in w.RealArtists.Where(a => a.Scene == "indie").Take(40))
                s.MusicWorld.Artists[a.Key] = new WorldArtist { Active = true, Heat = 0.4 };
            s.Funds = 5000;
            return (w, c, s);
        }

        [Test]
        public void AnActAnswersWithinAWeekAndANoWaitsHalfAYear()
        {
            var (w, c, s) = Band(3000);
            var acts = c.AskableActs(s);
            Assert.That(acts, Is.Not.Empty);
            Assert.That(acts.All(a => a.Problem == null));
            int yes = 0, no = 0;
            foreach (var act in acts.Take(30))
            {
                var o = c.AskAct(s, act.Key);
                Assert.That(o.Value, Does.StartWith("You've sent it"));
                var t = o.State;
                Assert.That(c.CantAskAct(t, act.Key), Does.StartWith("You've asked"));
                for (int d = 0; d < 3; d++)
                {
                    t = t.Clone();
                    t.Today = t.Today.AddDays(7);
                    c.RoadWeek(t);
                }

                var ask = t.ActAsks.Single();
                Assert.That(ask.Answered);
                if (ask.Yes)
                {
                    yes++;
                    var offer = t.RoadOffers.Single(r => r.ArtistKey == act.Key);
                    Assert.That(t.Inbox.Single(m => m.RoadOfferId == offer.Id).Title, Does.Contain("said yes"));
                }
                else
                {
                    no++;
                    Assert.That(c.CantAskAct(t, act.Key), Is.Not.Null, "half a year before asking again");
                    var later = t.Clone();
                    later.Today = later.Today.AddDays(Career.ActAskCooldownDays);
                    Assert.That(c.CantAskAct(later, act.Key), Is.Null);
                }
            }

            Assert.That(yes, Is.GreaterThan(0));
            Assert.That(no, Is.GreaterThan(0));
        }

        [Test]
        public void ASmallBandIsLessLikelyToBeTakenOnThanABigOne()
        {
            var (_, c, small) = Band(300);
            var (_, _, big) = Band(20000);
            var key = c.AskableActs(small).First().Key;
            Assert.That(c.ActYesChance(small, key, 0.8), Is.LessThan(c.ActYesChance(big, key, 0.8)));
            Assert.That(c.ActYesChance(small, key, 0.8), Is.LessThan(c.ActYesChance(small, key, 0.2)), "the bigger the act, the lower the odds");
        }

        [Test]
        public void ANewBandCantAskYet()
        {
            var (_, c, s) = Band(300);
            s.Gigs.Clear();
            Assert.That(c.CantAskAct(s, c.AskableActs(s).First().Key), Does.StartWith("Play a few more gigs"));
        }
    }
}
