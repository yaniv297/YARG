namespace BandCareer.Sim
{
    /// <summary>
    /// FANS T93: lines for the audience screen (VOICE.md). Placeholders: {n} (a rough number, already in words like "about
    /// 1,800"), {era} (an era's name), {song} (a song title), {scene} (a scene name).
    /// </summary>
    public static class AudienceWordTemplates
    {
        public static readonly string[] DevotedCore =
        {
            "You have a dedicated core of {n} fans who'd follow you anywhere.",
            "{n} people would cross town in the rain for you. That's your core.",
            "There's a hardcore of {n} who know every word, including the B-sides.",
            "{n} fans are in it for the long haul.",
            "Your devoted crowd is {n} strong, and they're not going anywhere.",
        };

        public static readonly string[] DevotedFew =
        {
            "Nobody's devoted yet. Give them a reason.",
            "Lots of people like you. Nobody loves you yet.",
            "The devotion hasn't kicked in yet. Keep at it.",
        };

        public static readonly string[] EraFound =
        {
            "Many found you through {era}, and it's still the one they hold closest.",
            "{era} is where most of your fans came in.",
            "Ask your fans when they got on board and most will say {era}.",
            "{era} did the heavy lifting: that's where most of them found you.",
        };

        public static readonly string[] LiveFavourite =
        {
            "{song} is the one gig regulars wait for all night.",
            "Play {song} and the regulars lose it every time.",
            "{song} is the one they shout for when you walk off.",
            "Your regulars would riot if you dropped {song}.",
        };

        public static readonly string[] BeyondScene =
        {
            "You're reaching people well beyond the {scene} crowd now.",
            "It's not just the {scene} crowd any more. Word's getting around.",
            "A good chunk of your fans never set foot in the {scene} clubs.",
        };

        public static readonly string[] GoneQuiet =
        {
            "A lot of your fans have gone quiet. They're still out there, waiting for a reason.",
            "Plenty of people haven't heard from you in a while. They haven't forgotten.",
            "Some of your fans are dormant. One good announcement would wake them.",
        };

        public static readonly string[] MostlyCasual =
        {
            "Most of your fans only know a song or two. Plenty of time to win them over.",
            "Your following is wide but shallow for now: a lot of people who know the single.",
            "Most fans are just dipping a toe in. The deep end comes later.",
        };

        public static readonly string[] Headline =
        {
            "{n} fans", "{n} people who care", "{n} fans and counting",
        };
    }
}
