using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    public sealed partial class Career
    {
        /// <summary>
        /// How often a recording has been played, the way a streaming page counts it: on its own, plus once for every play of each
        /// EP or album it's on. For showing only: chart positions, popularity and income keep to <see cref="Recording.TotalListens"/>.
        /// People who tried a record and stopped early count for its opening track alone, because the save doesn't hold how far
        /// each of them got. It changes nothing.
        /// </summary>
        /// <param name="weeks">Only the last this many Mondays (4 = the last 28 days). Null = since it came out.</param>
        public long SongPlays(CareerState state, int recordingId, int? weeks = null)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            var rec = state.Recordings.FirstOrDefault(r => r.Id == recordingId);
            if (rec == null || !rec.IsOut(state.Today)) return 0;

            double plays = weeks.HasValue ? Last(rec.WeeklyListens, weeks.Value) : rec.TotalListens;
            foreach (var rel in state.Releases.Where(r => r.Album != null && r.Date <= state.Today && r.Tracks.Contains(recordingId)))
            {
                double record = weeks.HasValue ? Last(rel.Album.WeeklyListens, weeks.Value) : rel.Album.TotalListens;
                plays += rel.Tracks[0] == recordingId ? record : record * WholePlays(rel.Album);
            }

            return (long) Math.Round(plays);
        }

        /// <summary>The share of a record's plays that went all the way through: everything but the people who stopped early, once each.</summary>
        private static double WholePlays(AlbumListening album) =>
            album.TotalListens <= 0 ? 0 : Math.Max(0, 1 - album.Scenes.Values.Sum(a => a.Samplers) / album.TotalListens);

        private static long Last(List<int> weekly, int weeks) => weekly.Skip(Math.Max(0, weekly.Count - Math.Max(0, weeks))).Sum(x => (long) x);
    }
}
