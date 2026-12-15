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

        // ---- T90: what each tier does with records ----
        /// <summary>A new release's follow rate (the share of fans who hear it in a week) times this, by tier.</summary>
        public double FollowCasual = 0.6;
        public double FollowEstablished = 1.0;
        public double FollowDevoted = 1.3;
        /// <summary>Older records (the catalogue rate) times this, by tier: devoted fans dig into deep cuts, casual ones rarely.</summary>
        public double DeepCasual = 0.3;
        public double DeepEstablished = 1.0;
        public double DeepDevoted = 1.6;
        /// <summary>Dormant fans follow at this share of their tier.</summary>
        public double DormantFollow = 0.3;
        /// <summary>Word of mouth from fans who took to a record, by tier (the public's is 1): devoted fans talk about it most.</summary>
        public double TalkEstablished = 1.5;
        public double TalkDevoted = 2.5;
        /// <summary>
        /// Word of mouth spilling into other scenes goes by how compatible the record is with each (appeal above the liking
        /// midpoint) times its size; this floor keeps a little cross-scene discovery always possible.
        /// </summary>
        public double SpillCompatFloor = 0.05;
        /// <summary>FANS T91: share of the fans who took to a release from the current era who become attached to that era.</summary>
        public double EraJoinShare = 0.5;
    }
}
