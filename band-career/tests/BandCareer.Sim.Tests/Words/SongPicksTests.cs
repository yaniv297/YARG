using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class SongPicksTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static World RealWorld() => WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"),
            Live("song_attributes.json"), Enumerable.Empty<LibrarySong>());

        private static CareerState IndieBand()
        {
            var state = new CareerState();
            state.Fans["indie"] = new SceneFans { Casual = 120, Established = 30, Devoted = 10 };
            state.Fans["rock"] = new SceneFans { Casual = 20 };
            return state;
        }

        [Test]
        public void EveryLabelFollowsTheVoice()
        {
            var lines = SongPicks.Characters.Select(c => c.Label).Concat(SongPicks.FitBands.Select(b => b.Words))
                .Concat(new[] { 1955, 1965, 1975, 1985, 1995, 2005, 2015, 2025, 1930 }.Select(y => SongPicks.Decade(y)))
                .Concat(new double[] { 100, 300, 500 }.Select(SongPicks.Length));
            foreach (var line in lines)
            {
                Assert.That(BannedWords.Find(line), Is.Null, line);
                Assert.That(line, Does.Not.Match(@"\d"), line);
            }
        }

        [Test]
        public void EveryCharacterUsesRealAttributesAndPicksSomeButNotMost()
        {
            var world = RealWorld();
            var ids = new HashSet<string>(world.Attributes.Select(a => a.Id));
            var standings = world.Songs.RatedProfiles().Select(p => SongCharacter.Standing(world, p.Key)).ToList();
            foreach (var c in SongPicks.Characters)
            {
                foreach (var t in c.Traits) Assert.That(ids, Does.Contain(t.Id), c.Label);
                int n = standings.Count(c.Matches);
                TestContext.Out.WriteLine(c.Label + ": " + n + " of " + standings.Count);
                Assert.That(n, Is.GreaterThan(standings.Count / 50), c.Label + " finds almost nothing");
                Assert.That(n, Is.LessThan(standings.Count / 3), c.Label + " finds too much");
            }
        }

        [Test]
        public void SadSongsAreSadderThanCheerfulOnes()
        {
            var world = RealWorld();
            var sad = SongPicks.Characters.First(c => c.Key == "sad");
            var happy = SongPicks.Characters.First(c => c.Key == "happy");
            var keys = world.Songs.RatedProfiles().Select(p => p.Key).ToList();
            double Mean(SongPicks.Character c) => keys.Where(k => SongPicks.Is(world, k, c)).Average(k => world.Songs.RatedProfile(k)["melancholy"]);
            Assert.That(Mean(sad), Is.GreaterThan(Mean(happy) + 1));
            Assert.That(keys.Count(k => SongPicks.Is(world, k, sad) && SongPicks.Is(world, k, happy)), Is.EqualTo(0));
        }

        [Test]
        public void CrowdWeightsFollowTheFansOrTheCityWhenThereAreNone()
        {
            var world = RealWorld();
            var w = SongPicks.CrowdWeights(world, IndieBand());
            Assert.That(w["indie"], Is.EqualTo(160.0 / 180).Within(1e-9));
            Assert.That(w.ContainsKey("metal"), Is.False);

            var none = SongPicks.CrowdWeights(world, new CareerState());
            Assert.That(none.Count, Is.EqualTo(world.Scenes.Count));
            Assert.That(none.Values.Distinct().Count(), Is.EqualTo(1));
            Assert.That(SongPicks.CrowdWeights(world, null).Values.Sum(), Is.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void AnIndieCrowdPrefersIndieToMetalAndTheWordsSpreadOut()
        {
            var world = RealWorld();
            var weights = SongPicks.CrowdWeights(world, IndieBand());
            var ranked = world.Songs.RatedProfiles().Select(p => (p, fit: SongPicks.CrowdFit(world, weights, p))).OrderByDescending(x => x.fit).ToList();
            foreach (var x in ranked.Take(5)) TestContext.Out.WriteLine(x.p.Key + " " + x.fit.ToString("0.00") + " " + SongPicks.FitWords(x.fit));
            foreach (var band in SongPicks.FitBands)
                TestContext.Out.WriteLine(band.Words + ": " + ranked.Count(x => SongPicks.FitWords(x.fit) == band.Words));

            var indie = world.Scene("indie");
            var metal = world.Scene("metal");
            var top = ranked.Take(ranked.Count / 10).ToList();
            Assert.That(top.Average(x => Fit.Of(x.p, indie)), Is.GreaterThan(top.Average(x => Fit.Of(x.p, metal))));
            foreach (var band in SongPicks.FitBands)
                Assert.That(ranked.Count(x => SongPicks.FitWords(x.fit) == band.Words), Is.GreaterThan(0), band.Words + " is never said");
        }
    }
}
