using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>What a record's averages say about it. Indexes AlbumWordTemplates.Lead / Also / SuggestMood.</summary>
    public enum AlbumMood
    {
        Sad,
        Joyful,
        Loud,
        Quiet,
        Heavy,
        Angry,
        Intimate,
        Atmospheric,
        Playful,
        Intricate,
        Direct,
        Adventurous,
        Raw,
        Hooky,
        Danceable,
        Wordy,
        Intense,
        Showy,
    }

    /// <summary>The record's shape from its variation and development. Indexes AlbumWordTemplates.Shape. Never a fault.</summary>
    public enum AlbumShape
    {
        None,
        /// <summary>Holds one mood all the way (sustained sameness is a sound, not a problem).</summary>
        Steady,
        /// <summary>Swings between quiet and loud.</summary>
        Restless,
        /// <summary>Varied across many attributes: range as its sound.</summary>
        Eclectic,
        /// <summary>Builds from quiet to overwhelming.</summary>
        Build,
        /// <summary>Starts loud and winds down.</summary>
        WindDown,
        /// <summary>Climbs to a peak in the middle and comes back down.</summary>
        Arc,
    }

    /// <summary>Indexes AlbumWordTemplates.Length.</summary>
    public enum AlbumLength
    {
        None,
        ShortSongs,
        LongPieces,
        Double,
    }

    /// <summary>A record's sound in words (specs/S3-albums.md "Album profile"). Moods first, strongest first.</summary>
    public sealed class AlbumSound
    {
        public List<AlbumMood> Moods = new List<AlbumMood>();
        public AlbumShape Shape;
        public AlbumLength Length;
        public List<string> Lines = new List<string>();
        public string Text = "";
    }

    /// <summary>Turns an album profile into its sound in words, and fills the album templates.</summary>
    public static class AlbumWords
    {
        /// <summary>Mood -> the attribute and which end of it.</summary>
        private static readonly (AlbumMood mood, string attribute, bool high)[] MoodTable =
        {
            (AlbumMood.Sad, "melancholy", true), (AlbumMood.Joyful, "euphoria", true), (AlbumMood.Loud, "energy", true),
            (AlbumMood.Quiet, "energy", false), (AlbumMood.Heavy, "heaviness", true), (AlbumMood.Angry, "aggression", true),
            (AlbumMood.Intimate, "intimacy", true), (AlbumMood.Atmospheric, "atmosphere", true), (AlbumMood.Playful, "playfulness", true),
            (AlbumMood.Intricate, "complexity", true), (AlbumMood.Direct, "complexity", false), (AlbumMood.Adventurous, "experimentalism", true),
            (AlbumMood.Raw, "rawness", true), (AlbumMood.Hooky, "catchiness", true), (AlbumMood.Danceable, "danceability", true),
            (AlbumMood.Wordy, "lyrical_depth", true), (AlbumMood.Intense, "emotional_intensity", true), (AlbumMood.Showy, "technical_musicianship", true),
        };

        /// <summary>The moods a set of attribute values carries, strongest first (how far past the threshold).</summary>
        public static List<AlbumMood> Moods(Func<string, double?> value, AlbumProfileTuning t)
        {
            var scored = new List<(AlbumMood mood, double score)>();
            foreach (var (mood, attribute, high) in MoodTable)
            {
                var v = value(attribute);
                if (!v.HasValue) continue;
                double score = high ? v.Value - t.HighAverage : t.LowAverage - v.Value;
                if (score >= 0) scored.Add((mood, score));
            }

            return scored.OrderByDescending(x => x.score).ThenBy(x => (int) x.mood).Select(x => x.mood).ToList();
        }

        public static List<AlbumMood> Moods(AlbumProfile p, AlbumProfileTuning t) =>
            Moods(a => p.Has(a) ? p[a].Average : (double?) null, t);

        public static AlbumShape Shape(AlbumProfile p, AlbumProfileTuning t)
        {
            if (p.Tracks < 3 || p.Attributes.Count == 0) return AlbumShape.None;
            bool hasEnergy = p.Has("energy");
            var e = p["energy"];
            if (hasEnergy && e.Slope >= t.BuildSlope) return AlbumShape.Build;
            if (hasEnergy && e.Slope <= -t.BuildSlope) return AlbumShape.WindDown;
            int varied = p.Attributes.Values.Count(a => a.Variation >= t.HighVariation);
            if (varied >= Math.Max(2, Math.Ceiling(t.EclecticShare * p.Attributes.Count))) return AlbumShape.Eclectic;
            if (!hasEnergy) return AlbumShape.None;
            if (e.PeakAt >= t.ArcFrom && e.PeakAt <= t.ArcTo && e.First <= e.Peak - t.ArcDrop && e.Last <= e.Peak - t.ArcDrop) return AlbumShape.Arc;
            if (e.Variation >= t.HighVariation) return AlbumShape.Restless;
            if (e.Variation <= t.LowVariation && varied == 0) return AlbumShape.Steady;
            return AlbumShape.None;
        }

        public static AlbumLength Length(AlbumProfile p, AlbumTuning t)
        {
            if (p.Tracks == 0) return AlbumLength.None;
            if (p.Minutes > t.Formats.Album.MaxMinutes) return AlbumLength.Double;
            double avg = p.Minutes / p.Tracks;
            if (avg >= t.Profile.LongTrackMinutes) return AlbumLength.LongPieces;
            if (avg <= t.Profile.ShortTrackMinutes && p.Tracks >= t.Profile.ShortSongsMinTracks) return AlbumLength.ShortSongs;
            return AlbumLength.None;
        }

        /// <summary>
        /// The sound in words: the strongest mood (or a neutral line), a second mood, the shape and the length. Picks are
        /// seeded per record and steer away from the wording of the band's earlier records (<paramref name="earlier"/>, newest first).
        /// </summary>
        public static AlbumSound Describe(AlbumProfile p, AlbumTuning t, ref Rng rng, IReadOnlyList<string> earlier)
        {
            var sound = new AlbumSound
            {
                Moods = Moods(p, t.Profile).Take(2).ToList(),
                Shape = Shape(p, t.Profile),
                Length = Length(p, t),
            };
            if (p.Tracks == 0) return sound;

            sound.Lines.Add(sound.Moods.Count == 0
                ? WordVariety.Pick(AlbumWordTemplates.Neutral, ref rng, earlier)
                : WordVariety.Pick(AlbumWordTemplates.Lead[(int) sound.Moods[0]], ref rng, earlier));
            if (sound.Moods.Count > 1) sound.Lines.Add(WordVariety.Pick(AlbumWordTemplates.Also[(int) sound.Moods[1]], ref rng, earlier));
            if (sound.Shape != AlbumShape.None) sound.Lines.Add(WordVariety.Pick(AlbumWordTemplates.Shape[(int) sound.Shape], ref rng, earlier));
            if (sound.Length != AlbumLength.None) sound.Lines.Add(WordVariety.Pick(AlbumWordTemplates.Length[(int) sound.Length], ref rng, earlier));
            sound.Text = string.Join(" ", sound.Lines);
            return sound;
        }

        // ---- filling templates ----

        private static readonly string[] Numbers =
        {
            "none", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve",
        };

        private static readonly string[] Ordinals =
        {
            "zeroth", "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth", "eleventh", "twelfth",
        };

        public static string Number(int n) => n >= 0 && n < Numbers.Length ? Numbers[n] : n.ToString(System.Globalization.CultureInfo.InvariantCulture);

        public static string Ordinal(int n) => n >= 0 && n < Ordinals.Length ? Ordinals[n] : n.ToString(System.Globalization.CultureInfo.InvariantCulture) + "th";

        public static string Capitalise(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        public static string Fill(string template, string artist = null, string record = null, string nth = null, string max = null,
            string song = null, string scene = null) =>
            template.Replace("{artist}", artist ?? "").Replace("{record}", record ?? "").Replace("{nth}", nth ?? "")
                .Replace("{max}", max ?? "").Replace("{song}", song ?? "").Replace("{scene}", scene ?? "");
    }

    public sealed partial class Career
    {
        /// <summary>
        /// A project's sound in words, from its profile. Stable for the same tracklist; worded away from the band's earlier
        /// records so two sad albums don't read the same. Never a judgement: a sad record is a sad record.
        /// </summary>
        public AlbumSound AlbumSound(CareerState state, int projectId)
        {
            Project(state, projectId);
            var earlier = new List<string>();
            AlbumSound sound = null;
            foreach (var p in state.Projects.Where(x => x.Id <= projectId).OrderBy(x => x.Id))
            {
                var rng = Rng.For(state.Seed, "album-sound", p.Id);
                sound = AlbumWords.Describe(AlbumProfileOf(state, p.Id), Tuning.Album, ref rng, earlier);
                if (sound.Text.Length > 0) earlier.Insert(0, sound.Text);
            }

            return sound;
        }
    }
}
