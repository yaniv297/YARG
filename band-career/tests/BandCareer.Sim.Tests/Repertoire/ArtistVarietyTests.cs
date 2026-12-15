using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// T53: where the game picks songs for the player, artists are spread out (DECISIONS "Yaniv's V2 songs rated
    /// (2026-12-15)"). The rated pool leans on a few artists; the player can still choose anything themselves.
    /// </summary>
    public class ArtistVarietyTests
    {
        private static LibrarySong S(string key, string artist) => TestWorld.Lib(key, artist, key, "rock", 200);

        private static string Artist(LibrarySong s) => ArtistVariety.Key(s.Artist);

        private static int MostByOneArtist(IEnumerable<LibrarySong> songs) =>
            songs.GroupBy(Artist).Where(g => g.Key.Length > 0).Select(g => g.Count()).DefaultIfEmpty(0).Max();

        /// <summary>A ranked pool that leans hard on one artist, like the real rated pool leans on Springsteen.</summary>
        private static List<LibrarySong> Lopsided() => new List<LibrarySong>
        {
            S("bs1", "Bruce Springsteen"), S("bs2", "Bruce Springsteen"), S("bs3", "bruce springsteen!"), S("ny1", "Neil Young"),
            S("bs4", "Bruce Springsteen"), S("ny2", "Neil Young"), S("ny3", "Neil Young"), S("tv1", "Television"), S("rn1", "Randy Newman"),
            S("ip1", "Iggy Pop"), S("bs5", "Bruce Springsteen"), S("ab1", "Andrew Bird"), S("ab2", "Andrew Bird"), S("pj1", "PJ Harvey"),
        };

        // ---- the shared helper ----

        [Test]
        public void TheHelperKeepsTheOrderAndCapsEachArtist()
        {
            var picked = ArtistVariety.Spread(Lopsided(), s => s.Artist, 2, 6);
            Assert.That(picked.Select(s => s.Key), Is.EqualTo(new[] { "bs1", "bs2", "ny1", "ny2", "tv1", "rn1" }));
            Assert.That(ArtistVariety.Key("Bruce Springsteen"), Is.EqualTo(ArtistVariety.Key("bruce  springsteen!")), "names are normalised like song keys");
        }

        [Test]
        public void TheHelperCountsWhatIsAlreadyChosenAndLeavesUnknownArtistsAlone()
        {
            var already = new Dictionary<string, int> { [ArtistVariety.Key("Neil Young")] = 2 };
            var picked = ArtistVariety.Spread(Lopsided(), s => s.Artist, 2, 100, already);
            Assert.That(picked.Any(s => s.Artist == "Neil Young"), Is.False, "two already chosen");
            Assert.That(already[ArtistVariety.Key("Bruce Springsteen")], Is.EqualTo(2), "the counts carry on for the caller");

            var nameless = new[] { S("x1", ""), S("x2", null), S("x3", "") };
            Assert.That(ArtistVariety.Spread(nameless, s => s.Artist, 1, 10), Has.Count.EqualTo(3), "no artist name, nothing to spread");
            Assert.That(ArtistVariety.Spread(Lopsided(), s => s.Artist, 0, 100), Has.Count.EqualTo(Lopsided().Count), "a cap of 0 means no cap");
        }

        // ---- a new band's starting songs ----

        [Test]
        public void ANewBandsStartingSongsHaveOneSongPerArtist()
        {
            var c = TestWorld.Career();
            Assert.That(c.Tuning.Variety.StartingPerArtist, Is.EqualTo(1));
            var start = c.StartingSongs(Lopsided(), 6);
            Assert.That(start, Has.Count.EqualTo(6));
            Assert.That(MostByOneArtist(start), Is.EqualTo(1));
            Assert.That(start.Select(s => s.Key), Is.EqualTo(new[] { "bs1", "ny1", "tv1", "rn1", "ip1", "ab1" }), "best-ranked first");

            var t = new Tuning();
            t.Variety.StartingPerArtist = 2;
            Assert.That(MostByOneArtist(TestWorld.Career(t).StartingSongs(Lopsided(), 6)), Is.EqualTo(2), "tunable");
        }

        // ---- songs picked for the band to learn ----

        [Test]
        public void NewMaterialPickedForTheBandSpreadsArtistsAndSkipsWhatItKnows()
        {
            var c = TestWorld.Career();
            var s = c.CreateBand("Band", 1, new GameDate(0), new[] { S("bs1", "Bruce Springsteen") });
            var picks = c.NewMaterial(s, Lopsided(), 8);
            Assert.That(picks.Select(x => x.Key), Does.Not.Contain("bs1"), "already in the repertoire");
            Assert.That(picks, Has.Count.EqualTo(8));
            Assert.That(MostByOneArtist(picks), Is.LessThanOrEqualTo(c.Tuning.Variety.SuggestionsPerArtist));
            Assert.That(picks.Count(x => Artist(x) == ArtistVariety.Key("Bruce Springsteen")), Is.EqualTo(c.Tuning.Variety.SuggestionsPerArtist),
                "a per-list cap: the one already adopted doesn't count against it");
        }

        // ---- album track suggestions (T41) ----

        [Test]
        public void AlbumSuggestionsKeepEachArtistToTheCapWithinTheList()
        {
            // A sad tracklist with no Beatles yet: all four sad Beatles songs fit, but the list holds at most the cap.
            foreach (int cap in new[] { 1, 3 })
            {
                var c = AlbumWorld.Career(t => { t.MaxTracksPerArtist = cap; t.SuggestCount = 30; });
                var (s, id) = AlbumWorld.Album(c, AlbumWorld.Band(c, "s1", "s2", "s3"), ReleaseKind.Album, "s1", "s2", "s3");
                var list = c.SuggestTracks(s, id);
                int beatles = list.Count(x => ArtistVariety.Key(x.Artist) == ArtistVariety.Key("The Beatles"));
                Assert.That(beatles, Is.InRange(1, cap), "cap " + cap);
            }
        }
    }
}
