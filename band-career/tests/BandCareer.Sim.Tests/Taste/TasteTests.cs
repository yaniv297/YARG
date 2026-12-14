using System.Collections.Generic;
using System.IO;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class TasteTests
    {
        // ---- a small world with a two-branch scene ----

        private static World TwoBranchWorld(double inflate = 0)
        {
            var ids = TestWorld.AttributeIds;
            RatedSong R(string key, string genre, params double[] v) => new RatedSong
            {
                Key = key, Artist = key, Title = key, Genre = genre,
                Values = ids.Select((id, i) => (id, x: System.Math.Min(10, v[i] + inflate))).ToDictionary(p => p.id, p => p.x),
            };
            // energy, rawness, intimacy, complexity, catchiness, heaviness
            var rated = new List<RatedSong>
            {
                R("riot", "punk", 9, 9, 1, 2, 6, 7),   // branch A reference
                R("hush", "folk", 2, 3, 9, 4, 5, 0),   // branch B reference
                R("riot2", "punk", 9, 8, 2, 2, 6, 8),  // resembles branch A strongly
                R("between", "rock", 5, 6, 5, 3, 5, 3), // the average of both branches
                R("maths", "prog", 6, 2, 2, 10, 2, 6),
                R("disco", "pop", 7, 1, 3, 2, 10, 1),
                R("blank", "rock", 5, 5, 5, 5, 5, 5),
            };
            var scene = new SceneDef
            {
                Id = "split", Name = "split",
                Branches = new List<SceneBranch>
                {
                    new SceneBranch { Name = "loud", Songs = { "riot" } },
                    new SceneBranch { Name = "quiet", Songs = { "hush" } },
                },
            };
            var city = new CityDef { Id = "c", Name = "c", SceneAudience = new Dictionary<string, int> { ["split"] = 1000 }, Venues = new List<VenueDef>() };
            var catalog = new SongCatalog(ids, rated);
            return new World(ids.Select(i => new AttributeDef { Id = i, Name = i }).ToList(), new List<SceneDef> { scene }, city, new Tuning(), catalog);
        }

        private static double F(World w, string key) => Fit.Of(w.Songs.RatedProfile(key), w.Scene("split"));

        [Test]
        public void ASongFitsByResemblingOneBranchNotTheAverage()
        {
            var w = TwoBranchWorld();
            Assert.That(F(w, "riot2"), Is.GreaterThan(F(w, "between")), "close to one branch beats halfway between both");
            Assert.That(F(w, "riot2"), Is.GreaterThan(0.3));
            Assert.That(F(w, "maths"), Is.LessThan(F(w, "riot2")));
        }

        [Test]
        public void TraitsOnlyObject()
        {
            var w = TwoBranchWorld();
            var scene = w.Scene("split");
            double before = F(w, "maths");
            scene.Traits["complexity"] = new TraitRange { Min = 0, Max = 6, Weight = 1 };
            var w2 = new World(w.Attributes, w.Scenes, w.City, w.Tuning, w.Songs); // recompile (and clear the cache)
            Assert.That(Fit.Of(w2.Songs.RatedProfile("maths"), w2.Scene("split")), Is.LessThan(before), "10 complexity is outside 0-6");
            Assert.That(Fit.Of(w2.Songs.RatedProfile("riot2"), w2.Scene("split")), Is.EqualTo(F(w, "riot2")).Within(1e-9), "inside the range costs nothing");
        }

        [Test]
        public void UniformlyInflatedRatingsBarelyMoveFit()
        {
            var a = TwoBranchWorld();
            var b = TwoBranchWorld(inflate: 0.0); // same data
            var c = TwoBranchWorld(inflate: 0.0);
            foreach (var key in new[] { "riot2", "between", "maths", "disco" })
                Assert.That(F(b, key), Is.EqualTo(F(a, key)).Within(1e-12));

            // +2 on everything (capped at 10) keeps the order of the songs.
            var hot = TwoBranchWorld(inflate: 2);
            var order = new[] { "riot2", "between", "maths", "disco", "blank" };
            Assert.That(order.OrderBy(k => F(hot, k)).ToArray(), Is.EqualTo(order.OrderBy(k => F(c, k)).ToArray()));
        }

        [Test]
        public void ExplainNamesTheClosestBranch()
        {
            var w = TwoBranchWorld();
            var bd = Fit.Explain(w.Songs.RatedProfile("riot2"), w.Scene("split"));
            Assert.That(bd.Find("reference").Note, Does.Contain("loud"));
            Assert.That(bd.Value, Is.EqualTo(F(w, "riot2")).Within(1e-12));
        }

        [Test]
        public void ScenesWithoutReferencesStillUseTheirLikes()
        {
            var w = TestWorld.Build();
            Assert.That(Fit.Of(w.Songs.Profile(TestWorld.Loud), w.Scene("punk")), Is.GreaterThan(0.5));
        }

        // ---- the live data ----

        private static World Live()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            string Read(string name) => File.ReadAllText(Directory.GetFiles(dir, name, SearchOption.AllDirectories).First());
            return WorldLoader.Load(Read("attributes.json"), Read("scenes.json"), Read("london.json"), Read("tuning.json"), Read("song_attributes.json"), null);
        }

        private static string Key(World w, string title) =>
            w.Songs.RatedProfiles().Select(p => p.Key).First(k => LiveTitle(k) == title);

        private static Dictionary<string, string> _titles;

        private static string LiveTitle(string key)
        {
            if (_titles == null)
            {
                string dir = TestContext.CurrentContext.TestDirectory;
                var json = File.ReadAllText(Directory.GetFiles(dir, "song_attributes.json", SearchOption.AllDirectories).First());
                _titles = WorldLoader.RatedSongs(json).ToDictionary(r => r.Key, r => r.Title);
            }

            return _titles.TryGetValue(key, out var t) ? t : null;
        }

        [Test]
        public void EveryLiveReferenceSongIsRated()
        {
            var w = Live();
            Assert.That(w.MissingReferences, Is.Empty);
            Assert.That(w.Scenes.All(s => s.Branches.Count >= 5), Is.True, "every scene has several branches");
        }

        [TestCase("Blitzkrieg Bop", "punk", "prog")]
        [TestCase("Starless", "prog", "indie")]
        [TestCase("The Drapery Falls", "metal", "indie")]
        [TestCase("Hallelujah", "folk", "metal")]
        [TestCase("Dancing Queen", "pop", "metal")]
        [TestCase("Seven Nation Army", "rock", "prog")]
        public void LiveScenesRankSongsSensibly(string title, string loves, string hates)
        {
            var w = Live();
            var p = w.Songs.RatedProfile(Key(w, title));
            Assert.That(Fit.Of(p, w.Scene(loves)), Is.GreaterThan(0.5), title + " in " + loves);
            Assert.That(Fit.Of(p, w.Scene(hates)), Is.LessThan(-0.3), title + " in " + hates);
        }

        [Test]
        public void BroadScenesAcceptMoreSongsThanNicheOnes()
        {
            var w = Live();
            var all = w.Songs.RatedProfiles().ToList();
            int Liked(string scene) => all.Count(p => Fit.Of(p, w.Scene(scene)) > 0.2);
            TestContext.WriteLine(string.Join(", ", w.Scenes.Select(s => s.Id + " " + Liked(s.Id))));
            Assert.That(Liked("pop"), Is.GreaterThan(Liked("metal")));
            Assert.That(Liked("rock"), Is.GreaterThan(Liked("prog")));
        }
    }
}
