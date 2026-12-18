using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// What a song is like, in one plain line the way a fan would put it ("Breezy, gentle, easygoing indie rock, with an
    /// unhurried pace."), from its hidden attributes. Picks the traits that stand furthest from the library's usual values,
    /// high or low, so the words hint at the numbers without ever showing one. Only ever says what's good about a song
    /// (Yaniv, 2026-12-18): a low score either reads as a quality ("gentle", "laid-back") or is left out.
    /// Deterministic: the same song and library always give the same line.
    /// </summary>
    public static class SongCharacter
    {
        /// <summary>How far from the library's usual value (in spreads) an attribute has to be before it's worth a word.</summary>
        private const double Distinct = 1.0;
        /// <summary>Traits looked at: up to three become adjectives, and one more can give the "with" phrase.</summary>
        private const int MostTraits = 4;
        private const int MostAdjectives = 3;
        /// <summary>The smallest spread used, so an attribute every song shares doesn't make tiny differences look big.</summary>
        private const double MinSpread = 0.75;

        /// <summary>One way of putting a trait: a single adjective ("breezy") and/or a phrase that follows "with". Either may be null.</summary>
        public sealed class Phrase
        {
            public readonly string Adjective, With;
            /// <summary>Says both parts, not one or the other (a pair worth its two halves).</summary>
            public readonly bool Both;
            public Phrase(string adjective, string with, bool both = false)
            {
                Adjective = adjective;
                With = with;
                Both = both;
            }
        }

        /// <summary>attribute id -> (high, low). A null side has nothing nice to say and is never picked.</summary>
        public static readonly Dictionary<string, (Phrase High, Phrase Low)> Phrases = new Dictionary<string, (Phrase, Phrase)>
        {
            ["romantic"] = (new Phrase("romantic", "a lot of love in it"), null),
            ["catchiness"] = (new Phrase("catchy", "a hook that sticks"), null),
            ["accessibility"] = (new Phrase("friendly", "something for everyone"), null),
            ["sing_along"] = (new Phrase(null, "a chorus made for singing along"), null),
            ["danceability"] = (new Phrase("danceable", "a beat you can't sit still to"), null),
            ["heaviness"] = (new Phrase("heavy", "riffs that weigh a ton"), new Phrase("breezy", null)),
            ["energy"] = (new Phrase("high-energy", "no let-up"), new Phrase("relaxing", "an unhurried pace")),
            ["aggression"] = (new Phrase("fierce", "plenty of snarl"), new Phrase("gentle", null)),
            ["groove"] = (new Phrase("groovy", "a groove you can't help nodding to"), null),
            ["rawness"] = (new Phrase("raw", "the rough edges left on"), new Phrase("polished", "a lovely shine on it")),
            ["atmosphere"] = (new Phrase("atmospheric", "plenty of space and echo"), null),
            ["melancholy"] = (new Phrase("bittersweet", "a sad streak"), new Phrase("sunny", null)),
            ["emotional_intensity"] = (new Phrase("heartfelt", "the feelings turned right up"), new Phrase("mellow", null)),
            ["intimacy"] = (new Phrase("intimate", "the feel of someone singing just to you"), new Phrase(null, "a big, open sound")),
            ["playfulness"] = (new Phrase("playful", "a sense of humour"), null),
            ["complexity"] = (new Phrase("intricate", "plenty of twists and turns"), null),
            ["experimentalism"] = (new Phrase("adventurous", "some wonderfully odd ideas"), new Phrase("old-school", null)),
            ["technical_musicianship"] = (new Phrase(null, "some serious playing"), null),
            ["lyrical_emphasis"] = (new Phrase(null, "the words up front"), new Phrase(null, "the sound doing the talking")),
            ["lyrical_depth"] = (new Phrase("thoughtful", "lyrics worth a second listen"), null),
            ["euphoria"] = (new Phrase("uplifting", "a lift that gets the arms up"), null),
            ["melodicism"] = (new Phrase("melodic", "a lovely tune"), new Phrase(null, "the riff doing the work")),
            ["dynamics"] = (new Phrase(null, "big swells and quiet stretches"), null),
            ["epicness"] = (new Phrase("epic", "a build that ends big"), null),
        };

        /// <summary>Two traits that read better as one. Both must be among the song's picks, on the given sides.</summary>
        public static readonly (string A, bool AHigh, string B, bool BHigh, Phrase Says)[] Pairs =
        {
            ("dynamics", true, "heaviness", true, new Phrase(null, "a big, noisy climax")),
            ("heaviness", false, "aggression", false, new Phrase("breezy", "a lovely, relaxed feel", true)),
            ("dynamics", true, "epicness", true, new Phrase(null, "a slow build to a big finish")),
            ("melancholy", true, "intimacy", true, new Phrase("heartbreaking", null)),
            ("intimacy", true, "melodicism", true, new Phrase("romantic", null)),
            ("energy", true, "heaviness", true, new Phrase("thundering", null)),
            ("energy", true, "sing_along", true, new Phrase("rousing", "a chorus made for singing along", true)),
            ("playfulness", true, "danceability", true, new Phrase("fun", "a beat you can't sit still to")),
        };

        /// <summary>Genre (lowercased, letters only) -> the words for it at the end of the adjectives.</summary>
        private static readonly Dictionary<string, string> GenreNames = new Dictionary<string, string>
        {
            ["alternative"] = "alt rock", ["indierock"] = "indie rock", ["indie"] = "indie", ["classicrock"] = "classic rock", ["rock"] = "rock",
            ["poprock"] = "pop rock", ["hardrock"] = "hard rock", ["newwave"] = "new wave", ["pop"] = "pop", ["rbsoulfunk"] = "soul",
            ["punk"] = "punk", ["metal"] = "metal", ["heavymetal"] = "metal", ["hiphoprap"] = "hip hop", ["country"] = "country",
            ["prog"] = "prog", ["progressive"] = "prog", ["electronic"] = "electronic", ["rockroll"] = "rock and roll", ["folk"] = "folk",
            ["glam"] = "glam rock", ["grunge"] = "grunge", ["synthpopelectropop"] = "synthpop", ["dance"] = "dance", ["southernrock"] = "southern rock",
            ["psychedelic"] = "psychedelia", ["surfrock"] = "surf rock", ["emo"] = "emo", ["reggae"] = "reggae", ["blues"] = "blues", ["jazz"] = "jazz",
        };

        /// <summary>The line for a song nothing stands out in.</summary>
        public const string AllRounder = "A good all-rounder, with a bit of everything.";

        /// <summary>The library's usual value and spread for each attribute.</summary>
        public sealed class Norms
        {
            public readonly Dictionary<string, (double Mean, double Spread)> Values = new Dictionary<string, (double, double)>();

            public static Norms Of(IEnumerable<SongProfile> profiles, IReadOnlyList<string> attributeIds)
            {
                var list = profiles.ToList();
                var norms = new Norms();
                foreach (var id in attributeIds)
                {
                    if (list.Count == 0)
                    {
                        norms.Values[id] = (SongCatalog.Neutral, 2.0);
                        continue;
                    }

                    double mean = list.Average(p => p[id]);
                    double spread = Math.Sqrt(list.Average(p => (p[id] - mean) * (p[id] - mean)));
                    norms.Values[id] = (mean, Math.Max(MinSpread, spread));
                }

                return norms;
            }
        }

        private static SongCatalog _normsFor;
        private static Norms _norms;

        private static Norms NormsOf(SongCatalog catalog)
        {
            var cached = _norms;
            if (cached != null && ReferenceEquals(_normsFor, catalog)) return cached;
            cached = Norms.Of(catalog.RatedProfiles(), catalog.AttributeIds);
            _norms = cached;
            _normsFor = catalog;
            return cached;
        }

        private static SongProfile ProfileOf(World world, string songKey)
        {
            if (world?.Songs == null || songKey == null) return null;
            var catalog = world.Songs;
            var song = catalog.Song(songKey);
            var profile = song != null ? catalog.Profile(song) : catalog.RatedProfile(songKey);
            return profile == null || profile.Untagged ? null : profile;
        }

        /// <summary>The song's line, or null if it was never rated (a genre average says nothing about the song itself).</summary>
        public static string Describe(World world, string songKey)
        {
            var profile = ProfileOf(world, songKey);
            // The rating's genre can be blank or odd; the game library's genre for the song fills in for it.
            return profile == null ? null : Describe(profile, NormsOf(world.Songs), world.Songs.Song(songKey)?.Genre);
        }

        /// <summary>
        /// How far each attribute of the song sits from the library's usual value, in spreads (above is positive), or null if
        /// the song was never rated. The same measure the line is picked by; hidden, for filters that work in words.
        /// </summary>
        public static IReadOnlyDictionary<string, double> Standing(World world, string songKey)
        {
            var profile = ProfileOf(world, songKey);
            if (profile == null) return null;
            var standing = new Dictionary<string, double>();
            foreach (var kv in NormsOf(world.Songs).Values) standing[kv.Key] = (profile[kv.Key] - kv.Value.Mean) / kv.Value.Spread;
            return standing;
        }

        /// <summary>A short tag for lists: the song's first adjective ("Breezy"), or null.</summary>
        public static string Tag(World world, string songKey)
        {
            var profile = ProfileOf(world, songKey);
            if (profile == null) return null;
            var adjective = Qualities(Picks(profile, NormsOf(world.Songs))).Select(q => q.Adjective).FirstOrDefault(a => a != null);
            return adjective == null ? null : Capital(adjective);
        }

        /// <param name="libraryGenre">The game library's genre for the song, used when the profile's own doesn't name one.</param>
        public static string Describe(SongProfile profile, Norms norms, string libraryGenre = null)
        {
            var adjectives = new List<string>();
            string with = null;
            foreach (var q in Qualities(Picks(profile, norms)))
            {
                bool said = q.Adjective != null && adjectives.Count < MostAdjectives && !adjectives.Contains(q.Adjective);
                if (said) adjectives.Add(q.Adjective);
                if ((!said || q.Both) && with == null && q.With != null) with = q.With;
            }

            if (adjectives.Count == 0 && with == null) return AllRounder;
            string genre = GenreName(profile.Genre) ?? GenreName(libraryGenre);
            string line;
            if (adjectives.Count == 0) line = (genre ?? "a song") + " with " + with;
            else
            {
                line = genre != null ? string.Join(", ", adjectives) + " " + genre
                    : adjectives.Count == 1 ? adjectives[0]
                    : string.Join(", ", adjectives.Take(adjectives.Count - 1)) + " and " + adjectives[adjectives.Count - 1];
                if (with != null) line += ", with " + with;
            }

            return Capital(line) + ".";
        }

        /// <summary>A genre as the game says it ("indie rock"), or null for a blank or unknown one.</summary>
        public static string GenreWords(string genre) => GenreName(genre);

        private static string GenreName(string genre)
        {
            if (string.IsNullOrEmpty(genre)) return null;
            string key = new string(genre.ToLowerInvariant().Where(char.IsLetter).ToArray());
            return GenreNames.TryGetValue(key, out var name) ? name : null;
        }

        /// <summary>The most distinctive traits with something nice to say, furthest first; ties go to the attribute listed first.</summary>
        private static List<(string Id, bool High)> Picks(SongProfile profile, Norms norms)
        {
            var scored = new List<(string Id, bool High, double Z, int Order)>();
            int order = 0;
            foreach (var kv in norms.Values)
            {
                order++;
                if (!Phrases.TryGetValue(kv.Key, out var phrasing)) continue;
                double z = (profile[kv.Key] - kv.Value.Mean) / kv.Value.Spread;
                bool high = z > 0;
                if (Math.Abs(z) < Distinct || (high ? phrasing.High : phrasing.Low) == null) continue;
                scored.Add((kv.Key, high, Math.Abs(z), order));
            }

            return scored.OrderByDescending(s => s.Z).ThenBy(s => s.Order).Take(MostTraits).Select(s => (s.Id, s.High)).ToList();
        }

        /// <summary>The picks as phrases, in order, with any pair merged into one at the place of its first trait.</summary>
        private static List<Phrase> Qualities(List<(string Id, bool High)> picks)
        {
            var slots = picks.Select(p => p.High ? Phrases[p.Id].High : Phrases[p.Id].Low).ToList();
            var merged = new HashSet<int>();
            foreach (var pair in Pairs)
            {
                int a = picks.FindIndex(p => p.Id == pair.A && p.High == pair.AHigh);
                int b = picks.FindIndex(p => p.Id == pair.B && p.High == pair.BHigh);
                if (a < 0 || b < 0 || merged.Contains(a) || merged.Contains(b)) continue;
                merged.Add(a);
                merged.Add(b);
                slots[Math.Min(a, b)] = pair.Says;
                slots[Math.Max(a, b)] = null;
            }

            return slots.Where(s => s != null).ToList();
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
