using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>Words for released songs at gigs (S2, T31). Seeded by the gig id, like the gig report.</summary>
    public static class LiveReleaseWords
    {
        public static WordsMessage SungBack(CareerState state, int gigId, string songKey, string venue)
        {
            var rng = Rng.For(state.Seed, "words", "sungback", gigId);
            string song = TitleOf(state, songKey);
            return new WordsMessage
            {
                Title = Pick(LiveReleaseWordTemplates.SungBackTitle, ref rng),
                Body = Fill(Pick(LiveReleaseWordTemplates.SungBackBody, ref rng), song, venue),
            };
        }

        public static string SungBackLine(CareerState state, int gigId, string songKey)
        {
            var rng = Rng.For(state.Seed, "words", "sungback-line", gigId);
            return Fill(Pick(LiveReleaseWordTemplates.SungBackLine, ref rng), TitleOf(state, songKey), null);
        }

        public static string FirstPlayCaughtOnLine(CareerState state, int gigId, string songKey)
        {
            var rng = Rng.For(state.Seed, "words", "caught-on", gigId, songKey);
            return Fill(Pick(LiveReleaseWordTemplates.FirstPlayCaughtOnLine, ref rng), TitleOf(state, songKey), null);
        }

        public static bool SungBackDone(CareerState state) => state.FirstSungBackDone;

        private static string TitleOf(CareerState state, string songKey) =>
            state.Repertoire.TryGetValue(songKey, out var e) && !string.IsNullOrEmpty(e.Song.Title) ? e.Song.Title : songKey;

        private static string Pick(string[] variants, ref Rng rng) => variants.Length == 0 ? "" : variants[rng.Int(0, variants.Length)];

        private static string Fill(string template, string song, string venue)
        {
            string text = template.Replace("{song}", song).Replace("{venue}", venue);
            return text.Length > 0 ? char.ToUpperInvariant(text[0]) + text.Substring(1) : text;
        }
    }
}
