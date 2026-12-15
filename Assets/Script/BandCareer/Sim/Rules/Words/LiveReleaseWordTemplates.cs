namespace BandCareer.Sim
{
    /// <summary>
    /// Gig lines and the inbox milestone for released songs played live (S2, T31). Same style rules as WordTemplates:
    /// plain spoken English, no "landed"/"land", no "the room", no polished AI phrasing, never lyrics, no digits.
    /// Placeholders: {song} {venue}. Lines start with a capital or a placeholder (the filled text is capitalised).
    /// </summary>
    public static class LiveReleaseWordTemplates
    {
        // ---- the first sung-back gig: an inbox milestone (titles carry no placeholders) ----
        // A plain milestone, common on purpose: none of these lines frames it as the crowd changing its mind. A redemption
        // line ("they doubted it, now they sing it back") would need an actively bad live debut for that song: a reaction
        // below words.reactionFlat (the "Poor" words or worse), never a quiet first hearing of an unfamiliar song.
        public static readonly string[] SungBackTitle =
        {
            "They sang it back",
            "The whole crowd knew the words",
            "A singalong",
            "Everyone joined in",
            "They knew the words",
            "Singalong!",
            "The crowd sang along",
            "They knew it",
            "Sung back at you",
            "Louder than the band",
        };

        public static readonly string[] SungBackBody =
        {
            "When you played {song} at {venue}, half the crowd sang along. People know your record now.",
            "{song} at {venue}: you could hear the crowd over the band. That's what a release does.",
            "The crowd at {venue} knew {song} before you started it, and they sang every chorus.",
            "At {venue} people sang {song} back to you. Not just your regulars, either.",
            "{song} got the biggest singalong of the night at {venue}. They've been listening to it at home.",
            "{song} at {venue}, and the crowd sang the lot. People have been playing your record.",
            "At {venue} the crowd knew {song} word for word. First time that's happened.",
            "You started {song} at {venue} and the crowd took over.",
            "People at {venue} sang {song} back to you. The record's doing its job.",
            "{song} at {venue}: you could have stopped singing and nobody would have noticed.",
            "The crowd at {venue} sang {song} louder than you did.",
            "First proper singalong: {song} at {venue}. People know the record.",
        };

        /// <summary>The same night, as a line in the gig report.</summary>
        public static readonly string[] SungBackLine =
        {
            "People sang {song} back to you.",
            "Half the crowd knew {song} and sang along.",
            "{song} turned into a singalong.",
            "You could hear the crowd singing {song} over the band.",
            "The crowd sang {song} with you.",
            "{song} got sung back at you.",
            "Everyone knew {song}.",
            "People knew every word of {song}.",
            "{song} was a singalong.",
            "The crowd took over on {song}.",
        };

        // ---- a released song that caught on, played live for the first time ----
        public static readonly string[] FirstPlayCaughtOnLine =
        {
            "First time playing {song} live, and plenty of people already knew it from the record.",
            "{song} got its first live outing, and people cheered from the opening bars.",
            "You finally played {song} live. People had been waiting for it.",
            "The first live {song}. Some people had clearly come for that one.",
            "{song} live for the first time, and people already knew it.",
            "First outing for {song}, and the crowd knew it from the record.",
            "You played {song} live at last. A lot of people had been waiting.",
            "{song} got played live for the first time, and people cheered as soon as they heard it.",
            "Some people came just for {song}. You played it live for the first time.",
            "First live {song}. The record's done its job: people knew it.",
            "People knew {song} before you'd ever played it live.",
            "The live debut of {song} got a big cheer from the off.",
        };

        // ---- rare sing-along stories (inbox): a song first sung back long after release, or an overlooked track ----
        // Ordinary sing-alongs after the career's first are only logged on the song. These are about time and surprise,
        // never about the crowd changing its mind. Titles carry no placeholders.
        public static readonly string[] SungBackLateTitle =
        {
            "An old one, sung back",
            "They still know it",
            "Years on, a singalong",
            "Not forgotten",
            "Still singing it",
            "It took its time",
        };

        public static readonly string[] SungBackLateBody =
        {
            "{song} has been out for years, and at {venue} the crowd sang it back for the first time.",
            "At {venue} people sang {song} back to you. It's been out a long while, but it's found its people.",
            "Nobody sang {song} back when it was new. At {venue}, years later, the whole crowd did.",
            "{song} at {venue}: an old record, and the first time anyone has sung it back to you.",
            "It took a few years, but {song} got its singalong. The crowd at {venue} knew every word.",
            "The crowd at {venue} sang {song}, a song you put out years ago. It's still finding people.",
        };

        public static readonly string[] SungBackOverlookedTitle =
        {
            "They know the deep cut",
            "Not just the singles",
            "The one nobody pushed",
            "A singalong out of nowhere",
            "Somebody's been listening closely",
            "They found that one",
        };

        public static readonly string[] SungBackOverlookedBody =
        {
            "{song} was never a single, but the crowd at {venue} sang it back to you.",
            "At {venue} people sang {song}. You never pushed it, and they found it anyway.",
            "Nobody expected {song} to be the one, but the crowd at {venue} knew every word.",
            "{song} at {venue}: a song hardly anyone talked about, and the crowd sang the lot.",
            "People at {venue} sang {song} back to you. Your fans have been digging through the records.",
            "{song} has never had much attention, but at {venue} it turned into a singalong.",
        };
    }
}
