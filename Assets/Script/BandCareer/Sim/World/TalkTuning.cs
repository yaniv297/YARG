namespace BandCareer.Sim
{
    /// <summary>
    /// EARLY (T136): word of mouth after a gig. People who enjoyed the night talk about it: fans bring friends next time, and
    /// people who have never seen the band get curious. Both are people who may come to any London gig soon, not the regulars
    /// of one venue, and both fade over weeks. Placeholders for CareerSim.
    /// </summary>
    public sealed class TalkTuning
    {
        /// <summary>A reaction at or above this gets everyone there talking; at 0 or below nobody does (linear between).</summary>
        public double FullReaction = 0.4;
        /// <summary>Friends each fan in the crowd (or won tonight) talks into coming some time soon, when everyone is talking.</summary>
        public double FriendsPerFan = 0.4;
        /// <summary>Curious newcomers per head in the crowd, when everyone is talking.</summary>
        public double CuriousPerHead = 0.3;
        /// <summary>Share of those people who come to the next gig that suits them. The rest wait for a later one.</summary>
        public double Come = 0.5;
        /// <summary>Weeks for half of the talk to fade.</summary>
        public double HalfLifeWeeks = 6;

        /// <summary>
        /// People talk about what is new to them. Newcomers, and fans won over lately, talk at full; everyone else at this share,
        /// times how meaningful the night was for them (new or beloved songs: the gig's Meaning).
        /// </summary>
        public double ReturningTalk = 0.25;
        /// <summary>
        /// Word of mouth needs something to hear. Around this many people per scene get by without a record; beyond them it only
        /// carries as far as the band's records are known and liked in London (12-16: liked, not just heard). 0 = no such limit.
        /// </summary>
        public double LiveCircle = 300;

        // ---- T137: someone who has just discovered the band is keener than a casual fan of two years ----
        /// <summary>Share of newly won fans who come to a gig that suits them (casual fans: attendance.pCasual). They don't tire of seeing the band yet.</summary>
        public double PKeen = 0.6;
        /// <summary>Weeks for half of the newly won fans to settle into ordinary casual fans.</summary>
        public double KeenHalfLifeWeeks = 10;
    }
}
