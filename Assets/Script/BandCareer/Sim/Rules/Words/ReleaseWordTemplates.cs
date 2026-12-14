namespace BandCareer.Sim
{
    /// <summary>
    /// Inbox lines for releases (S2). Same style rules as WordTemplates: plain spoken English, no "landed"/"land",
    /// no "the room", no polished AI phrasing, never lyrics, no digits.
    /// Placeholders: {song} {scene} {n} {source} {weeks} ("one week", "3 weeks"); each list only uses the ones its caller fills.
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
            "{song}: week one",
            "How {song} did in its first week",
            "{song}, seven days in",
            "A week since {song} came out",
            "{song} after a week",
            "{song}: how it's going",
            "Week one for {song}",
            "{song}: the first week's numbers",
        };

        /// <summary>Every line says "{n} listens".</summary>
        public static readonly string[][] ReleasedBody =
        {
            new[]
            {
                "{n} listens in the first week. Your fans are playing it again and again.",
                "{n} listens so far, and the people who've heard it keep coming back to it.",
                "{n} listens in seven days. Your lot can't stop playing it.",
                "A strong start: {n} listens, and plenty of repeat plays.",
                "{n} listens in week one, and people keep putting it back on.",
                "{n} listens already. Your fans have it on repeat.",
                "Great start: {n} listens, lots of them the same people coming back.",
                "{n} listens in a week. The ones who found it can't leave it alone.",
                "{n} listens, and loads of repeat plays. People love it.",
                "Seven days, {n} listens, and plenty of people playing it every day.",
                "Your fans are hammering it: {n} listens in the first week.",
            },
            new[]
            {
                "{n} listens in the first week. Your fans seem to like it.",
                "{n} listens so far. A decent start.",
                "{n} listens in seven days. People are giving it a go.",
                "A fair first week: {n} listens.",
                "{n} listens in week one. People seem to like it.",
                "{n} listens. A nice start.",
                "{n} listens so far, and some people have gone back for more.",
                "Not bad at all: {n} listens in the first week.",
                "{n} listens. Your fans are giving it a fair go.",
                "Solid first week: {n} listens.",
                "{n} listens in seven days. Good signs.",
            },
            new[]
            {
                "{n} listens in the first week. Your fans aren't sure about it yet.",
                "{n} listens so far, but not many people are going back to it.",
                "{n} listens in seven days. Most people played it once and moved on.",
                "A slow start: {n} listens, few repeat plays.",
                "{n} listens so far. People listened, but not many came back.",
                "{n} listens in week one. Not much replaying going on.",
                "A so-so start: {n} listens.",
                "{n} listens. Your fans haven't made their minds up.",
                "{n} listens, mostly one-offs.",
                "Mixed first week: {n} listens and not a lot of repeat plays.",
                "{n} listens. It hasn't grabbed people yet.",
            },
            new[]
            {
                "Only {n} listens in the first week.",
                "{n} listens so far. Hardly anyone has found it.",
                "A quiet week: {n} listens.",
                "Not much going on yet: {n} listens.",
                "{n} listens. It's barely been noticed.",
                "Just {n} listens so far.",
                "{n} listens in week one. It needs a push.",
                "Very quiet: {n} listens.",
                "{n} listens. Not many people know it's out.",
                "A sleepy first week: {n} listens.",
                "{n} listens. Early days, but it's slow.",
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
            "a Sunday evening radio show",
            "a student radio station",
            "a DJ in Hackney",
            "a London music magazine",
            "a big indie playlist",
            "a festival's warm-up playlist",
            "a music forum",
            "an online radio station",
            "someone's video that did the rounds",
            "a busker who'd learned it",
        };

        public static readonly string[] SparkTitle =
        {
            "{song} got picked up",
            "Someone's playing {song}",
            "{song} is getting around",
            "A lucky break for {song}",
            "{song} is spreading",
            "Good news for {song}",
            "{song} found some new ears",
            "{song} had a lucky week",
            "Someone big found {song}",
            "{song} is doing the rounds",
            "{song} got a shout-out",
            "People are sharing {song}",
        };

        public static readonly string[] SparkBody =
        {
            "{source} picked up {song}, and a lot of {scene} people have just heard it for the first time.",
            "{song} got a push from {source}. Lots of new {scene} listeners this week.",
            "Out of nowhere, {source} picked up {song}. {scene} people are checking it out.",
            "{source} has been pushing {song}. Plenty of {scene} listeners who'd never heard of you.",
            "Thanks to {source}, {song} is in front of a load of new {scene} listeners.",
            "{song} got a shout from {source}. The {scene} crowd are giving it a go.",
            "{source} got behind {song}. New {scene} listeners all week.",
            "A nice bit of luck: {source} found {song}, and {scene} people followed.",
            "{source} has been sharing {song}. Loads of {scene} listeners new to you.",
            "{song} was spotted by {source}. Plenty of {scene} people heard it.",
            "{source} found {song}. A good few {scene} people heard you for the first time.",
            "Nobody saw this coming: {source} picked {song}. New {scene} listeners are rolling in.",
            "{song} got some love from {source}, and {scene} listeners noticed.",
            "{source} gave {song} a go. Now {scene} people are passing it round.",
        };

        // ---- radio ----
        public static readonly string[] RadioAddedTitle =
        {
            "{song} is on {scene} radio",
            "Airplay for {song}",
            "{scene} radio picked {song}",
            "{song} on the radio",
            "{scene} radio is playing {song}",
            "{song} made the {scene} playlist",
            "On air: {song}",
            "{song} is getting spins",
            "Radio play for {song}",
            "{scene} radio likes {song}",
            "{song} got on the radio",
            "You're on the radio",
        };

        public static readonly string[] RadioAddedBody =
        {
            "The {scene} station has added {song} to its playlist.",
            "{song} is getting played on {scene} radio this week.",
            "The {scene} station is playing {song}. Plenty of new ears.",
            "{scene} radio has put {song} on rotation.",
            "You heard right: {song} is on the {scene} station.",
            "{song} made it onto the {scene} station's playlist.",
            "The {scene} station picked {song}. People will be hearing it in cars and kitchens.",
            "Good news: {scene} radio is spinning {song}.",
            "{song} is on the {scene} station this week. Turn it up.",
            "The {scene} station said yes to {song}.",
            "{scene} radio is giving {song} a go.",
            "{song} is going out on {scene} radio.",
            "You'll hear {song} on the {scene} station this week.",
            "The {scene} station has {song} on its list.",
        };

        public static readonly string[] RadioAddedUnpitchedBody =
        {
            "Nobody pitched it, but the {scene} station has started playing {song} anyway.",
            "The {scene} station found {song} on its own and put it on the playlist.",
            "{song} wasn't sent to them, but {scene} radio is playing it.",
            "Nobody sent it in, but the {scene} station is playing {song}.",
            "{scene} radio found {song} by themselves and started playing it.",
            "You didn't pitch it, but {song} is on {scene} radio anyway.",
            "A nice surprise: the {scene} station picked up {song} on its own.",
            "The {scene} station must have heard {song} somewhere. It's on their playlist now.",
            "Unasked, {scene} radio put {song} on.",
        };

        public static readonly string[] RadioDroppedTitle =
        {
            "{song} is off {scene} radio",
            "{scene} radio moved on from {song}",
            "No more airplay for {song}",
            "{song} has dropped off {scene} radio",
            "Radio's done with {song}",
            "{song}'s radio run is over",
            "{scene} radio stopped playing {song}",
            "Off air: {song}",
            "End of the radio run for {song}",
        };

        public static readonly string[] RadioDroppedBody =
        {
            "After {weeks}, the {scene} station has taken {song} off its playlist.",
            "{scene} radio has stopped playing {song}. It had a run of {weeks}.",
            "The {scene} station dropped {song} after {weeks}.",
            "{song} had {weeks} on {scene} radio. That run's over now.",
            "The {scene} station has moved on from {song} after {weeks}.",
            "{weeks} on the {scene} station, and now {song} is off.",
            "{scene} radio has taken {song} off. {weeks} wasn't bad.",
            "No more {song} on the {scene} station. It got {weeks}.",
            "{song}'s run on {scene} radio ended after {weeks}.",
        };
    }
}
