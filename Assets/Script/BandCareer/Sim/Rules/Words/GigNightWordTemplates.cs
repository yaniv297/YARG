namespace BandCareer.Sim
{
    /// <summary>
    /// The gig night screen's live feed: a line or two per song as the set goes by, by how the crowd is taking it.
    /// Same style rules as WordTemplates (band-career/VOICE.md): plain spoken British English, short, no digits, no
    /// dashes, none of the banned words. No placeholders. The band arrays follow ReactionBand: Storm, Warm, Fine, Flat,
    /// Poor, Lost.
    /// </summary>
    public static class GigNightWordTemplates
    {
        /// <summary>The first song of the night starts.</summary>
        public static readonly string[] Opener =
        {
            "Lights down. Here we go.",
            "A quick hello into the mic and straight in.",
            "First chord, and heads turn towards the stage.",
            "No messing about. Straight into it.",
            "Someone at the back whoops. Off they go.",
            "The drummer counts them in and the night begins.",
        };

        /// <summary>Any later song starts.</summary>
        public static readonly string[] Start =
        {
            "Straight into the next one.",
            "A quick swig of water, then off again.",
            "The drummer clicks them in.",
            "A bit of tuning, then away they go.",
            "Barely a breath before the next one.",
            "A nod across the stage and in they come.",
            "Next up. No chat, just the song.",
            "A quick word to the crowd, then the next one.",
        };

        /// <summary>A song the band plays for real is about to start.</summary>
        public static readonly string[] YourTurn =
        {
            "All eyes on you now.",
            "Over to you.",
            "This one's yours. Don't fluff the intro.",
            "Deep breath. Your turn.",
            "Here's where you earn your beer.",
        };

        /// <summary>Halfway through the song, by how the crowd is taking it.</summary>
        public static readonly string[][] During =
        {
            new[]
            {
                "The front rows are jumping.",
                "A few at the front start singing along.",
                "Phones up all over the place.",
                "Someone near the bar is playing air guitar.",
                "The floor is bouncing.",
                "Even the bar staff are dancing.",
            },
            new[]
            {
                "Heads nodding all the way to the back.",
                "A couple start dancing near the front.",
                "People drift forward from the bar.",
                "Feet tapping everywhere.",
                "A few start clapping along.",
            },
            new[]
            {
                "Polite nods near the front.",
                "A few heads bob along.",
                "Most of them are listening.",
                "Some chat, some watch.",
                "A couple near the front seem into it.",
            },
            new[]
            {
                "Some drift to the bar.",
                "The chatter gets louder.",
                "A few check their phones.",
                "The back half has stopped listening.",
                "The crowd thins out a bit at the front.",
            },
            new[]
            {
                "A queue forms at the bar.",
                "Someone yawns right at the front.",
                "People talk straight over it.",
                "The smokers head outside.",
                "A lot of people find their shoes very interesting.",
            },
            new[]
            {
                "Half the crowd heads for the door.",
                "Someone shouts for a different song.",
                "The bar staff look bored too.",
                "You can hear the fruit machine over it.",
                "A pint glass smashes. Nobody looks up.",
            },
        };

        /// <summary>The song ends, by how the crowd took it.</summary>
        public static readonly string[][] End =
        {
            new[]
            {
                "Big cheer at the end.",
                "They want more. They're shouting for it.",
                "Huge noise when it finishes.",
                "Whistles and stamping. Lovely stuff.",
            },
            new[]
            {
                "A proper cheer at the end.",
                "Warm applause all round.",
                "Good noise when it finishes.",
                "A few whoops and a lot of clapping.",
            },
            new[]
            {
                "A decent round of applause.",
                "Polite clapping. Fair enough.",
                "Nice enough reception.",
                "Some clapping, the odd whoop.",
            },
            new[]
            {
                "A smattering of claps.",
                "Scattered applause.",
                "A few claps from the front.",
                "Clapping, of a sort.",
            },
            new[]
            {
                "A few claps, mostly from mates.",
                "Silence, then a cough.",
                "One person claps. Then stops.",
                "The applause is over before it starts.",
            },
            new[]
            {
                "Nobody claps.",
                "Somebody boos.",
                "Dead quiet. Then the bar gets busy.",
                "Tumbleweed.",
            },
        };

        /// <summary>A song nobody could read the crowd for (no venue to go on).</summary>
        public static readonly string[] DuringUnknown =
        {
            "Hard to tell how they're taking it.",
            "The crowd keeps its cards close.",
        };

        /// <summary>The word beside the vibe meter, from cold to hot (picked by level, not at random).</summary>
        public static readonly string[] VibeLevels =
        {
            "Cold",
            "Lukewarm",
            "Warming up",
            "Buzzing",
            "On fire",
        };

        /// <summary>The set is over.</summary>
        public static readonly string[] SetOver =
        {
            "And that's the set.",
            "That's your lot. Time to see how it went.",
            "Last chord rings out. That's the night.",
        };
    }
}
