using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// What the song picker narrows the library down by, in words: what a song is like ("Sad", "Epic"), how well it suits the
    /// band's crowd ("a good fit"), its decade and its length. The numbers behind them stay hidden.
    /// </summary>
    public static class SongPicks
    {
        // ---- What a song is like ----

        /// <summary>One kind of song, from its hidden attributes: each trait high (or low) against the library's usual value.</summary>
        public sealed class Character
        {
            public readonly string Key, Label;
            public readonly (string Id, bool High)[] Traits;

            public Character(string key, string label, params (string Id, bool High)[] traits)
            {
                Key = key;
                Label = label;
                Traits = traits;
            }

            /// <summary>On average the traits sit this far (in spreads) the right side of the usual value...</summary>
            public const double Together = 0.7;
            /// <summary>...and none of them on the wrong side of it, give or take this.</summary>
            public const double EachAtLeast = 0.2;
            /// <summary>How far together this one needs; some kinds are common in a rock library and need less to stand out.</summary>
            public double Need = Together;

            /// <summary>True when the song is this kind; "standing" is <see cref="SongCharacter.Standing"/>, null for an unrated song.</summary>
            public bool Matches(IReadOnlyDictionary<string, double> standing)
            {
                if (standing == null) return false;
                double sum = 0;
                foreach (var (id, high) in Traits)
                {
                    if (!standing.TryGetValue(id, out var z)) return false;
                    double toward = high ? z : -z;
                    if (toward < EachAtLeast) return false;
                    sum += toward;
                }

                return sum / Traits.Length >= Need;
            }
        }

        public static readonly Character[] Characters =
        {
            new Character("epic", "Epic", ("epicness", true), ("dynamics", true)),
            new Character("dancey", "Dancey", ("danceability", true), ("groove", true)),
            new Character("sad", "Sad", ("melancholy", true)),
            new Character("rocking", "Rocking", ("energy", true), ("heaviness", true)) { Need = 0.45 },
            new Character("singalong", "Sing-alongs", ("sing_along", true), ("catchiness", true)),
            new Character("happy", "Happy", ("melancholy", false), ("euphoria", true)),
            new Character("angry", "Angry", ("aggression", true)),
            new Character("quiet", "Quiet ones", ("energy", false), ("intimacy", true)),
            new Character("heavy", "Heavy", ("heaviness", true)),
            new Character("builders", "Slow builders", ("dynamics", true), ("epicness", true), ("energy", false)),
            new Character("moody", "Moody", ("atmosphere", true)),
            new Character("strange", "Strange ones", ("experimentalism", true)),
            new Character("wordy", "Clever words", ("lyrical_emphasis", true), ("lyrical_depth", true)),
        };

        public static bool Is(World world, string songKey, Character character) => character.Matches(SongCharacter.Standing(world, songKey));

        // ---- Suits your crowd ----

        /// <summary>
        /// How much each scene counts when weighing a song for the band's crowd: its engaged fans in town (casual, established
        /// and devoted). With no fans yet, every scene of the city counts the same.
        /// </summary>
        public static Dictionary<string, double> CrowdWeights(World world, CareerState state)
        {
            var weights = new Dictionary<string, double>();
            if (state?.Fans != null)
            {
                foreach (var kv in state.Fans)
                {
                    int fans = kv.Value.Casual + kv.Value.Established + kv.Value.Devoted;
                    if (fans > 0 && world.Scenes.Any(s => s.Id == kv.Key)) weights[kv.Key] = fans;
                }
            }

            if (weights.Count == 0)
            {
                var scenes = world.City?.SceneAudience?.Keys.Where(id => world.Scenes.Any(s => s.Id == id)).ToList();
                if (scenes == null || scenes.Count == 0) scenes = world.Scenes.Select(s => s.Id).ToList();
                foreach (var id in scenes) weights[id] = 1;
            }

            double total = weights.Values.Sum();
            return weights.ToDictionary(kv => kv.Key, kv => kv.Value / total);
        }

        /// <summary>The song's fit with the crowd, −1..+1: each scene's fit, weighted. Hidden; only <see cref="FitWords"/> is shown.</summary>
        public static double CrowdFit(World world, IReadOnlyDictionary<string, double> weights, SongProfile song)
        {
            double fit = 0;
            foreach (var kv in weights) fit += kv.Value * Fit.Of(song, world.Scene(kv.Key));
            return fit;
        }

        public static double CrowdFit(World world, IReadOnlyDictionary<string, double> weights, LibrarySong song) =>
            CrowdFit(world, weights, world.Songs.Profile(song));

        /// <summary>The fit as the band would put it, best first. Each is reached at or above its line.</summary>
        public static readonly (double AtLeast, string Words)[] FitBands =
        {
            (0.35, "right up their street"),
            (0.1, "a good fit"),
            (-0.15, "worth a try"),
            (double.NegativeInfinity, "a stretch"),
        };

        public static string FitWords(double fit) => FitBands.First(b => fit >= b.AtLeast).Words;

        // ---- Year and length ----

        /// <summary>"The seventies", or null without a year.</summary>
        public static string Decade(int? year)
        {
            if (year == null || year <= 0) return null;
            int decade = year.Value / 10 * 10;
            switch (decade)
            {
                case 1950: return "The fifties";
                case 1960: return "The sixties";
                case 1970: return "The seventies";
                case 1980: return "The eighties";
                case 1990: return "The nineties";
                case 2000: return "The noughties";
                case 2010: return "The twenty-tens";
                case 2020: return "The twenty-twenties";
            }

            return decade < 1950 ? "Before the fifties" : "The future";
        }

        public const double ShortSeconds = 210, LongSeconds = 360;

        /// <summary>"Short ones", "Middling" or "Long ones".</summary>
        public static string Length(double seconds) => seconds < ShortSeconds ? "Short ones" : seconds >= LongSeconds ? "Long ones" : "Middling";
    }
}
