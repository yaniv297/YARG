using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class SongCharacterTests
    {
        /// <summary>Yaniv, 2026-12-18: say what a song is and what's lovely about it, never what it lacks.</summary>
        private static class PutDown
        {
            private static readonly string[] Phrases = { "simple", "no edge", "no jokes", "nothing to", "not much", "racket", "plain", "dumb", "tuneless", "stiff" };
            public static string Find(string line) => Phrases.FirstOrDefault(p => line.ToLowerInvariant().Contains(p));
        }

        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static World RealWorld() => WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"),
            Live("song_attributes.json"), Enumerable.Empty<LibrarySong>());

        [Test]
        public void EveryPhraseFollowsTheVoice()
        {
            var phrases = SongCharacter.Phrases.Values.SelectMany(p => new[] { p.High, p.Low }).Where(p => p != null)
                .Concat(SongCharacter.Pairs.Select(p => p.Says))
                .SelectMany(p => new[] { p.Adjective, p.With }).Where(l => l != null).Append(SongCharacter.AllRounder);
            foreach (var line in phrases)
            {
                Assert.That(BannedWords.Find(line), Is.Null, "banned word in: " + line);
                Assert.That(line, Does.Not.Match(@"\d"), line);
            }
        }

        [Test]
        public void EveryRealAttributeHasWords()
        {
            var world = RealWorld();
            foreach (var a in world.Attributes) Assert.That(SongCharacter.Phrases.ContainsKey(a.Id), a.Id);
        }

        [Test]
        public void TheTestSongsReadLikeThemselves()
        {
            var world = TestWorld.Build();
            Assert.That(SongCharacter.Describe(world, "quiet"), Does.Contain("intimate").IgnoreCase.Or.Contain("gentle").IgnoreCase.Or.Contain("breezy").IgnoreCase);
            Assert.That(SongCharacter.Describe(world, "twisty"), Does.Contain("intricate").IgnoreCase.Or.Contain("twists").IgnoreCase);
            Assert.That(SongCharacter.Describe(world, "middle"), Is.EqualTo(SongCharacter.AllRounder));
            Assert.That(SongCharacter.Describe(world, "hook"), Does.StartWith("Catchy").Or.Contain("hook"));
            Assert.That(SongCharacter.Describe(world, "unrated"), Is.Null, "a genre average says nothing about the song");
            Assert.That(SongCharacter.Describe(world, "loud"), Is.EqualTo(SongCharacter.Describe(TestWorld.Build(), "loud")), "deterministic");
        }

        [Test]
        public void ThePlayersOwnWordsComeThrough()
        {
            // Yaniv, 2026-12-18: "Heart and My Car" is "a breezy song, relaxing, melodic"; "Paint's Peeling" has "a distortion climax".
            var world = RealWorld();
            Assert.That(SongCharacter.Describe(world, "rb:100210352"), Does.StartWith("Breezy").And.Contain("relaxed"));
            Assert.That(SongCharacter.Describe(world, "at:rilo kiley|paint s peeling"), Does.Contain("a big, noisy climax"));

            // Its rating has no genre; the game library's does.
            var paint = new LibrarySong { Key = "rb:paint", Artist = "Rilo Kiley", Title = "Paint's Peeling", Genre = "Indie Rock", LengthSeconds = 250 };
            var withLibrary = WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"),
                Live("song_attributes.json"), new[] { paint });
            Assert.That(SongCharacter.Describe(withLibrary, "rb:paint"), Does.Contain("indie rock").And.Contain("a big, noisy climax"));
            TestContext.Progress.WriteLine("LINE library paint | " + SongCharacter.Describe(withLibrary, "rb:paint"));
            foreach (var key in new[] { "rb:100210352", "at:radiohead|creep", "rb:1005629", "rb:776798532", "rb:17153853", "rb:669133212", "rb:1682700749", "at:rilo kiley|paint s peeling" })
                TestContext.Progress.WriteLine("LINE " + key + " | " + SongCharacter.Describe(world, key));
        }

        [Test]
        public void RealSongsGetVariedCleanLines()
        {
            var world = RealWorld();
            var lines = world.Songs.RatedProfiles().Select(p => SongCharacter.Describe(world, p.Key)).ToList();
            Assert.That(lines, Has.None.Null);
            foreach (var line in lines.Distinct())
            {
                Assert.That(BannedWords.Find(line), Is.Null, line);
                Assert.That(line, Does.Not.Match(@"\d"), line);
                Assert.That(line.Split(' ').Length, Is.LessThanOrEqualTo(20), line);
                Assert.That(PutDown.Find(line), Is.Null, "never put a song down: " + line);
            }

            Assert.That(lines.Count(l => l == SongCharacter.AllRounder), Is.LessThan(lines.Count / 5), "most songs should stand out somehow");
            Assert.That(lines.Distinct().Count(), Is.GreaterThan(lines.Count / 3), "the lines should vary");
        }
    }
}
