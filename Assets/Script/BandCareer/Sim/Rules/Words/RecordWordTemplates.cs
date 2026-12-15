namespace BandCareer.Sim
{
    /// <summary>
    /// Fixed labels for a song's record standing (specs/S2-records-screens.md 6.2). Same style rules as WordTemplates. One
    /// label per band, in order; thresholds live in tuning ("words" for popularity, "standing" for standing among fans).
    /// </summary>
    public static class RecordWordTemplates
    {
        /// <summary>Popularity, from barely known up to huge (below the first threshold the screens show "-").</summary>
        public static readonly string[] Popularity =
        {
            "barely known",
            "a few people care",
            "a small following",
            "getting around",
            "caught on",
            "popular",
            "huge",
        };

        /// <summary>Standing among fans, in <see cref="SongStanding"/> order from WellLiked.</summary>
        public static readonly string[] Standing =
        {
            "well liked",
            "an emerging favourite",
            "a fan favourite",
            "a beloved classic",
            "divisive",
        };
    }
}
