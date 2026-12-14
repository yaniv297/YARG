namespace BandCareer.Sim
{
    /// <summary>
    /// Gig lines and the inbox milestone for released songs played live (S2, T31). Same style rules as WordTemplates:
    /// plain spoken English, no "landed"/"land", no "the room", no polished AI phrasing, never lyrics.
    /// Placeholders: {song} {venue}.
    /// </summary>
    public static class LiveReleaseWordTemplates
    {
        // ---- the first sung-back gig: an inbox milestone (titles carry no placeholders) ----
        public static readonly string[] SungBackTitle =
        {
            "They sang it back",
            "The whole crowd knew the words",
            "A singalong",
            "Everyone joined in",
        };

        public static readonly string[] SungBackBody =
        {
            "When you played {song} at {venue}, half the crowd sang along. People know your record now.",
            "{song} at {venue}: you could hear the crowd over the band. That's what a release does.",
            "The crowd at {venue} knew {song} before you started it, and they sang every chorus.",
            "At {venue} people sang {song} back to you. Not just your regulars, either.",
            "{song} got the biggest singalong of the night at {venue}. They've been listening to it at home.",
        };

        /// <summary>The same night, as a line in the gig report.</summary>
        public static readonly string[] SungBackLine =
        {
            "People sang {song} back to you.",
            "Half the crowd knew {song} and sang along.",
            "{song} turned into a singalong.",
            "You could hear the crowd singing {song} over the band.",
        };

        // ---- a released song that caught on, played live for the first time ----
        public static readonly string[] FirstPlayCaughtOnLine =
        {
            "First time playing {song} live, and plenty of people already knew it from the record.",
            "{song} got its first live outing, and people cheered from the opening bars.",
            "You finally played {song} live. People had been waiting for it.",
            "The first live {song}. Some people had clearly come for that one.",
        };
    }
}
