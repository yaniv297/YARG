using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class SongCharacterTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static World RealWorld() => WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"),
            Live("song_attributes.json"), Enumerable.Empty<LibrarySong>());

        [Test]
        public void EveryPhraseFollowsTheVoice()
        {
            var phrases = SongCharacter.Phrases.Values.SelectMany(p => new[] { p.High, p.Low }).Where(p => p != null)
                .SelectMany(p => new[] { p.Head, p.With }).Where(l => l != null).Concat(SongCharacter.Pairs.Select(p => p.Head)).Append(SongCharacter.AllRounder);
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
            Assert.That(SongCharacter.Describe(world, "quiet"), Does.StartWith("A close, quiet confession").Or.StartWith("A hushed"));
            Assert.That(SongCharacter.Describe(world, "twisty"), Does.Contain("twist"));
            Assert.That(SongCharacter.Describe(world, "middle"), Is.EqualTo(SongCharacter.AllRounder));
            Assert.That(SongCharacter.Describe(world, "unrated"), Is.Null, "a genre average says nothing about the song");
            Assert.That(SongCharacter.Describe(world, "loud"), Is.EqualTo(SongCharacter.Describe(TestWorld.Build(), "loud")), "deterministic");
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
                Assert.That(line.Split(' ').Length, Is.LessThanOrEqualTo(30), line);
            }

            Assert.That(lines.Count(l => l == SongCharacter.AllRounder), Is.LessThan(lines.Count / 5), "most songs should stand out somehow");
            Assert.That(lines.Distinct().Count(), Is.GreaterThan(lines.Count / 3), "the lines should vary");
        }
    }
}
