namespace BandCareer.Sim
{
    /// <summary>
    /// Standing among fans (specs/S2-records-screens.md 6.2, DECISIONS "Recording screens answers"): how attached people are
    /// to a song against the band's own following, whatever its size. Separate from popularity ("caught on") and from a
    /// breakthrough. Placeholders. Mirrored in tuning.json "standing".
    /// </summary>
    public sealed class StandingTuning
    {
        /// <summary>The band's following counts as at least this many people, so a band of a dozen fans can't make every song a favourite.</summary>
        public int MinFollowing = 50;
        /// <summary>At least this many people must love a song for it to have any standing.</summary>
        public int MinPeople = 15;
        /// <summary>People who love the song as a share of the band's following: well liked from here.</summary>
        public double WellLikedShare = 0.1;
        /// <summary>A fan favourite from here (an emerging favourite while it's new, a beloved classic once it's old).</summary>
        public double FavouriteShare = 0.25;
        /// <summary>A favourite first heard (debut or release) fewer days ago than this is an emerging favourite.</summary>
        public int EmergingDays = 180;
        /// <summary>A favourite first heard at least this many days ago is a beloved classic.</summary>
        public int ClassicDays = 1095;
        /// <summary>Divisive: one scene's fans who know it are attached at least DivisiveLoved, another's at most DivisiveDisliked.</summary>
        public double DivisiveLoved = 0.35;
        public double DivisiveDisliked = -0.15;
        /// <summary>A scene counts for "divisive" only when at least this many of its fans know the song.</summary>
        public double DivisiveMinKnown = 10;
    }
}
