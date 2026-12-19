using System;

namespace BandCareer.Sim
{
    public sealed partial class Career
    {
        /// <summary>
        /// Friends and family are fans for good (Yaniv, 2026-12-19). Only their turnout fades, after the first few gigs: they come
        /// now and then (Attendance), and they come back for a big room.
        /// </summary>
        public int FriendsNow(CareerState state) => Tuning.Start.Friends;
    }
}
