using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class RngTests
    {
        [Test]
        public void SameSeedAndPartsGiveTheSameNumbers()
        {
            var a = Rng.For(7, "gig", 3, "slot", 1);
            var b = Rng.For(7, "gig", 3, "slot", 1);
            for (int i = 0; i < 20; i++) Assert.That(a.NextDouble(), Is.EqualTo(b.NextDouble()));
        }

        [Test]
        public void DifferentPartsOrSeedsGiveDifferentNumbers()
        {
            Assert.That(Rng.For(7, "a", "bc").NextULong(), Is.Not.EqualTo(Rng.For(7, "ab", "c").NextULong()));
            Assert.That(Rng.For(7, "x").NextULong(), Is.Not.EqualTo(Rng.For(8, "x").NextULong()));
        }

        [Test]
        public void RangesStayInBounds()
        {
            var r = Rng.For(1, "bounds");
            for (int i = 0; i < 1000; i++)
            {
                double d = r.NextDouble();
                Assert.That(d, Is.GreaterThanOrEqualTo(0).And.LessThan(1));
                int n = r.Int(3, 9);
                Assert.That(n, Is.InRange(3, 8));
            }
        }
    }

    public class GameDateTests
    {
        [Test]
        public void DayZeroIsMondayFirstJanuaryYearOne()
        {
            var d = new GameDate(0);
            Assert.That(d.IsMonday, Is.True);
            Assert.That(d.ToString(), Is.EqualTo("Year 1 · Mon 1 January"));
            Assert.That(new GameDate(365).Year, Is.EqualTo(2));
        }
    }

    public class ResonanceTests
    {
        [Test]
        public void IsFixedPerSongAndSeed()
        {
            var t = new ResonanceTuning();
            Assert.That(Resonance.Live(5, "song", t), Is.EqualTo(Resonance.Live(5, "song", t)));
            var differentSeeds = Enumerable.Range(0, 20).Select(s => Resonance.Live((ulong) s, "song", t)).Distinct().Count();
            Assert.That(differentSeeds, Is.GreaterThan(15));
        }

        [Test]
        public void MostSongsAreNearNeutralAndFewAreExtreme()
        {
            var t = new ResonanceTuning();
            var values = Enumerable.Range(0, 20000).Select(i => Math.Abs(Resonance.Live(99, "s" + i, t))).ToList();
            double small = values.Count(v => v <= t.Small) / (double) values.Count;
            double large = values.Count(v => v > t.Medium) / (double) values.Count;
            Assert.That(small, Is.EqualTo(t.SmallShare).Within(0.02));
            Assert.That(large, Is.EqualTo(1 - t.SmallShare - t.MediumShare).Within(0.01));
            Assert.That(values.Max(), Is.LessThanOrEqualTo(t.Large));
        }
    }

    public class SongCatalogTests
    {
        [Test]
        public void FindsARatedSongByKey()
        {
            var p = TestWorld.Build().Songs.Profile(TestWorld.Loud);
            Assert.That(p.Untagged, Is.False);
            Assert.That(p["energy"], Is.EqualTo(9));
        }

        [Test]
        public void FallsBackToArtistAndTitleWhenTheKeyDiffers()
        {
            var p = TestWorld.Build().Songs.Profile(TestWorld.OtherMachine);
            Assert.That(p.Untagged, Is.False);
            Assert.That(p["rawness"], Is.EqualTo(9));
        }

        [Test]
        public void AnUnratedSongUsesItsGenreAverageAndIsFlagged()
        {
            var p = TestWorld.Build().Songs.Profile(TestWorld.Unrated);
            Assert.That(p.Untagged, Is.True);
            Assert.That(p["energy"], Is.EqualTo(5)); // the only rated "rock" song is Middle (all 5s)
        }

        [Test]
        public void MissingAttributesOfAnOlderRatingAreFilledFromTheGenre()
        {
            var rated = new List<RatedSong>
            {
                new RatedSong { Key = "a", Artist = "A", Title = "A", Genre = "punk", Values = new Dictionary<string, double> { ["energy"] = 8, ["rawness"] = 4 } },
                new RatedSong { Key = "b", Artist = "B", Title = "B", Genre = "punk", Values = new Dictionary<string, double> { ["energy"] = 2 } },
            };
            var catalog = new SongCatalog(new[] { "energy", "rawness" }, rated);
            var p = catalog.Profile(TestWorld.Lib("b", "B", "B", "punk", 100));
            Assert.That(p.Untagged, Is.False);
            Assert.That(p["energy"], Is.EqualTo(2));
            Assert.That(p["rawness"], Is.EqualTo(4));
        }

        [Test]
        public void PlaceholderIdZeroCountsAsNoId()
        {
            Assert.That(SongKey.From("0", null, "Megadeth", "Holy Wars"), Is.EqualTo("at:megadeth|holy wars"));
            Assert.That(SongKey.From("123", null, "A", "B"), Is.EqualTo("rb:123"));
        }
    }

    public class FitTests
    {
        [Test]
        public void ScenesHearTheSameSongDifferently()
        {
            var world = TestWorld.Build();
            var loud = world.Songs.Profile(TestWorld.Loud);
            Assert.That(Fit.Of(loud, world.Scene("punk")), Is.GreaterThan(0.5));
            Assert.That(Fit.Of(loud, world.Scene("folk")), Is.LessThan(-0.5));
            var quiet = world.Songs.Profile(TestWorld.Quiet);
            Assert.That(Fit.Of(quiet, world.Scene("folk")), Is.GreaterThan(Fit.Of(quiet, world.Scene("punk"))));
        }
    }

    public class CareerFoundationTests
    {
        [Test]
        public void ANewBandHasFriendsMoneyAndSongsButNoSceneFans()
        {
            var career = TestWorld.Career();
            var s = TestWorld.NewBand(career);
            Assert.That(s.Fans, Is.Empty);
            Assert.That(s.Funds, Is.EqualTo(career.Tuning.Start.Funds));
            Assert.That(s.Repertoire.Keys, Is.EquivalentTo(new[] { "loud", "quiet", "hook" }));
            Assert.That(s.Today, Is.EqualTo(new GameDate(0)));
        }

        [Test]
        public void AdoptingNeverChangesTheStateItWasGivenAndHasNoLimit()
        {
            var career = TestWorld.Career();
            var s = TestWorld.NewBand(career);
            var next = career.Adopt(s, TestWorld.Twisty).State;
            next = career.Adopt(next, TestWorld.Middle).State;
            next = career.Adopt(next, TestWorld.Middle).State;
            Assert.That(s.Repertoire.Count, Is.EqualTo(3));
            Assert.That(next.Repertoire.Count, Is.EqualTo(5));
        }

        [Test]
        public void StateSurvivesASaveAndLoad()
        {
            var career = TestWorld.Career();
            var s = TestWorld.NewBand(career);
            s.LastGigDate = new GameDate(12);
            s.FansIn("punk").Devoted = 7;
            s.Repertoire["loud"].Recent.Add(new ManualResult { Percent = 0.93, FullCombo = false, Date = new GameDate(3) });
            s.ReputationOf("loud").Scenes["punk"] = new SceneSongMemory { Known = 4.5, Attachment = 0.2, Evidence = 1 };
            s.Bookings.Add(new Booking { Id = 1, VenueId = "punk-pub", Date = new GameDate(9), Status = BookingStatus.Booked });

            var json = s.ToJson();
            var back = CareerState.FromJson(json);
            Assert.That(back.ToJson(), Is.EqualTo(json));
            Assert.That(back.LastGigDate, Is.EqualTo(new GameDate(12)));
            Assert.That(back.Fans["punk"].Devoted, Is.EqualTo(7));
            Assert.That(json, Does.Contain("\"Today\":0"));
        }

        [Test]
        public void AbilityIsTheBestThreeOfTheLastFive()
        {
            var e = new RepertoireEntry();
            foreach (var p in new[] { 0.40, 0.50, 0.97, 0.98, 0.60, 0.99, 0.70 })
                e.Recent.Add(new ManualResult { Percent = p });
            // last five: .97 .98 .60 .99 .70 -> best three .97 .98 .99
            Assert.That(Ability.Of(e, new SimulatedTuning()), Is.EqualTo(0.98).Within(1e-9));
            Assert.That(Ability.Of(new RepertoireEntry(), new SimulatedTuning()), Is.Null);
        }
    }

    public class LiveDataTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        [Test]
        public void TheRealWorldFilesLoadAndAgreeWithEachOther()
        {
            var world = WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"),
                null, Enumerable.Empty<LibrarySong>());
            var attributeIds = world.Attributes.Select(a => a.Id).ToHashSet();
            Assert.That(world.Attributes.Count, Is.EqualTo(24), "22 rated plus epicness (worked out until it is rated) plus romantic (descriptive)");
            Assert.That(world.Scenes.Count, Is.EqualTo(7));
            Assert.That(world.City.Name, Is.EqualTo("London"));
            Assert.That(world.City.Venues.Count, Is.GreaterThanOrEqualTo(20));
            foreach (var scene in world.Scenes)
            {
                Assert.That(attributeIds.IsSupersetOf(scene.Likes.Keys), scene.Id);
                Assert.That(world.SceneAudience(scene.Id), Is.GreaterThan(0), scene.Id);
            }

            foreach (var v in world.City.Venues)
            {
                Assert.That(v.Tier, Is.InRange(1, 5), v.Id);
                Assert.That(v.Scenes.Values.Sum(), Is.EqualTo(1).Within(1e-9), v.Id);
            }

            Assert.That(world.Tuning.Tiers.Fee[0], Is.EqualTo(60));
            Assert.That(world.Tuning.Reception.Execution.Fc, Is.EqualTo(0.12));
            Assert.That(world.Tuning.Reception.Execution.Curve.Length, Is.EqualTo(5));
            Assert.That(world.Tuning.Reception.FitKnee, Is.EqualTo(0.65));
        }

        /// <summary>12-16: a prog band with one room of its own spent its first months playing to other scenes' crowds.</summary>
        [Test]
        public void EverySceneHasAtLeastFourSmallVenuesOfItsOwn()
        {
            var world = WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"),
                null, Enumerable.Empty<LibrarySong>());
            foreach (var scene in world.Scenes)
            {
                int own = world.City.Venues.Count(v => v.Capacity <= 220 && v.Share(scene.Id) >= 0.4 && v.Affinity(scene.Id) >= 1);
                Assert.That(own, Is.GreaterThanOrEqualTo(4), scene.Id);
            }
        }

        [Test]
        public void TuningJsonMirrorsTheCodeDefaults()
        {
            // Every tuning change goes into both the code defaults and tuning.json; the release section included.
            var root = Newtonsoft.Json.Linq.JObject.Parse(Live("tuning.json"));
            Assert.That(root["release"], Is.Not.Null, "tuning.json has a release section");
            string fromFile = Newtonsoft.Json.JsonConvert.SerializeObject(WorldLoader.Tuning(Live("tuning.json")));
            var code = new Tuning();
            code.Events.Enabled = true; // world part 1: the live file switches events on; the code default stays off for tests
            string fromCode = Newtonsoft.Json.JsonConvert.SerializeObject(code);
            Assert.That(fromFile, Is.EqualTo(fromCode));
        }

        [Test]
        public void TheLoaderReplacesDictionariesAndCurvesInsteadOfMerging()
        {
            var t = WorldLoader.Tuning("{ \"release\": { \"worldSize\": { \"pop\": 5 }, \"wom\": 1.4 }, \"reception\": { \"execution\": { \"curve\": [[0.5, 0], [1, 0.1]] } } }");
            Assert.That(t.Release.WorldSize.Keys, Is.EquivalentTo(new[] { "pop" }));
            Assert.That(t.Release.Wom, Is.EqualTo(1.4));
            Assert.That(t.Release.LikeMid, Is.EqualTo(new ReleaseTuning().LikeMid), "missing fields keep the defaults");
            Assert.That(t.Reception.Execution.Curve.Length, Is.EqualTo(2));
            Assert.That(t.Reception.Execution.Fc, Is.EqualTo(new ExecutionTuning().Fc));
        }
    }
}
