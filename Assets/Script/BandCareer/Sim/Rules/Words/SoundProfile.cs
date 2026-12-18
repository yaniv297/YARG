using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// What any bunch of songs sounds like together (the band's repertoire, a set, a record, one song): its mix of genres and
    /// where it sits on a few plain scales, quiet to loud, sad to happy and so on. Drawn as bars, never as numbers (Yaniv,
    /// 2026-12-18: "fewer words, more sliders"). Built from the same hidden standings as <see cref="SongCharacter"/>.
    /// </summary>
    public static class SoundProfile
    {
        /// <summary>
        /// One scale. A two-ended one has words at both ends ("Quiet", "Loud"); a one-ended one only at the top ("Catchy").
        /// Its position is the weighted mean of the songs' standings on its attributes (a negative weight counts the other way).
        /// </summary>
        public sealed class Axis
        {
            public readonly string Key, Low, High;
            public readonly (string Id, double Weight)[] Attributes;
            public bool TwoEnded => Low != null;

            public Axis(string key, string low, string high, params (string Id, double Weight)[] attributes)
            {
                Key = key;
                Low = low;
                High = high;
                Attributes = attributes;
            }

            /// <summary>The axis's standing for one song, in spreads from the library's usual value (above is towards High).</summary>
            public double StandingOf(IReadOnlyDictionary<string, double> standing)
            {
                double sum = 0, weights = 0;
                foreach (var (id, weight) in Attributes)
                {
                    if (!standing.TryGetValue(id, out var z)) continue;
                    sum += z * weight;
                    weights += Math.Abs(weight);
                }

                return weights > 0 ? sum / weights : 0;
            }
        }

        public static readonly Axis[] Axes =
        {
            new Axis("loud", "Quiet", "Loud", ("energy", 1)),
            new Axis("fierce", "Gentle", "Fierce", ("aggression", 1)),
            new Axis("happy", "Sad", "Happy", ("melancholy", -1), ("euphoria", 1)),
            new Axis("melodic", null, "Melodic", ("melodicism", 1)),
            new Axis("catchy", null, "Catchy", ("catchiness", 1)),
            new Axis("epic", null, "Epic", ("epicness", 1)),
            new Axis("dancey", null, "Danceable", ("danceability", 1)),
        };

        public static Axis AxisOf(string key) => Axes.FirstOrDefault(a => a.Key == key);

        /// <summary>How many spreads from the usual value reach most of the way to a bar's end.</summary>
        private const double Reach = 1.2;

        /// <summary>A standing (in spreads) as a place on a bar, 0..1, with the library's usual value in the middle.</summary>
        public static double Position(double standing) => 0.5 + 0.5 * Math.Tanh(standing / Reach);

        /// <summary>The genres shown by name; the rest are put together as "other".</summary>
        public const int MostGenres = 4;
        public const string OtherGenre = "other";

        public sealed class Result
        {
            /// <summary>Songs in the bunch, and how many of them the game knows the sound of (only those count on the scales).</summary>
            public int Songs, Known;
            /// <summary>Each axis's mean standing in spreads; hidden.</summary>
            public readonly Dictionary<string, double> Standing = new Dictionary<string, double>();
            /// <summary>Genre word ("indie rock") and its share of the songs, biggest first, adding up to one. Empty with no songs.</summary>
            public readonly List<(string Genre, double Share)> Genres = new List<(string, double)>();

            /// <summary>Where the bunch sits on the axis, 0..1, for drawing only. Middle when nothing is known.</summary>
            public double PositionOn(Axis axis) => Standing.TryGetValue(axis.Key, out var z) ? Position(z) : 0.5;

            public bool IsEmpty => Known == 0 && Genres.Count == 0;
        }

        /// <summary>The profile of any set of song keys; unknown and unrated songs count towards the genres only.</summary>
        public static Result Of(World world, IEnumerable<string> songKeys)
        {
            var result = new Result();
            var genres = new Dictionary<string, int>();
            var sums = Axes.ToDictionary(a => a.Key, a => 0.0);
            foreach (string key in (songKeys ?? Enumerable.Empty<string>()).Where(k => k != null).Distinct())
            {
                result.Songs++;
                string genre = GenreOf(world, key);
                genres[genre] = genres.TryGetValue(genre, out var n) ? n + 1 : 1;
                var standing = SongCharacter.Standing(world, key);
                if (standing == null) continue;
                result.Known++;
                foreach (var axis in Axes) sums[axis.Key] += axis.StandingOf(standing);
            }

            if (result.Known > 0)
                foreach (var axis in Axes) result.Standing[axis.Key] = sums[axis.Key] / result.Known;

            var ranked = genres.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key == OtherGenre ? 1 : 0).ThenBy(kv => kv.Key, StringComparer.Ordinal).ToList();
            int other = 0;
            foreach (var kv in ranked)
            {
                if (kv.Key != OtherGenre && result.Genres.Count < MostGenres) result.Genres.Add((kv.Key, kv.Value / (double) result.Songs));
                else other += kv.Value;
            }

            if (other > 0) result.Genres.Add((OtherGenre, other / (double) result.Songs));
            return result;
        }

        /// <summary>The song's genre in a word or two ("indie rock"), from its rating, else the library's; "other" if neither says.</summary>
        public static string GenreOf(World world, string songKey)
        {
            var catalog = world?.Songs;
            if (catalog == null) return OtherGenre;
            var song = catalog.Song(songKey);
            string rated = catalog.RatedProfile(songKey)?.Genre;
            return SongCharacter.GenreWords(rated) ?? SongCharacter.GenreWords(song?.Genre) ?? Plain(song?.Genre ?? rated) ?? OtherGenre;
        }

        private static string Plain(string genre)
        {
            genre = genre?.Trim().ToLowerInvariant();
            return string.IsNullOrEmpty(genre) ? null : genre;
        }
    }
}
