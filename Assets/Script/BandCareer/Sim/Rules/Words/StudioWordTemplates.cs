namespace BandCareer.Sim
{
    /// <summary>
    /// Studio lines, for singles and album sessions. Same style rules as WordTemplates. Placeholders: {date} (the gig in the
    /// way) and {free} (the first day the session fits). Lines start with a capital (the caller doesn't capitalise).
    /// </summary>
    public static class StudioWordTemplates
    {
        /// <summary>Every line names the gig day and the next free day.</summary>
        public static readonly string[] GigInTheWay =
        {
            "You've got a gig on {date}, so the studio will have to wait. You're next free from {free}.",
            "The gig on {date} is in the way. The studio can have you from {free}.",
            "Not now: you're playing on {date}. Book the studio from {free} instead.",
            "There's a gig booked for {date}. The earliest the session fits is {free}.",
            "Gig first, studio second. You're playing on {date}, so the earliest session starts {free}.",
            "Can't do both. There's a gig on {date}, and the studio's yours from {free}.",
            "The studio will keep. You've got a gig on {date}, so book in from {free}.",
            "Hold the line: the gig on {date} gets in the way. Earliest studio start is {free}.",
            "You can't be in two places at once. Gig on {date}, studio from {free}.",
            "Your amps are going to a gig on {date}. The studio can have you from {free}.",
            "Sorry, the gig on {date} wins. The earliest the session can start is {free}.",
            "Not yet. Play the gig on {date} first, then you're in the studio from {free} at the earliest.",
        };
    }
}
