using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    public sealed class SessionResult
    {
        /// <summary>The new recordings (A-side first), empty when a song wasn't mastered yet.</summary>
        public List<Recording> Recordings = new List<Recording>();
        /// <summary>Takes played this session, as rehearsal plays (mastery).</summary>
        public RehearsalSummary Takes;
        /// <summary>Songs that still need mastering; nothing was recorded or paid.</summary>
        public List<string> NotMastered = new List<string>();
        public int Cost;
    }

    public sealed partial class Career
    {
        /// <summary>
        /// A studio session for a single: an A-side and an optional B-side (specs/S2-singles.md "Recording").
        /// Takes played for real count as rehearsal plays (mastery). A song must be mastered to be recorded; a
        /// mastered song needs no take (the take is simulated from the band's own results, capped at its best).
        /// If either song is still unmastered after the takes, the session records nothing and costs nothing.
        /// </summary>
        public Outcome<SessionResult> RecordSingle(CareerState state, string aSide, string bSide = null, IEnumerable<RawSlotResult> takes = null)
        {
            var keys = new List<string> { aSide };
            if (!string.IsNullOrEmpty(bSide))
            {
                if (bSide == aSide) throw new ArgumentException("the B-side must be a different song", nameof(bSide));
                keys.Add(bSide);
            }

            foreach (var k in keys)
            {
                if (!state.Repertoire.ContainsKey(k)) throw new ArgumentException("song not in the repertoire: " + k);
                if (state.Recordings.Any(r => r.SongKey == k)) throw new ArgumentException("this song is already recorded: " + k);
            }

            var takeList = (takes ?? Enumerable.Empty<RawSlotResult>()).ToList();
            if (takeList.Any(t => !keys.Contains(t.SongKey))) throw new ArgumentException("a take is for a song not in this session", nameof(takes));

            var rehearsed = RecordRehearsal(state, takeList);
            var next = rehearsed.State;
            var result = new SessionResult { Takes = rehearsed.Value };

            foreach (var k in keys)
            {
                if (!RepertoireRules.IsMastered(next.Repertoire[k], Tuning)) result.NotMastered.Add(k);
            }

            if (result.NotMastered.Count > 0) return new Outcome<SessionResult>(next, result);

            var t = Tuning.Release;
            if (next.Funds < t.RecordingCost) throw new InvalidOperationException("not enough money for a studio session");
            next.Funds -= t.RecordingCost;
            result.Cost = t.RecordingCost;

            foreach (var k in keys)
            {
                var entry = next.Repertoire[k];
                var played = takeList.Where(x => x.SongKey == k)
                    .Select(x => new SongPerformance { SongKey = k, Outcome = PerformanceRules.Classify(x), Percent = x.BestHumanPercent, FullCombo = x.BestHumanFullCombo })
                    .Where(p => p.Outcome == SlotOutcome.Performed)
                    .OrderByDescending(p => p.FullCombo).ThenByDescending(p => p.Percent)
                    .FirstOrDefault();
                bool simulated = played == null;
                var take = played ?? Reception.Simulate(World, next, entry);
                var rec = new Recording
                {
                    Id = next.TakeId(),
                    SongKey = k,
                    RecordedOn = next.Today,
                    TakePercent = take.Percent,
                    TakeFullCombo = take.FullCombo,
                    TakeSimulated = simulated,
                    Quality = TakeQuality(t, take) + t.StudioLevel,
                    BSide = k == bSide,
                };
                next.Recordings.Add(rec);
                result.Recordings.Add(rec);
            }

            return new Outcome<SessionResult>(next, result);
        }

        internal static double TakeQuality(ReleaseTuning t, SongPerformance take)
        {
            if (take.FullCombo) return t.TakeFc;
            if (take.Percent >= 0.95) return t.Take95;
            if (take.Percent >= 0.90) return t.Take90;
            if (take.Percent >= 0.80) return t.Take80;
            return t.TakeBelow;
        }

        /// <summary>
        /// Puts a recording out as a single (with an optional B-side recording) on a date at least MinDaysToRelease after recording.
        /// From an album project still in development (or finalised but not out yet) it is an advance single (S3).
        /// </summary>
        public Outcome<Release> ScheduleSingle(CareerState state, int aSide, int? bSide, GameDate date)
        {
            var t = Tuning.Release;
            var next = state.Clone();
            var a = next.Recordings.FirstOrDefault(r => r.Id == aSide) ?? throw new ArgumentException("no such recording", nameof(aSide));
            Recording b = null;
            if (bSide.HasValue)
            {
                b = next.Recordings.FirstOrDefault(r => r.Id == bSide.Value) ?? throw new ArgumentException("no such recording", nameof(bSide));
                if (b.Id == a.Id) throw new ArgumentException("the B-side must be a different recording", nameof(bSide));
            }

            foreach (var r in new[] { a, b }.Where(r => r != null))
            {
                // S3: a track of an EP or album that isn't out yet can still go out first as a single.
                if (r.FirstReleaseId.HasValue && !OutLaterOnARecord(next, r, date)) throw new ArgumentException("already released: " + r.SongKey);
                if (date.Day < r.RecordedOn.Day + t.MinDaysToRelease) throw new ArgumentException("a release needs at least " + t.MinDaysToRelease + " days after recording");
            }

            if (date < next.Today) throw new ArgumentException("the release date has passed", nameof(date));

            var release = new Release
            {
                Id = next.TakeId(),
                Kind = ReleaseKind.Single,
                Title = next.Repertoire.TryGetValue(a.SongKey, out var e) ? e.Song.Title : a.SongKey,
                Date = date,
                ASide = a.Id,
                BSide = b?.Id,
            };
            next.Releases.Add(release);
            a.FirstReleaseId = release.Id;
            a.ReleasedOn = date;
            a.BSide = false;
            if (b != null)
            {
                b.FirstReleaseId = release.Id;
                b.ReleasedOn = date;
                b.BSide = true;
            }

            LinkSingle(next, release, a, b);
            return new Outcome<Release>(next, release);
        }

        /// <summary>
        /// Pushes a released or scheduled recording (an A-side, a B-side or an old one) with a campaign, a video or a
        /// radio pitch. It starts today, or on the release day if that is later. Promotion buys reach, never liking.
        /// </summary>
        public Outcome<Promotion> Promote(CareerState state, int recordingId, PromotionKind kind)
        {
            var t = Tuning.Release;
            var next = state.Clone();
            var rec = next.Recordings.FirstOrDefault(r => r.Id == recordingId) ?? throw new ArgumentException("no such recording", nameof(recordingId));
            if (!rec.ReleasedOn.HasValue) throw new ArgumentException("only a recording with a release date can be promoted", nameof(recordingId));
            int cost = PromotionCost(t, kind);
            if (next.Funds < cost) throw new InvalidOperationException("not enough money for that");
            next.Funds -= cost;
            var start = rec.ReleasedOn.Value > next.Today ? rec.ReleasedOn.Value : next.Today;
            var p = new Promotion { Id = next.TakeId(), RecordingId = rec.Id, Kind = kind, Start = start, Cost = cost };
            next.Promotions.Add(p);
            return new Outcome<Promotion>(next, p);
        }

        public static int PromotionCost(ReleaseTuning t, PromotionKind kind)
        {
            switch (kind)
            {
                case PromotionKind.CampaignSmall: return t.CampaignSmallCost;
                case PromotionKind.CampaignBig: return t.CampaignBigCost;
                case PromotionKind.Video: return t.VideoCost;
                default: return t.RadioPitchCost;
            }
        }
    }
}
