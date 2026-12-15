namespace BandCareer.Sim
{
    /// <summary>
    /// S2 numbers for released songs at gigs (specs/S2-singles.md "Gigs", "Live play"; ticket T31). Placeholders,
    /// tuned with CareerSim. Mirrored in tuning.json "liveRelease".
    /// </summary>
    public sealed class LiveReleaseTuning
    {
        /// <summary>
        /// Live play: the most of the night's new, unaware locals who look a released song up afterwards (one contact each,
        /// counted next Monday). Reached at <see cref="LookUpFullReaction"/>; nobody bothers at a reaction of 0 or below.
        /// </summary>
        public double LookUpShare = 0.5;
        /// <summary>The song reaction (−1..+1) at which <see cref="LookUpShare"/> is reached; the share rises linearly from 0.</summary>
        public double LookUpFullReaction = 0.6;

        /// <summary>"Sung back": share of the admitted crowd (friends left out) who must know the song. The reaction must be warm (words.reactionWarm).</summary>
        public double SungBackKnownShare = 0.5;

        /// <summary>A released song played live for the first time gets its own report line when its popularity is at least this (0..100).</summary>
        public double CaughtOnPopularity = 60;

        /// <summary>
        /// A song sung back for the first time at least this many days after its release is a rare story in the inbox (the
        /// first sing-along of the career is the milestone instead). So is an overlooked track: a B-side or album track that
        /// never caught on (peak popularity below CaughtOnPopularity). Every other sing-along is only logged on the song.
        /// </summary>
        public int SungBackLateDays = 730;
    }
}
