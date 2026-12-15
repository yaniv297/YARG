using System.Linq;
using System.Text.RegularExpressions;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// Yaniv's banned words for game text, matched as whole words (2026-12-16: "bedroom" and "momentum" are fine).
    /// Never "landed"/"land" or "room" (for a crowd), "moment", "electric", "testament", "palpable", "unforgettable", and no
    /// em or en dashes. Song titles that contain one ("Promised Land") are allowed by name. "vibe" is fine.
    /// </summary>
    internal static class BannedWords
    {
        private static readonly string[] Words =
            { "landed", "land", "lands", "landing", "room", "rooms", "moment", "moments", "electric", "testament", "palpable", "unforgettable" };

        /// <summary>Famous titles and set phrases that contain a banned word but aren't the AI-ish use of it.</summary>
        private static readonly string[] Allowed = { "promised land", "no man's land", "this land is your land", "land of confusion", "land of hope and glory" };

        /// <summary>The first banned word or dash in the line, or null.</summary>
        public static string Find(string line)
        {
            if (line.Contains('—') || line.Contains('–')) return "a dash";
            string text = Allowed.Aggregate(line.ToLowerInvariant().Replace('’', '\''), (t, a) => t.Replace(a, " "));
            return Words.FirstOrDefault(w => Regex.IsMatch(text, @"\b" + Regex.Escape(w) + @"\b"));
        }
    }
}
