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
    }
}
