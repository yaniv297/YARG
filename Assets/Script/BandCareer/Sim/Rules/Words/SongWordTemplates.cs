namespace BandCareer.Sim
{
    /// <summary>Song description wording (S1-rules 4.8). Same rules as <see cref="WordTemplates"/>.</summary>
    public static class SongWordTemplates
    {
        public static readonly string[] NotYetPerformed = { "Not yet performed" };
        public static readonly string[] TooEarly = { "Too early to tell" };

        public static readonly string[] Favourite =
        {
            "A favourite among your longtime fans",
            "Your longtime fans love this one",
        };
        public static readonly string[] MostRecognizable =
        {
            "Your most recognizable live song",
            "The song people know you for",
        };
        public static readonly string[] UnknownOutside =
        {
            "Relatively unknown outside your local scene",
            "Hardly anyone outside your local scene knows it",
        };
        public static readonly string[] Beyond =
        {
            "Starting to attract listeners beyond your established audience",
            "Getting noticed outside your usual crowd",
        };
        public static readonly string[] FrequentRare =
        {
            "Frequently played but rarely requested",
            "You play it a lot, but nobody asks for it",
        };
        public static readonly string[] Crossover =
        {
            "An unexpected crossover hit",
            "A surprise hit with a crowd you weren't aiming for",
        };
        public static readonly string[] Neutral =
        {
            "Goes down OK",
            "A reliable song in the set",
            "Does fine live",
        };
    }
}
