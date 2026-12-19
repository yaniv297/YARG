using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BandCareer.Game.UI
{
    /// <summary>Record name ideas out of the words of its own songs: the tail of a sung line.</summary>
    public static class CareerLyricNames
    {
        private const int PerSong = 4, Longest = 32;

        // A name neither starts nor ends on one of these.
        private static readonly HashSet<string> Weak = new(StringComparer.OrdinalIgnoreCase)
        {
            "a", "an", "the", "and", "or", "but", "so", "to", "of", "in", "on", "at", "for", "with", "that", "this", "is", "it", "be", "my", "your",
            "i", "you", "he", "she", "we", "they", "me", "if", "as", "was", "are", "am", "do", "can", "will", "just", "when", "then", "than", "'cause", "cause",
        };

        private static readonly HashSet<string> Noise = new(StringComparer.OrdinalIgnoreCase)
            { "oh", "ooh", "ah", "yeah", "yea", "hey", "la", "na", "whoa", "woah", "uh", "mm", "hmm", "da", "doo" };

        /// <summary>Name → the song it comes from, mixed so neighbouring ideas come from different songs.</summary>
        public static List<(string Name, string Song)> From(IEnumerable<string> songKeys, int seed)
        {
            var random = new System.Random(seed);
            var perSong = new List<List<(string, string)>>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var key in songKeys.Distinct())
            {
                var entry = CareerApp.Song(key);
                if (entry == null) continue;
                var found = new List<string>();
                try
                {
                    var chart = entry.LoadChart();
                    if (chart?.Lyrics == null) continue;
                    foreach (var phrase in chart.Lyrics.Phrases)
                    {
                        var name = Tail(Words(phrase.Lyrics));
                        if (name != null && seen.Add(name)) found.Add(name);
                    }
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogWarning("career: no lyrics for " + key + ": " + e.Message);
                }

                perSong.Add(found.OrderBy(_ => random.Next()).Take(PerSong).Select(n => (n, entry.Name.ToString())).ToList());
            }

            return Enumerable.Range(0, PerSong).SelectMany(i => perSong.Where(s => i < s.Count).Select(s => s[i])).ToList();
        }

        private static List<string> Words(List<YARG.Core.Chart.LyricEvent> lyrics)
        {
            var words = new List<string>();
            var word = new StringBuilder();
            foreach (var syllable in lyrics)
            {
                var text = syllable.Text ?? "";
                word.Append(text);
                if (syllable.HyphenateWithNext) word.Append('-');
                if (syllable.JoinOrHyphenateWithNext) continue;
                var done = new string(word.ToString().Where(c => char.IsLetter(c) || c == '\'' || c == '-').ToArray()).Trim('-');
                if (done.Length > 0) words.Add(done);
                word.Clear();
            }

            return words;
        }

        /// <summary>The last two to four words of a line, or null when they don't make a name.</summary>
        private static string Tail(List<string> words)
        {
            words = words.Where(w => !Noise.Contains(w)).ToList();
            var tail = words.Skip(Math.Max(0, words.Count - 4)).ToList();
            while (tail.Count > 0 && Weak.Contains(tail[0])) tail.RemoveAt(0);
            while (tail.Count > 0 && Weak.Contains(tail[tail.Count - 1])) tail.RemoveAt(tail.Count - 1);
            // "The" may lead a name, when the line had it there.
            int at = words.Count - 4 < 0 ? 0 : words.Count - 4;
            int first = tail.Count == 0 ? -1 : words.IndexOf(tail[0], at);
            if (first > 0 && words[first - 1].Equals("the", StringComparison.OrdinalIgnoreCase)) tail.Insert(0, "the");
            if (tail.Count < 2) return null;
            var name = string.Join(" ", tail.Select((w, i) => i > 0 && Weak.Contains(w) ? w.ToLowerInvariant() : char.ToUpperInvariant(w[0]) + w.Substring(1).ToLowerInvariant()));
            return name.Length <= Longest ? name : null;
        }
    }
}
