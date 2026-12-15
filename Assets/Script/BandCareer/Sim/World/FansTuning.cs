namespace BandCareer.Sim
{
    /// <summary>
    /// FANS-devotion T89: engagement and dormancy. Inactivity makes fans dormant, not gone; devoted attachment is effectively
    /// permanent. Half-lives are in weeks without anything reaching the fans; activity that reaches them slows the drift and
    /// wakes dormant fans. Targets (spec): after 6 months little changes; at 2 years some casual fans have moved on; at 5 years
    /// many casual gone, established increasingly dormant; at 10 years most casual gone, a substantial majority of devoted
    /// still attached.
    /// </summary>
    public sealed class FansTuning
    {
        /// <summary>Weeks for half of a tier's engaged fans to go dormant when nothing reaches them.</summary>
        public double CasualDormantWeeks = 26;
        public double EstablishedDormantWeeks = 52;
        public double DevotedDormantWeeks = 104;
        /// <summary>Weeks for half of a tier's dormant fans to move on for good (lost).</summary>
        public double CasualLostWeeks = 156;
        public double EstablishedLostWeeks = 520;
        public double DevotedLostWeeks = 2600;
        /// <summary>A London gig in the week reaches this share of the band's London fans (they hear about it).</summary>
        public double GigReach = 0.5;
        /// <summary>Plays of the band's records in a scene per fan this week, times this, is the share they reach (new or old records alike).</summary>
        public double ListenReach = 0.5;
        /// <summary>Share of reached dormant fans who wake up each week.</summary>
        public double Reawaken = 0.3;
        /// <summary>Dormant fans come to gigs at this share of their tier's rate.</summary>
        public double DormantAttendance = 0.2;
    }
}
