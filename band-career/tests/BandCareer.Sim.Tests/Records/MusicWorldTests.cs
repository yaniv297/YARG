using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>The music world (2026-12-20): real artists put out real songs, a national chart, news, and the band only on merit.</summary>
    public class MusicWorldTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static readonly LibrarySong Taken = new LibrarySong { Key = "at:x", Artist = "The Beatles", Title = "And I Love Her", LengthSeconds = 150 };

        private static World LiveWorld() =>
            WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"), null,
                new[] { Taken }, Live("publications.json"), Live("events.json"), Live("cast.json"), Live("real_artists.json"), null, Live("world_songs.json"));

        [Test]
        public void AYearOfTheMusicWorldFillsTheChartWithRealSongsAndLeavesTheLibraryAlone()
        {
            var world = LiveWorld();
            Assert.That(world.WorldSongs.Count, Is.GreaterThan(2000));
            Assert.That(world.WorldSongs.Any(s => s.Title == "And I Love Her"), Is.False, "a library song is never put out");
            var c = new Career(world);
            var s = c.CreateBand("Test", 5, new GameDate(0), Enumerable.Empty<LibrarySong>());
            for (int i = 0; i < 60; i++) s = c.Continue(s).State;
            var chart = c.NationalChart(s);
            Assert.That(chart.Count, Is.EqualTo(Career.NationalChartLength));
            Assert.That(chart.All(e => e.RecordingId == null), "a new band isn't on the national chart");
            int artists = s.MusicWorld.Artists.Values.Count(a => a.Active);
            var news = s.MusicWorld.News.GroupBy(n => n.Kind).ToDictionary(g => g.Key, g => g.Count());
            TestContext.WriteLine("active " + artists + ", releases " + s.MusicWorld.Releases.Count + ", news " + string.Join(", ", news.Select(kv => kv.Key + " " + kv.Value))
                + ", top " + chart[0].Listens + " " + chart[0].ArtistName + " - " + chart[0].Title + ", 40th " + chart[39].Listens);
            Assert.That(artists, Is.InRange(150, 400));
            Assert.That(s.MusicWorld.Releases.Select(r => r.ArtistKey + "|" + r.Title).Distinct().Count(), Is.EqualTo(s.MusicWorld.Releases.Count));
            Assert.That(chart.Select(e => e.Place), Is.EqualTo(Enumerable.Range(1, chart.Count)));
            Assert.That(chart.Any(e => Career.IsChristmas(e.Title)), Is.False, "no Christmas songs in late February");

            // On to the week before Christmas: Christmas songs are back.
            while (!(s.Today.Calendar.Month == 12 && s.Today.Calendar.Day >= 18)) s = c.Continue(s).State;
            var december = c.NationalChart(s);
            TestContext.WriteLine("christmas: " + string.Join(", ", december.Take(10).Select(e => e.Place + " " + e.Title)));
            Assert.That(december.Take(10).Count(e => Career.IsChristmas(e.Title)), Is.GreaterThanOrEqualTo(2));
        }
    }
}
