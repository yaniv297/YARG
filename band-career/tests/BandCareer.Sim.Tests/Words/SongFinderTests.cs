using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class SongFinderTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static World RealWorld() => WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"),
            Live("song_attributes.json"), Enumerable.Empty<LibrarySong>());

        /// <summary>An indie band with a handful of the library's quieter songs.</summary>
        private static CareerState IndieBand(World world, int songs = 6)
        {
            var state = new CareerState();
            state.Fans["indie"] = new SceneFans { Casual = 120, Established = 30, Devoted = 10 };
            var quiet = world.Songs.RatedProfiles().OrderBy(p => p["energy"]).ThenBy(p => p.Key).Take(songs);
            foreach (var p in quiet) state.Repertoire[p.Key] = new RepertoireEntry { Song = new LibrarySong { Key = p.Key, Title = "Song " + p.Key, Artist = "Them" } };
            return state;
        }

        private static double Mean(World world, IEnumerable<string> keys, string id) => keys.Average(k => SongCharacter.Standing(world, k)[id]);

        [Test]
        public void ProfileWordsFollowTheVoice()
        {
            var words = SoundProfile.Axes.SelectMany(a => new[] { a.Low, a.High }).Where(w => w != null)
                .Concat(SongFinder.Steers.Select(s => s.Label)).Concat(SongFinder.Comparisons.Values.SelectMany(c => new[] { c.Up, c.Down }).Where(w => w != null))
                .Concat(new[] { SongFinder.LoveIt, SongFinder.LoveItHere });
            foreach (var w in words)
            {
                Assert.That(BannedWords.Find(w), Is.Null, w);
                Assert.That(w, Does.Not.Match(@"\d"), w);
            }
        }

        [Test]
        public void EveryAxisAndSteerUsesRealAttributes()
        {
            var ids = new HashSet<string>(RealWorld().Attributes.Select(a => a.Id));
            foreach (var a in SoundProfile.Axes) foreach (var (id, _) in a.Attributes) Assert.That(ids, Does.Contain(id), a.Key);
            foreach (var s in SongFinder.Steers) foreach (var (id, _) in s.Moves) Assert.That(ids, Does.Contain(id), s.Key);
            foreach (var id in SongFinder.Matched) Assert.That(ids, Does.Contain(id));
        }

        [Test]
        public void ALoudSetSitsFurtherTowardsLoudThanAQuietOne()
        {
            var world = RealWorld();
            var byEnergy = world.Songs.RatedProfiles().OrderBy(p => p["energy"]).Select(p => p.Key).ToList();
            var quiet = SoundProfile.Of(world, byEnergy.Take(10));
            var loud = SoundProfile.Of(world, byEnergy.Skip(byEnergy.Count - 10));
            var axis = SoundProfile.AxisOf("loud");
            Assert.That(loud.PositionOn(axis), Is.GreaterThan(0.75));
            Assert.That(quiet.PositionOn(axis), Is.LessThan(0.25));
            foreach (var a in SoundProfile.Axes)
                Assert.That(loud.PositionOn(a), Is.InRange(0.0, 1.0));
            Assert.That(loud.Genres.Sum(g => g.Share), Is.EqualTo(1).Within(1e-9));
            Assert.That(loud.Genres.Count, Is.LessThanOrEqualTo(SoundProfile.MostGenres + 1));
            Assert.That(loud.Known, Is.EqualTo(10));
        }

        [Test]
        public void NoSongsIsAnEmptyProfileInTheMiddle()
        {
            var world = RealWorld();
            var none = SoundProfile.Of(world, new string[0]);
            Assert.That(none.IsEmpty, Is.True);
            Assert.That(none.PositionOn(SoundProfile.Axes[0]), Is.EqualTo(0.5));
            var unknown = SoundProfile.Of(world, new[] { "no such song" });
            Assert.That(unknown.Known, Is.EqualTo(0));
            Assert.That(unknown.Genres.Single().Genre, Is.EqualTo(SoundProfile.OtherGenre));
        }

        [Test]
        public void TheFinderOffersAFullBatchOfSongsTheBandHasNot()
        {
            var world = RealWorld();
            var state = IndieBand(world);
            var finder = new SongFinder(world, state, SongFinder.Candidates(world, state.Repertoire.Keys));
            Assert.That(finder.Batch.Count, Is.EqualTo(SongFinder.BatchSize));
            Assert.That(finder.Batch.Select(s => s.Key).Distinct().Count(), Is.EqualTo(SongFinder.BatchSize));
            foreach (var s in finder.Batch)
            {
                TestContext.Out.WriteLine(s.Key + ": " + s.Reason);
                Assert.That(state.Repertoire.ContainsKey(s.Key), Is.False);
                Assert.That(s.Reason, Is.Not.Empty);
                Assert.That(BannedWords.Find(s.Reason), Is.Null, s.Reason);
                if (!s.Reason.StartsWith("Like ")) Assert.That(s.Reason, Does.Not.Match(@"\d"), s.Reason);
            }
        }

        [Test]
        public void LouderGivesLouderSongsAndQuieterTakesItBack()
        {
            var world = RealWorld();
            var state = IndieBand(world);
            var finder = new SongFinder(world, state, SongFinder.Candidates(world, state.Repertoire.Keys));
            var first = finder.Batch.Select(s => s.Key).ToList();
            finder.Push("louder");
            var louder = finder.Batch.Select(s => s.Key).ToList();
            Assert.That(Mean(world, louder, "energy"), Is.GreaterThan(Mean(world, first, "energy") + 0.5));
            finder.BackToOurSound();
            Assert.That(finder.IsSteered, Is.False);
            Assert.That(finder.Batch.Select(s => s.Key), Is.EqualTo(first));
        }

        [Test]
        public void SteersMoveTheirAttributes()
        {
            var world = RealWorld();
            var state = IndieBand(world);
            var candidates = SongFinder.Candidates(world, state.Repertoire.Keys);
            var plain = new SongFinder(world, state, candidates).Batch.Select(s => s.Key).ToList();
            foreach (var steer in SongFinder.Steers)
            {
                var finder = new SongFinder(world, state, candidates);
                finder.Push(steer.Key);
                var (id, push) = steer.Moves[0];
                double moved = Mean(world, finder.Batch.Select(s => s.Key), id) - Mean(world, plain, id);
                TestContext.Out.WriteLine(steer.Label + ": " + moved.ToString("0.00"));
                Assert.That(moved * push, Is.GreaterThan(0.3), steer.Label);
            }
        }

        [Test]
        public void SomethingDifferentDealsNewSongsAndBackToOurSoundStartsAgain()
        {
            var world = RealWorld();
            var state = IndieBand(world);
            var finder = new SongFinder(world, state, SongFinder.Candidates(world, state.Repertoire.Keys));
            var first = finder.Batch.Select(s => s.Key).ToList();
            finder.SomethingDifferent();
            Assert.That(finder.Batch.Select(s => s.Key).Intersect(first), Is.Empty);
            Assert.That(finder.Batch.Count, Is.EqualTo(SongFinder.BatchSize));
            finder.Push("epic");
            finder.BackToOurSound();
            Assert.That(finder.Batch.Select(s => s.Key), Is.EqualTo(first));
        }

        [Test]
        public void ChoosingASteerReplacesTheLastOneAndPressingItAgainDoesNotStack()
        {
            var world = RealWorld();
            var state = IndieBand(world);
            var finder = new SongFinder(world, state, SongFinder.Candidates(world, state.Repertoire.Keys));
            finder.Push("louder");
            finder.Push("louder");
            Assert.That(finder.Pressed.Single().Value, Is.EqualTo(SongFinder.SteerStrength));
            finder.Push("epic");
            Assert.That(finder.Pressed.Keys, Is.EqualTo(new[] { "epic" }));
            finder.Push("sadder");
            Assert.That(finder.Pressed.Keys, Is.EqualTo(new[] { "sadder" }));
        }

        [Test]
        public void EachVisitOffersDifferentSongsButTheSameVisitAlwaysTheSame()
        {
            var world = RealWorld();
            var state = IndieBand(world);
            var candidates = SongFinder.Candidates(world, state.Repertoire.Keys);
            List<string> Batch(int visit) => new SongFinder(world, state, candidates, visit).Batch.Select(s => s.Key).ToList();
            Assert.That(Batch(1), Is.EqualTo(Batch(1)));
            Assert.That(Batch(1), Is.Not.EqualTo(Batch(2)));
            Assert.That(Batch(1).Count, Is.EqualTo(SongFinder.BatchSize));
            Assert.That(Batch(0), Is.EqualTo(Batch(0)));
        }

        [Test]
        public void NotForUsSwapsInTheNextSongInItsPlace()
        {
            var world = RealWorld();
            var state = IndieBand(world);
            var finder = new SongFinder(world, state, SongFinder.Candidates(world, state.Repertoire.Keys));
            var before = finder.Batch.Select(s => s.Key).ToList();
            finder.Drop(before[2]);
            var after = finder.Batch.Select(s => s.Key).ToList();
            Assert.That(after.Count, Is.EqualTo(before.Count));
            Assert.That(after, Does.Not.Contain(before[2]));
            Assert.That(after[0], Is.EqualTo(before[0]));
            Assert.That(after[3], Is.EqualTo(before[3]));
            finder.BackToOurSound();
            Assert.That(finder.Batch.Select(s => s.Key), Does.Not.Contain(before[2]));
        }

        [Test]
        public void ABandWithNoSongsOrFansStillGetsSuggestions()
        {
            var world = RealWorld();
            var finder = new SongFinder(world, new CareerState(), SongFinder.Candidates(world, null));
            Assert.That(finder.Batch.Count, Is.EqualTo(SongFinder.BatchSize));
            Assert.That(finder.Batch.All(s => !s.Reason.Contains("your crowd") || s.Reason.StartsWith("Like")), Is.True);
        }
    }
}
