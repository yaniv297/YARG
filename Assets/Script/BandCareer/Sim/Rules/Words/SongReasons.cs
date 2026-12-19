using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Why a song went down the way it did on one night, in words: who in the crowd took to it or didn't, and what about the
    /// song or the playing did it (Yaniv, 2026-12-17: "communicating why particular songs connected with the audience").
    /// No numbers, and nothing about how it would do anywhere else.
    /// </summary>
    public static partial class Words
    {
        /// <summary>People of a kind needed before they're worth a sentence.</summary>
        private const int EnoughPeople = 4;
        private const double Apart = 0.18, LiveMagic = 0.12;

        private static readonly Dictionary<string, string> CrowdNames = new Dictionary<string, string>
        {
            ["indie"] = "the indie crowd", ["rock"] = "the rock crowd", ["pop"] = "the pop fans", ["punk"] = "the punks",
            ["metal"] = "the metal fans", ["folk"] = "the folk crowd", ["prog"] = "the prog fans",
        };

        // What a song with plenty of something does to people who like it. The first that fits the song best is used.
        private static readonly (string id, string[] lines)[] Pulls =
        {
            ("sing_along", new[] { "They were singing the chorus back by the end.", "Half of them knew the words by the second chorus.", "It's a chorus people can't help joining in with." }),
            ("catchiness", new[] { "It's the one people were humming at the bar afterwards.", "It sticks in the head, and it stuck.", "The hook did the work." }),
            ("danceability", new[] { "It got people dancing.", "Feet moved, then everything else did." }),
            ("energy", new[] { "The speed of it woke everybody up.", "It had the front row bouncing." }),
            ("heaviness", new[] { "The weight of it went straight through the floor.", "Heads went down and hair went everywhere." }),
            ("aggression", new[] { "The anger in it was catching.", "It started a small, polite mosh pit." }),
            ("rawness", new[] { "They liked it rough round the edges.", "The scruffier it got, the more they liked it." }),
            ("melancholy", new[] { "The sadness in it got to people.", "It went quiet, the good kind of quiet." }),
            ("emotional_intensity", new[] { "People felt that one.", "A few of them looked like they needed a minute." }),
            ("intimacy", new[] { "People stopped talking and leaned in.", "It felt like it was being sung to each of them." }),
            ("atmosphere", new[] { "The sound of it filled the whole place.", "People shut their eyes for that one." }),
            ("dynamics", new[] { "The build in it carried everybody along.", "When it finally let go, so did they." }),
            ("technical_musicianship", new[] { "People were watching fingers.", "The playing on it made musicians in the crowd go quiet." }),
            ("playfulness", new[] { "It made people grin.", "The daftness of it won them over." }),
            ("melodicism", new[] { "The tune won them over.", "It's a lovely tune, and they noticed." }),
            ("groove", new[] { "The groove did it.", "Nobody could stand still." }),
        };

        // An attribute outside what a crowd puts up with: too little, too much.
        private static readonly Dictionary<string, (string low, string high)> Objections = new Dictionary<string, (string, string)>
        {
            ["rawness"] = ("too polished", "too scruffy"), ["heaviness"] = ("too light", "too heavy"), ["energy"] = ("too sleepy", "too frantic"),
            ["aggression"] = ("too polite", "too angry"), ["complexity"] = ("too simple", "too fiddly"), ["experimentalism"] = ("too safe", "too strange"),
            ["technical_musicianship"] = ("too basic", "too showy"), ["accessibility"] = ("too hard to get into", "too obvious"),
            ["catchiness"] = ("short of a tune to take home", "too sugary"), ["groove"] = ("too stiff", "too slinky"), ["danceability"] = ("impossible to dance to", "too much like a disco"),
            ["intimacy"] = ("too big and loud", "too quiet and close"), ["melodicism"] = ("short of a tune", "too pretty"), ["sing_along"] = ("hard to sing along to", "too much of a singalong"),
            ["atmosphere"] = ("too plain", "too dreamy"), ["playfulness"] = ("too serious", "too silly"), ["lyrical_depth"] = ("a bit thin in the words", "too wordy"),
            ["melancholy"] = ("too cheerful", "too gloomy"), ["emotional_intensity"] = ("too cool", "too much"),
        };

        public static string WhySong(World world, CareerState state, GigResult gig, GigSlotResult slot)
        {
            if (slot.Reaction == null || slot.Performance == null || slot.Performance.Outcome == SlotOutcome.Skipped) return null;
            if (!state.Repertoire.TryGetValue(slot.SongKey, out var entry)) return null;
            var t = world.Tuning;
            var rng = Rng.For(state.Seed, "words", "why", gig.Record.Id, slot.SongKey);
            if (slot.Performance.Outcome == SlotOutcome.Rough) return "It fell apart halfway, and everybody heard it.";
            if (slot.Performance.Outcome == SlotOutcome.Slowed) return "Slowed down like that, it never got going.";

            var profile = world.Songs.Profile(entry.Song);
            var kinds = slot.Reaction.Segments.Where(s => s.Segment.SceneId != null && s.Segment.Group != CrowdGroup.Friends && s.Segment.Count > 0)
                .GroupBy(s => s.Segment.SceneId)
                .Select(g => (scene: g.Key, n: g.Sum(s => s.Segment.Count), r: g.Sum(s => s.Total * s.Segment.Count) / g.Sum(s => s.Segment.Count)))
                .Where(k => k.n >= EnoughPeople).OrderByDescending(k => k.r).ThenBy(k => k.scene, StringComparer.Ordinal).ToList();
            double reaction = slot.Reaction.Reaction;
            bool good = reaction >= t.Words.ReactionFine;
            var parts = new List<string>();

            if (kinds.Count > 1 && kinds[0].r - kinds[kinds.Count - 1].r >= Apart)
            {
                string best = Crowd(world, kinds[0].scene), worst = Crowd(world, kinds[kinds.Count - 1].scene);
                string objection = Objection(world, profile, kinds[kinds.Count - 1].scene);
                string cold = objection != null ? "For " + worst + " it was " + objection + "." : Upper(worst) + " " + One(ref rng, "weren't so sure.", "were harder to win over.", "took some convincing.");
                parts.Add(kinds[0].r >= t.Words.ReactionFine ? Upper(best) + " " + One(ref rng, "loved it.", "took to it straight away.", "were with it from the first line.") : Upper(best) + " liked it best, and that's not saying much.");
                if (kinds[0].r >= t.Words.ReactionFine) parts.Add(Pull(world, profile, ref rng));
                parts.Add(cold);
            }
            else if (good)
            {
                // Everybody felt much the same about it: name the two biggest lots, then say what did it.
                var biggest = kinds.OrderByDescending(k => k.n).ThenBy(k => k.scene, StringComparer.Ordinal).Take(2).Select(k => Crowd(world, k.scene)).ToList();
                if (biggest.Count == 2) parts.Add(Upper(biggest[0]) + " and " + biggest[1] + " " + One(ref rng, "both went for it.", "agreed on this one.", "liked it just as much as each other."));
                else if (biggest.Count == 1) parts.Add(Upper(biggest[0]) + " " + One(ref rng, "went for it.", "liked this one.", "knew what to do with it."));
                parts.Add(Pull(world, profile, ref rng));
            }
            else
            {
                string main = kinds.Count > 0 ? kinds.OrderByDescending(k => k.n).First().scene : null;
                string objection = main == null ? null : Objection(world, profile, main);
                parts.Add(objection != null ? "For " + Crowd(world, main) + " it was " + objection + "."
                    : main != null ? "It just isn't a song for " + Crowd(world, main) + "." : "It never got going.");
            }

            if (slot.Performance.Percent < 0.9 && !slot.Performance.FullCombo) parts.Add("A few wrong notes didn't help.");
            double live = Resonance.LiveNow(state.Seed, slot.SongKey, state.Repertoire.TryGetValue(slot.SongKey, out var played) ? played.TimesPlayed + played.TimesSimulated : 0, t.Reception);
            // Only once it has been played a few times: a song's luck on stage is something a band finds out.
            if (entry.TimesPlayed + entry.TimesSimulated >= 3)
            {
                if (live >= LiveMagic) parts.Add("There's something about this one on a stage.");
                else if (live <= -LiveMagic) parts.Add("It never quite catches fire on a stage.");
            }

            return string.Join(" ", parts.Where(p => !string.IsNullOrEmpty(p)));
        }

        private static string Crowd(World world, string scene) => CrowdNames.TryGetValue(scene, out string name) ? name : "the " + SceneName(world, scene) + " crowd";
        private static string Upper(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);
        private static string One(ref Rng rng, params string[] pool) => pool[rng.Int(0, pool.Length)];

        /// <summary>What the song has most of, compared with other songs.</summary>
        private static string Pull(World world, SongProfile profile, ref Rng rng)
        {
            var top = Pulls.Where(p => profile[p.id] >= 6).OrderByDescending(p => profile[p.id]).Take(3).ToList();
            if (top.Count == 0) return "It did what it does, and they liked it.";
            double most = profile[top[0].id];
            top = top.Where(p => profile[p.id] >= most - 1).ToList();
            return One(ref rng, top[rng.Int(0, top.Count)].lines);
        }

        private static string Objection(World world, SongProfile profile, string sceneId)
        {
            var scene = world.Scenes.FirstOrDefault(s => s.Id == sceneId);
            if (scene?.Traits == null) return null;
            string worst = null;
            double most = 0;
            foreach (var kv in scene.Traits)
            {
                double v = profile[kv.Key], under = kv.Value.Min - v, over = v - kv.Value.Max, by = Math.Max(under, over) * kv.Value.Weight;
                if (by <= most || !Objections.TryGetValue(kv.Key, out var words)) continue;
                most = by;
                worst = under > over ? words.low : words.high;
            }

            return worst;
        }
    }
}
