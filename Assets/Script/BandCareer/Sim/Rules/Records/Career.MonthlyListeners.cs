using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    public sealed partial class Career
    {
        /// <summary>
        /// About how many different people listened to the band in the last 28 days (DECISIONS "Monthly listeners"): each person
        /// once across every record, never a sum of per-song listeners. An estimate from what the save holds; it changes nothing.
        /// A record's listeners now are the people who still come back to it plus last Monday's new ones. Records in a scene share
        /// listeners the way <see cref="Listening"/> works out who has met the band: having heard one says nothing about another,
        /// for fans among the band's fans and for everyone else among the rest of the scene. It is never fewer than the biggest
        /// record's own listeners in each scene, and never more than the plays of the last four Mondays.
        /// </summary>
        public int MonthlyListeners(CareerState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            var records = state.Recordings.Where(r => r.IsOut(state.Today)).Select(r => r.Scenes.ToDictionary(kv => kv.Key, kv => Current(kv.Value)))
                .Concat(state.Releases.Where(r => r.Album != null && r.Date <= state.Today).Select(r => r.Album.Scenes.ToDictionary(kv => kv.Key, kv => Current(kv.Value))))
                .ToList();

            double people = 0;
            foreach (var scene in records.SelectMany(r => r.Keys).Distinct().OrderBy(x => x, StringComparer.Ordinal))
            {
                var here = records.Where(r => r.ContainsKey(scene)).Select(r => r[scene]).ToList();
                double size = Listening.WorldSize(Tuning.Release, scene);
                double fans = Math.Min(size, state.Fans.TryGetValue(scene, out var f) ? f.Everywhere : 0);
                people += Math.Max(here.Max(x => x.Fans + x.Public), Either(here.Select(x => x.Fans), fans) + Either(here.Select(x => x.Public), size - fans));
            }

            long plays = state.Recordings.Where(r => r.IsOut(state.Today)).Sum(r => LastFour(r.WeeklyListens))
                         + state.Releases.Where(r => r.Album != null && r.Date <= state.Today).Sum(r => LastFour(r.Album.WeeklyListens));
            return (int) Math.Round(Math.Min(people, plays));
        }

        private static (double Fans, double Public) Current(RecordingAudience a) =>
            Split(a.Engaged + a.Core + a.LastNewListeners, a.FansHeard, a.PublicAware);

        private static (double Fans, double Public) Current(AlbumAudience a) =>
            Split(a.Committed + a.Core + a.LastNewCommitted + a.LastNewSamplers, a.FansHeard, a.PublicHeard);

        /// <summary>Listeners now, shared between fans and everyone else as the people who have heard it are.</summary>
        private static (double Fans, double Public) Split(double now, double fansHeard, double publicHeard)
        {
            double heard = fansHeard + publicHeard;
            if (heard <= 0) return (0, 0);
            now = Math.Min(now, heard);
            return (now * fansHeard / heard, now * publicHeard / heard);
        }

        /// <summary>People out of <paramref name="of"/> who are in at least one of the groups.</summary>
        private static double Either(IEnumerable<double> groups, double of)
        {
            if (of <= 0) return 0;
            double none = 1;
            foreach (double g in groups) none *= 1 - Math.Min(1, g / of);
            return of * (1 - none);
        }

        private static long LastFour(List<int> weekly) => weekly.Skip(Math.Max(0, weekly.Count - 4)).Sum(x => (long) x);
    }
}
