using System;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Moving or cancelling a scheduled single (DECISIONS "Recording screens answers (2026-12-15)"): free until
    /// release.changeLockDays before it comes out, then locked. No fees. The recordings stay; booked promotion moves with the
    /// release (or waits for the next date it is given).
    /// </summary>
    public sealed partial class Career
    {
        /// <summary>True once a release can no longer be moved or cancelled: fewer than release.changeLockDays days to go (or out).</summary>
        public bool ReleaseLocked(CareerState state, int releaseId)
        {
            var rel = ChangeableRelease(state, releaseId);
            return rel.Date.DaysSince(state.Today) < Tuning.Release.ChangeLockDays;
        }

        /// <summary>Moves a scheduled single to another Friday, under the same date rules as <see cref="ScheduleSingle"/>.</summary>
        public Outcome<Release> MoveRelease(CareerState state, int releaseId, GameDate date)
        {
            if (ReleaseLocked(state, releaseId)) throw new InvalidOperationException("the release is too close to change now");
            var next = state.Clone();
            var rel = ChangeableRelease(next, releaseId);
            if (date < next.Today) throw new ArgumentException("the release date has passed", nameof(date));
            if (!IsReleaseDay(date)) throw new ArgumentException("singles come out on Fridays", nameof(date));
            var recs = SidesOf(next, rel);
            foreach (var r in recs)
            {
                if (date.Day < r.RecordedOn.Day + Tuning.Release.MinDaysToRelease)
                    throw new ArgumentException("a release needs at least " + Tuning.Release.MinDaysToRelease + " days after recording", nameof(date));
                // An advance single has to stay ahead of the record it comes from.
                if (r.AppearsOn.Any(id => id != rel.Id && next.Releases.Any(x => x.Id == id && x.Kind != ReleaseKind.Single && x.Date <= date)))
                    throw new ArgumentException("an advance single comes out before its record", nameof(date));
            }

            var old = rel.Date;
            rel.Date = date;
            foreach (var r in recs)
            {
                r.AppearsOn.Remove(rel.Id);
                AddAppearance(next, r, rel);
                RefreshFirstRelease(next, r);
                foreach (var p in next.Promotions.Where(p => p.RecordingId == r.Id && p.Start >= old)) p.Start = r.ReleasedOn ?? date;
            }

            return new Outcome<Release>(next, rel);
        }

        /// <summary>
        /// Takes a scheduled single off the calendar. The recordings stay (unreleased, or back to their EP or album), and so
        /// does any promotion booked for them: it starts when they next get a release date.
        /// </summary>
        public Outcome<Release> CancelRelease(CareerState state, int releaseId)
        {
            if (ReleaseLocked(state, releaseId)) throw new InvalidOperationException("the release is too close to cancel now");
            var next = state.Clone();
            var rel = ChangeableRelease(next, releaseId);
            next.Releases.Remove(rel);
            foreach (var p in next.Projects) p.AdvanceSingles.Remove(rel.Id);
            foreach (var r in SidesOf(next, rel))
            {
                var old = r.ReleasedOn;
                r.AppearsOn.Remove(rel.Id);
                RefreshFirstRelease(next, r);
                if (r.ReleasedOn.HasValue && old.HasValue)
                    foreach (var p in next.Promotions.Where(p => p.RecordingId == r.Id && p.Start >= old.Value)) p.Start = r.ReleasedOn.Value;
            }

            return new Outcome<Release>(next, rel);
        }

        private static Release ChangeableRelease(CareerState s, int releaseId)
        {
            var rel = s.Releases.FirstOrDefault(r => r.Id == releaseId) ?? throw new ArgumentException("no such release", nameof(releaseId));
            if (rel.Kind != ReleaseKind.Single) throw new ArgumentException("only a single can be moved or cancelled", nameof(releaseId));
            return rel;
        }

        private static Recording[] SidesOf(CareerState s, Release rel) =>
            new[] { (int?) rel.ASide, rel.BSide }.Where(id => id.HasValue)
                .Select(id => s.Recordings.First(r => r.Id == id.Value)).ToArray();

        /// <summary>A recording's first release, its date and B-side flag, from the releases it still appears on.</summary>
        private static void RefreshFirstRelease(CareerState s, Recording r)
        {
            var first = r.AppearsOn.Select(id => s.Releases.FirstOrDefault(x => x.Id == id)).Where(x => x != null)
                .OrderBy(x => x.Date).ThenBy(x => x.Id).FirstOrDefault();
            r.FirstReleaseId = first?.Id;
            r.ReleasedOn = first?.Date;
            r.BSide = first != null && first.Kind == ReleaseKind.Single && first.BSide == r.Id;
        }
    }
}
