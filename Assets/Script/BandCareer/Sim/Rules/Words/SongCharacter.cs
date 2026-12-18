using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// What a song is like, in one plain line ("A sad one, with a lovely tune and the words up front."), from its hidden
    /// attributes. Picks the two or three that stand furthest from the library's usual values, high or low, so the words hint
    /// at the numbers without ever showing one. Deterministic: the same song and library always give the same line.
    /// </summary>
    public static class SongCharacter
    {
        /// <summary>How far from the library's usual value (in spreads) an attribute has to be before it's worth a word.</summary>
        private const double Distinct = 1.0;
        private const int MostTraits = 3;
        /// <summary>The smallest spread used, so an attribute every song shares doesn't make tiny differences look big.</summary>
        private const double MinSpread = 0.75;

        /// <summary>One way of putting an attribute: a head ("a sad one") to open the line, and a "with" phrase for after. A null head means it only works after "with".</summary>
        public sealed class Phrase
        {
            public readonly string Head, With;
            public Phrase(string head, string with)
            {
                Head = head;
                With = with;
            }
        }

        /// <summary>attribute id -> (high, low). A side left null reads badly and is never used.</summary>
        public static readonly Dictionary<string, (Phrase High, Phrase Low)> Phrases = new Dictionary<string, (Phrase, Phrase)>
        {
            ["catchiness"] = (new Phrase("a proper earworm", "a hook that won't leave you alone"), new Phrase("a slow grower", "no hook to speak of")),
            ["accessibility"] = (new Phrase("an easy one to love", "nothing to put anyone off"), new Phrase("an acquired taste", "plenty to put the casuals off")),
            ["sing_along"] = (new Phrase("a sing-along", "a chorus made for shouting back"), new Phrase("one to listen to, not sing", "nothing for the crowd to sing")),
            ["danceability"] = (new Phrase("a floor filler", "a beat you can't stand still to"), new Phrase("one for the head, not the feet", "nothing to dance to")),
            ["heaviness"] = (new Phrase("a heavy one", "a riff that weighs a ton"), new Phrase("a light one", "a light touch")),
            ["energy"] = (new Phrase("a flat-out belter", "no let-up"), new Phrase("a slow one", "a slow, easy pace")),
            ["aggression"] = (new Phrase("an angry one", "a snarl in it"), new Phrase("a gentle one", "no edge at all")),
            ["groove"] = (new Phrase("a groover", "a groove you nod along to"), new Phrase(null, "not much swing")),
            ["rawness"] = (new Phrase("a rough and ready one", "the rough edges left on"), new Phrase("a polished one", "a shiny finish")),
            ["atmosphere"] = (new Phrase("a moody one", "plenty of space and echo"), new Phrase("a dry, plain one", "a dry, close sound")),
            ["melancholy"] = (new Phrase("a sad one", "a sad streak"), new Phrase("a cheerful one", "not a cloud in the sky")),
            ["emotional_intensity"] = (new Phrase("a heart-on-sleeve one", "the feelings turned right up"), new Phrase("a cool customer", "a cool head")),
            ["intimacy"] = (new Phrase("a close, quiet confession", "the feel of someone singing just to you"), new Phrase("a big, public sort of song", "nothing private about it")),
            ["playfulness"] = (new Phrase("a daft one", "a sense of humour"), new Phrase("a serious one", "no jokes in it")),
            ["complexity"] = (new Phrase("a twisty one", "more twists and turns than most"), new Phrase("a simple one", "three chords and the truth")),
            ["experimentalism"] = (new Phrase("a strange one", "some odd ideas in it"), new Phrase("a by-the-book one", "nothing you haven't heard before")),
            ["technical_musicianship"] = (new Phrase("a show-off's song", "the chops on full display"), new Phrase("a no-frills one", "no showing off")),
            ["lyrical_emphasis"] = (new Phrase("a song about the words", "the words up front"), new Phrase("a song about the sound", "the words in the back seat")),
            ["lyrical_depth"] = (new Phrase("a thinker", "words worth a second look"), new Phrase("one that doesn't overthink it", "words that don't need much thought")),
            ["euphoria"] = (new Phrase("an arms-in-the-air one", "a lift that gets the arms up"), new Phrase("a down-to-earth one", "no big lift")),
            ["melodicism"] = (new Phrase("a tuneful one", "a lovely tune"), new Phrase("a song that's all riff", "more riff than tune")),
            ["dynamics"] = (new Phrase("a quiet-loud one", "big drops and builds"), new Phrase("a steady one", "one level all the way through")),
            ["epicness"] = (new Phrase("a big one that goes somewhere", "a build that ends big"), new Phrase("a no-fuss one", "no grand finale")),
        };

        /// <summary>Two traits that read better as one head. Both must be among the song's picks, on the given sides.</summary>
        public static readonly (string A, bool AHigh, string B, bool BHigh, string Head)[] Pairs =
        {
            ("dynamics", true, "epicness", true, "a slow builder that ends big"),
            ("energy", true, "sing_along", true, "a loud one made for shouting along"),
            ("melancholy", true, "intimacy", true, "a quiet heartbreaker"),
            ("energy", true, "heaviness", true, "a heavy, flat-out racket"),
            ("energy", false, "intimacy", true, "a hushed, late-night one"),
            ("playfulness", true, "danceability", true, "a daft one you can dance to"),
            ("lyrical_emphasis", false, "lyrical_depth", false, "one where the words hardly matter"),
            ("lyrical_emphasis", true, "lyrical_depth", true, "a wordsmith's song"),
        };

        /// <summary>The head when none of the song's traits makes one.</summary>
        private const string PlainHead = "a fairly plain one";

        /// <summary>The line for a song nothing stands out in.</summary>
        public const string AllRounder = "A solid all-rounder, nothing too far either way.";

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

        /// <summary>The song's line, or null if it was never rated (a genre average says nothing about the song itself).</summary>
        public static string Describe(World world, string songKey)
        {
            if (world?.Songs == null || songKey == null) return null;
            var catalog = world.Songs;
            var song = catalog.Song(songKey);
            var profile = song != null ? catalog.Profile(song) : catalog.RatedProfile(songKey);
            if (profile == null || profile.Untagged) return null;
            return Describe(profile, NormsOf(catalog));
        }

        /// <summary>
        /// How far each attribute of the song sits from the library's usual value, in spreads (above is positive), or null if
        /// the song was never rated. The same measure the line is picked by; hidden, for filters that work in words.
        /// </summary>
        public static IReadOnlyDictionary<string, double> Standing(World world, string songKey)
        {
            if (world?.Songs == null || songKey == null) return null;
            var catalog = world.Songs;
            var song = catalog.Song(songKey);
            var profile = song != null ? catalog.Profile(song) : catalog.RatedProfile(songKey);
            if (profile == null || profile.Untagged) return null;
            var standing = new Dictionary<string, double>();
            foreach (var kv in NormsOf(catalog).Values) standing[kv.Key] = (profile[kv.Key] - kv.Value.Mean) / kv.Value.Spread;
            return standing;
        }

        /// <summary>A short tag for lists: just the head of the line ("A sad one"), or null.</summary>
        public static string Tag(World world, string songKey)
        {
            if (world?.Songs == null || songKey == null) return null;
            var catalog = world.Songs;
            var song = catalog.Song(songKey);
            var profile = song != null ? catalog.Profile(song) : catalog.RatedProfile(songKey);
            if (profile == null || profile.Untagged) return null;
            var picks = Picks(profile, NormsOf(catalog));
            return picks.Count == 0 ? null : Capital(Compose(picks).Head);
        }

        public static string Describe(SongProfile profile, Norms norms)
        {
            var picks = Picks(profile, norms);
            if (picks.Count == 0) return AllRounder;
            var (head, withs) = Compose(picks);
            string line = Capital(head);
            if (withs.Count == 1) line += ", with " + withs[0];
            else if (withs.Count >= 2) line += ", with " + string.Join(", ", withs.Take(withs.Count - 1)) + " and " + withs[withs.Count - 1];
            return line + ".";
        }

        /// <summary>The most distinctive usable traits, furthest first; ties go to the attribute listed first.</summary>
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

        private static (string Head, List<string> Withs) Compose(List<(string Id, bool High)> picks)
        {
            foreach (var pair in Pairs)
            {
                int a = picks.FindIndex(p => p.Id == pair.A && p.High == pair.AHigh);
                int b = picks.FindIndex(p => p.Id == pair.B && p.High == pair.BHigh);
                if (a < 0 || b < 0) continue;
                var rest = picks.Where((p, i) => i != a && i != b).Select(p => PhraseOf(p).With).ToList();
                return (pair.Head, rest);
            }

            int first = picks.FindIndex(p => PhraseOf(p).Head != null);
            if (first < 0) return (PlainHead, picks.Select(p => PhraseOf(p).With).ToList());
            return (PhraseOf(picks[first]).Head, picks.Where((p, i) => i != first).Select(p => PhraseOf(p).With).ToList());
        }

        private static Phrase PhraseOf((string Id, bool High) pick) => pick.High ? Phrases[pick.Id].High : Phrases[pick.Id].Low;

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
