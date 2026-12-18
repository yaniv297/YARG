namespace BandCareer.Sim
{
    /// <summary>
    /// V4 set order: the gig report's one line about the order, when it mattered, and the setlist screen's hint. VOICE.md
    /// rules. Placeholders: {song}, {scene}.
    /// </summary>
    public static class SetOrderWordTemplates
    {
        public static readonly string[] OpenerGood =
        {
            "Opening with {song} got them on side early.",
            "{song} first was the right call.",
            "Starting with {song} had them from the off.",
            "{song} kicked the door in. Good start.",
        };

        public static readonly string[] OpenerBad =
        {
            "Opening with {song} left them cold for a while.",
            "Starting with {song} meant a slow climb back.",
            "{song} first didn't get them going.",
        };

        public static readonly string[] CloserGood =
        {
            "Ending on {song} sent them home happy.",
            "{song} last was the right call.",
            "Closing with {song} is what they'll remember.",
            "{song} to finish. Job done.",
        };

        public static readonly string[] CloserBad =
        {
            "Ending on {song} let the night fizzle out a bit.",
            "Closing with {song} left them wanting something bigger.",
            "{song} last didn't quite send them off.",
        };

        public static readonly string[] TiredQuiet =
        {
            "Too many slow ones in a row lost the {scene} crowd a bit.",
            "The {scene} crowd drifted to the bar during the slow stretch.",
            "One ballad too many for the {scene} crowd.",
        };

        public static readonly string[] TiredLoud =
        {
            "All that noise in a row wore the {scene} crowd out a bit.",
            "The {scene} crowd could have done with a breather.",
            "Loud, louder, loudest. The {scene} crowd needed a break.",
        };

        public static readonly string[] TiredOther =
        {
            "Too much of the same in a row lost the {scene} crowd a bit.",
        };

        public static readonly string[] EnjoyedLoud =
        {
            "The run of loud ones had them going.",
            "No let up, and the {scene} crowd loved it.",
            "Banger after banger. The {scene} crowd was right with them.",
        };

        public static readonly string[] EnjoyedQuiet =
        {
            "The quiet stretch had them hanging on every word.",
            "You could hear a pin drop in the quiet run. The {scene} crowd loved it.",
        };

        public static readonly string[] EnjoyedCatchy =
        {
            "A string of singalongs had the whole place joining in.",
            "One singalong after another. The {scene} crowd was in full voice.",
        };

        // ---- setlist hint: one short line, in words, never how it will go ----

        public static readonly string[] HintTiredQuiet = { "That's a lot of slow ones in a row for this {scene} crowd." };
        public static readonly string[] HintTiredLoud = { "This {scene} crowd might want a breather in there." };
        public static readonly string[] HintCloserEpic = { "This {scene} crowd likes a big finish." };
        public static readonly string[] HintCloserSingAlong = { "This {scene} crowd likes to sing along at the end." };
        public static readonly string[] HintCloserHeartfelt = { "This {scene} crowd likes a heartfelt ending." };
        public static readonly string[] HintCloserLoud = { "This {scene} crowd likes to go out flat out." };
        public static readonly string[] HintQuietOpener = { "A quiet opener. They may take a while to warm up." };
    }
}
