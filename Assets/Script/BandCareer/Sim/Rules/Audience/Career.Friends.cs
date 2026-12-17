using System;

namespace BandCareer.Sim
{
    public sealed partial class Career
    {
        /// <summary>
        /// Friends and family still following the band: everybody at the start, then fewer after the first few gigs, as they
        /// come now and then and drift away (Yaniv, 2026-12-17). The same fade as their turnout (Attendance). They count as fans.
        /// </summary>
        public int FriendsNow(CareerState state)
        {
            var t = Tuning.Start;
            return (int) Math.Round(t.Friends * Math.Pow(t.FriendsFade, Math.Max(0, state.FriendsGigs - t.FriendsFadeAfterGigs)));
        }
    }
}
