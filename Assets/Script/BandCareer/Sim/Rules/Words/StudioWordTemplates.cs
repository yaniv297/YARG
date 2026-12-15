namespace BandCareer.Sim
{
    /// <summary>
    /// Studio lines, for singles and album sessions. Same style rules as WordTemplates. Placeholders: {date} (the gig in the
    /// way) and {free} (the first day the session fits).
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
        };
    }
}
