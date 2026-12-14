namespace BandCareer.Sim
{
    /// <summary>
    /// Inbox lines for releases (S2). Same style rules as WordTemplates: plain spoken English, no "landed"/"land",
    /// no "the room", no polished AI phrasing, never lyrics. Placeholders: {song} {scene} {n} {source}.
    /// </summary>
    public static class ReleaseWordTemplates
    {
        // ---- the first week (index: 0 fans loved it, 1 fans liked it, 2 fans weren't sure, 3 nobody bit) ----
        public static readonly string[] ReleasedTitle =
        {
            "{song}: first week",
            "A week of {song}",
            "{song} has been out a week",
            "First week for {song}",
        };

        public static readonly string[][] ReleasedBody =
        {
            new[]
            {
                "{n} listens in the first week. Your fans are playing it again and again.",
                "{n} listens so far, and the people who've heard it keep coming back to it.",
                "{n} listens in seven days. Your lot can't stop playing it.",
                "A strong start: {n} listens, and plenty of repeat plays.",
            },
            new[]
            {
                "{n} listens in the first week. Your fans seem to like it.",
                "{n} listens so far. A decent start.",
                "{n} listens in seven days. People are giving it a go.",
                "A fair first week: {n} listens.",
            },
            new[]
            {
                "{n} listens in the first week. Your fans aren't sure about it yet.",
                "{n} listens so far, but not many people are going back to it.",
                "{n} listens in seven days. Most people played it once and moved on.",
                "A slow start: {n} listens, few repeat plays.",
            },
            new[]
            {
                "Only {n} listens in the first week.",
                "{n} listens so far. Hardly anyone has found it.",
                "A quiet week: {n} listens.",
                "Not much going on yet: {n} listens.",
            },
        };

        // ---- sparks: someone with an audience picked it up ----
        public static readonly string[] SparkSource =
        {
            "a late-night radio show",
            "a popular playlist",
            "a music blog",
            "a club DJ",
            "a YouTube channel",
            "a well-known music writer",
            "a podcast",
            "a big account online",
            "a record shop's weekly picks",
            "a festival booker's mixtape",
        };

        public static readonly string[] SparkTitle =
        {
            "{song} got picked up",
            "Someone's playing {song}",
            "{song} is getting around",
            "A lucky break for {song}",
        };

        public static readonly string[] SparkBody =
        {
            "{source} played {song}, and a lot of {scene} people have just heard it for the first time.",
            "{song} turned up on {source}. Lots of new {scene} listeners this week.",
            "Out of nowhere, {source} picked up {song}. {scene} people are checking it out.",
            "{source} has been pushing {song}. Plenty of {scene} listeners who'd never heard of you.",
            "Thanks to {source}, {song} is in front of a load of new {scene} listeners.",
        };

        // ---- radio ----
        public static readonly string[] RadioAddedTitle =
        {
            "{song} is on {scene} radio",
            "Airplay for {song}",
            "{scene} radio picked {song}",
            "{song} on the radio",
        };

        public static readonly string[] RadioAddedBody =
        {
            "The {scene} station has added {song} to its playlist.",
            "{song} is getting played on {scene} radio this week.",
            "The {scene} station is playing {song}. Plenty of new ears.",
            "{scene} radio has put {song} on rotation.",
            "You heard right: {song} is on the {scene} station.",
        };

        public static readonly string[] RadioAddedUnpitchedBody =
        {
            "Nobody pitched it, but the {scene} station has started playing {song} anyway.",
            "The {scene} station found {song} on its own and put it on the playlist.",
            "{song} wasn't sent to them, but {scene} radio is playing it.",
        };

        public static readonly string[] RadioDroppedTitle =
        {
            "{song} is off {scene} radio",
            "{scene} radio moved on from {song}",
            "No more airplay for {song}",
        };

        public static readonly string[] RadioDroppedBody =
        {
            "After {n} weeks, the {scene} station has taken {song} off its playlist.",
            "{scene} radio has stopped playing {song}. It had a {n}-week run.",
            "The {scene} station dropped {song} after {n} weeks.",
        };
    }
}
