namespace BandCareer.Sim
{
    /// <summary>Song description wording (S1-rules 4.8). Same rules as <see cref="WordTemplates"/>. No placeholders.</summary>
    public static class SongWordTemplates
    {
        public static readonly string[] NotYetPerformed = { "Not yet performed" };
        public static readonly string[] TooEarly = { "Too early to tell" };

        public static readonly string[] Favourite =
        {
            "A favourite among your longtime fans",
            "Your longtime fans love this one",
            "Your regulars always want this one",
            "The one your diehards ask for",
            "A firm favourite with your fans",
            "Your fans would riot if you dropped it",
            "Big with the people who come every time",
        };
        public static readonly string[] MostRecognizable =
        {
            "Your most recognizable live song",
            "The song people know you for",
            "Your best-known song live",
            "If people know one of yours, it's this",
            "Your calling card",
            "Gets a cheer from the first few notes",
            "What people think of when they think of you",
        };
        public static readonly string[] UnknownOutside =
        {
            "Relatively unknown outside your local scene",
            "Hardly anyone outside your local scene knows it",
            "Only your local crowd really knows it",
            "Not known much beyond your usual scene",
            "A home-crowd song for now",
            "Outside your scene, hardly anyone's heard it",
            "Known at home, not much further",
        };
        public static readonly string[] Beyond =
        {
            "Starting to attract listeners beyond your established audience",
            "Getting noticed outside your usual crowd",
            "New people are starting to pick up on it",
            "Catching ears beyond your usual fans",
            "Reaching people who don't normally come to your gigs",
            "Winning over people outside your crowd",
            "Starting to travel beyond your scene",
        };
        public static readonly string[] FrequentRare =
        {
            "Frequently played but rarely requested",
            "You play it a lot, but nobody asks for it",
            "Always in the set, never asked for",
            "A set regular nobody shouts for",
            "You like it more than they do",
            "Gets played plenty, gets requested rarely",
            "Lots of airings, not much love back",
        };
        public static readonly string[] Crossover =
        {
            "An unexpected crossover hit",
            "A surprise hit with a crowd you weren't aiming for",
            "Somehow a hit with a different crowd",
            "Big with people you didn't expect",
            "A hit outside your usual scene",
            "Found an audience you weren't looking for",
            "Another scene has taken to it",
        };
        public static readonly string[] Neutral =
        {
            "Goes down OK",
            "A reliable song in the set",
            "Does fine live",
            "Does its job in the set",
            "Goes down fine most nights",
            "A steady one",
            "Nothing special, nothing wrong",
            "Safe in the set",
            "People like it well enough",
        };
    }
}
