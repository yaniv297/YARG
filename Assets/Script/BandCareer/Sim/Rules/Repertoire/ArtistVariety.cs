using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Spreads artists out wherever the game picks songs for the player (T53; DECISIONS "Yaniv's V2 songs rated
    /// (2026-12-15)"): the rated pool leans on a few artists, so a picked list takes at most a few songs by each. Only the
    /// game's own picks go through here; the player can still choose anything.
    /// </summary>
    public static class ArtistVariety
    {
        /// <summary>An artist name as the cap counts it: normalised like song keys, so "The Beatles" and "the beatles!" are one artist.</summary>
        public static string Key(string artist) => SongKey.Normalize(artist ?? "");

        /// <summary>
        /// The first <paramref name="count"/> items of <paramref name="ranked"/>, in order, skipping any that would take its
        /// artist past <paramref name="maxPerArtist"/> (0 or less: no cap). <paramref name="counts"/>, when given, holds the
        /// songs per artist already chosen elsewhere (an album's tracklist) and is updated with the picks. Songs with no artist
        /// name are never capped.
        /// </summary>
        public static List<T> Spread<T>(IEnumerable<T> ranked, Func<T, string> artistOf, int maxPerArtist, int count = int.MaxValue,
            IDictionary<string, int> counts = null)
        {
            counts = counts ?? new Dictionary<string, int>();
            var picks = new List<T>();
            foreach (var item in ranked ?? Enumerable.Empty<T>())
            {
                if (picks.Count >= count) break;
                string artist = Key(artistOf(item));
                if (artist.Length > 0 && maxPerArtist > 0)
                {
                    int n = counts.TryGetValue(artist, out var k) ? k : 0;
                    if (n >= maxPerArtist) continue;
                    counts[artist] = n + 1;
                }

                picks.Add(item);
            }

            return picks;
        }
    }

    public sealed partial class Career
    {
        /// <summary>
        /// Starting songs the game picks for a new band (and CareerSim's bands): the first <paramref name="count"/> of
        /// <paramref name="ranked"/> with at most variety.startingPerArtist per artist.
        /// </summary>
        public IReadOnlyList<LibrarySong> StartingSongs(IEnumerable<LibrarySong> ranked, int count) =>
            ArtistVariety.Spread(ranked.Where(s => s != null), s => s.Artist, Tuning.Variety.StartingPerArtist, count);

        /// <summary>
        /// New material the game picks for the band to learn (songs-to-learn suggestions, CareerSim's adoptions): the first
        /// <paramref name="count"/> of <paramref name="ranked"/> not already in the repertoire, with at most
        /// variety.suggestionsPerArtist per artist in the list.
        /// </summary>
        public IReadOnlyList<LibrarySong> NewMaterial(CareerState state, IEnumerable<LibrarySong> ranked, int count) =>
            ArtistVariety.Spread(ranked.Where(s => s != null && !state.Repertoire.ContainsKey(s.Key)), s => s.Artist, Tuning.Variety.SuggestionsPerArtist, count);
    }
}
