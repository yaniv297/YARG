using System.Linq;

namespace BandCareer.Sim
{
    public sealed partial class Career
    {
        /// <summary>
        /// A release show (Yaniv, 2026-12-19): once per EP or album, after it's out. More people come, so bigger places say yes;
        /// the set is longer; the new songs count as known; and it wins more new fans.
        /// </summary>
        public const double ReleaseShowTurnout = 1.35, ReleaseShowLength = 1.5, ReleaseShowFans = 1.5;
        public const int ReleaseShowPlayed = 3;

        public bool CanHaveReleaseShow(CareerState state, int releaseId) =>
            state.Releases.Any(r => r.Id == releaseId && r.Kind != ReleaseKind.Single && r.Date <= state.Today)
            && !state.Bookings.Any(b => b.ReleaseShowFor == releaseId && b.Status != BookingStatus.Cancelled);

        /// <summary>Is this one of the songs the night is celebrating?</summary>
        private static bool OnTheNewRecord(CareerState state, Booking booking, string songKey) =>
            booking?.ReleaseShowFor is int id && state.Releases.FirstOrDefault(r => r.Id == id) is Release release
            && release.Tracks.Any(t => state.Recordings.Any(r => r.Id == t && r.SongKey == songKey));
    }
}
