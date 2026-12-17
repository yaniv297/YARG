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
        /// <summary>Per song, in session order: the player's best take and the band's usual take, and which one was used.</summary>
        public List<TakeOption> TakeOptions = new List<TakeOption>();
        /// <summary>The studio days used (only when something was recorded).</summary>
        public GameDate? FirstDay;
        public GameDate? LastDay;
        /// <summary>Set when a booked gig is in the way: nothing happened.</summary>
        public string Refusal;
        public GameDate? NextFree;
    }

    /// <summary>The two takes a song can be recorded from (DECISIONS "Recording screens answers": playing never leaves you worse off).</summary>
    public sealed class TakeOption
    {
        public string SongKey;
        /// <summary>The player's best usable take this session (performed, full speed), or null.</summary>
        public SongPerformance Played;
        /// <summary>The band's usual take, drawn before the session; null for a song that wasn't mastered then.</summary>
        public SongPerformance Usual;
        /// <summary>The recording was made from the usual take.</summary>
        public bool UsedUsual;
    }

    public sealed partial class Career
    {
        /// <summary>
        /// A studio session for a single: an A-side and an optional B-side (specs/S2-singles.md "Recording"). It takes today
        /// and tomorrow (release.studioDays) and is refused, with nothing done, when a gig is booked on either day; the refusal
        /// says when the band is next free. Takes played for real count as rehearsal plays (mastery). A song must be mastered
        /// to be recorded. Each song is recorded from the player's best take, or from the band's usual take when there is no
        /// played take or the player picks it (<paramref name="useUsualTake"/>); the usual take is the one drawn before the
        /// session (<see cref="DrawUsualTakes"/>), else drawn now from the state before the takes. If either song is still
        /// unmastered after the takes, the session records nothing and costs nothing.
        /// </summary>
        /// <param name="levels">MONEY T130: each song's studio level (basic when not given). The session costs every song's price.</param>
        public Outcome<SessionResult> RecordSingle(CareerState state, string aSide, string bSide = null, IEnumerable<RawSlotResult> takes = null,
            IEnumerable<string> useUsualTake = null, IDictionary<string, StudioLevel> levels = null)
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
            var usualWanted = UsualWanted(keys, useUsualTake);

            var t = Tuning.Release;
            var studio = Studio.Check(state, t.StudioDays);
            if (!studio.Free)
            {
                return new Outcome<SessionResult>(state.Clone(), new SessionResult
                {
                    Refusal = Studio.Refusal(state, studio, "single:" + aSide), NextFree = studio.NextFree,
                });
            }

            var usual = keys.ToDictionary(k => k, k => UsualTakeOf(state, k));
            foreach (var k in usualWanted)
                if (usual[k] == null) throw new ArgumentException("only a song mastered before the session has a usual take: " + k, nameof(useUsualTake));
            var rehearsed = RecordRehearsal(state, takeList);
            var next = rehearsed.State;
            var result = new SessionResult { Takes = rehearsed.Value };

            foreach (var k in keys)
            {
                if (!RepertoireRules.IsMastered(next.Repertoire[k], Tuning)) result.NotMastered.Add(k);
            }

            if (result.NotMastered.Count > 0) return new Outcome<SessionResult>(next, result);

            // MONEY T130: every song at its level; the whole session must be affordable before anything is recorded.
            result.Cost = SessionCost(next, keys, levels);
            if (Money.Available(next) < result.Cost) throw new InvalidOperationException("not enough money for a studio session");

            foreach (var k in keys)
            {
                var option = ChooseTake(next, k, takeList, usual[k], usualWanted.Contains(k));
                result.TakeOptions.Add(option);
                var take = option.UsedUsual ? option.Usual : option.Played;
                var rec = new Recording
                {
                    Id = next.TakeId(),
                    SongKey = k,
                    RecordedOn = next.Today,
                    TakePercent = take.Percent,
                    TakeFullCombo = take.FullCombo,
                    TakeSimulated = option.UsedUsual,
                    BSide = k == bSide,
                };
                PutInStudio(next, rec, StudioMoney.LevelOf(levels, k), TakeQuality(t, take), null);
                next.Recordings.Add(rec);
                result.Recordings.Add(rec);
                next.UsualTakes.Remove(k);
            }

            result.FirstDay = studio.First;
            result.LastDay = studio.Last;
            next.StudioSessions.Add(new StudioSession { First = studio.First, Last = studio.Last });
            return new Outcome<SessionResult>(next, result);
        }

        /// <summary>
        /// The band's usual take of each mastered song, drawn now and stored, before a manual studio session: a song that
        /// already has one keeps it (no reroll, also after a reload or a later session) until it is recorded. Songs that
        /// aren't mastered have none and are left out. The take is simulated from the band's own results, never above its best.
        /// </summary>
        public Outcome<Dictionary<string, UsualTake>> DrawUsualTakes(CareerState state, IEnumerable<string> songKeys)
        {
            var next = state.Clone();
            var result = new Dictionary<string, UsualTake>();
            foreach (var k in (songKeys ?? Enumerable.Empty<string>()).Distinct())
            {
                if (!next.Repertoire.TryGetValue(k, out var entry)) throw new ArgumentException("song not in the repertoire: " + k);
                if (!next.UsualTakes.TryGetValue(k, out var take))
                {
                    if (!RepertoireRules.IsMastered(entry, Tuning) || entry.Recent.Count == 0) continue;
                    var sim = Reception.Simulate(World, next, entry);
                    take = new UsualTake { Percent = sim.Percent, FullCombo = sim.FullCombo, DrawnOn = next.Today };
                    next.UsualTakes[k] = take;
                }

                result[k] = take.Copy();
            }

            return new Outcome<Dictionary<string, UsualTake>>(next, result);
        }

        /// <summary>The stored usual take, else one drawn from this state (not stored); null for a song that isn't mastered here.</summary>
        internal SongPerformance UsualTakeOf(CareerState state, string songKey)
        {
            if (state.UsualTakes.TryGetValue(songKey, out var stored))
                return new SongPerformance { SongKey = songKey, Outcome = SlotOutcome.Simulated, Percent = stored.Percent, FullCombo = stored.FullCombo };
            var entry = state.Repertoire[songKey];
            if (!RepertoireRules.IsMastered(entry, Tuning) || entry.Recent.Count == 0) return null;
            return Reception.Simulate(World, state, entry);
        }

        /// <summary>
        /// Which take a song is recorded from: the player's best performed take (an FC first, then the highest percent) unless
        /// they picked the usual take or played none. A song mastered only during the session and never played cleanly falls
        /// back to a take simulated from the state after the session.
        /// </summary>
        internal TakeOption ChooseTake(CareerState after, string songKey, List<RawSlotResult> takes, SongPerformance usual, bool wantUsual)
        {
            var played = takes.Where(x => x.SongKey == songKey)
                .Select(x => new SongPerformance { SongKey = songKey, Outcome = PerformanceRules.Classify(x), Percent = x.BestHumanPercent, FullCombo = x.BestHumanFullCombo })
                .Where(x => x.Outcome == SlotOutcome.Performed)
                .OrderByDescending(x => x.FullCombo).ThenByDescending(x => x.Percent)
                .FirstOrDefault();
            if (usual == null && played == null) usual = Reception.Simulate(World, after, after.Repertoire[songKey]);
            return new TakeOption { SongKey = songKey, Played = played, Usual = usual, UsedUsual = wantUsual || played == null };
        }

        private static HashSet<string> UsualWanted(List<string> keys, IEnumerable<string> useUsualTake)
        {
            var wanted = new HashSet<string>(useUsualTake ?? Enumerable.Empty<string>());
            foreach (var k in wanted)
                if (!keys.Contains(k)) throw new ArgumentException("the usual take is for a song not in this session: " + k, nameof(useUsualTake));
            return wanted;
        }

        /// <summary>True on a day a studio session (single or album) has booked.</summary>
        public bool InStudio(CareerState state, GameDate date) => state.StudioSessions.Any(x => x != null && x.Covers(date));

        internal static double TakeQuality(ReleaseTuning t, SongPerformance take)
        {
            if (take.FullCombo) return t.TakeFc;
            if (take.Percent >= 0.95) return t.Take95;
            if (take.Percent >= 0.90) return t.Take90;
            if (take.Percent >= 0.80) return t.Take80;
            return t.TakeBelow;
        }

        /// <summary>Singles come out on Fridays (DECISIONS "Recording screens answers").</summary>
        public static bool IsReleaseDay(GameDate date) => date.Weekday == DayOfWeek.Friday;

        /// <summary>
        /// The first day a single of these recordings can come out: the first Friday at least release.minDaysToRelease after
        /// the later recording, and not before today.
        /// </summary>
        public GameDate EarliestRelease(CareerState state, int aSide, int? bSide = null)
        {
            var from = state.Today;
            foreach (var id in bSide.HasValue ? new[] { aSide, bSide.Value } : new[] { aSide })
            {
                var r = state.Recordings.FirstOrDefault(x => x.Id == id) ?? throw new ArgumentException("no such recording: " + id);
                var ready = r.RecordedOn.AddDays(Tuning.Release.MinDaysToRelease);
                if (ready > from) from = ready;
            }

            return from.OnOrAfter(DayOfWeek.Friday);
        }

        /// <summary>The release dates the date picker offers: the earliest allowed Friday, then every Friday after it.</summary>
        public IReadOnlyList<GameDate> ReleaseDays(CareerState state, int aSide, int? bSide, int count)
        {
            var first = EarliestRelease(state, aSide, bSide);
            return Enumerable.Range(0, Math.Max(0, count)).Select(i => first.AddDays(7 * i)).ToList();
        }

        /// <summary>
        /// Puts a recording out as a single (with an optional B-side recording) on a Friday at least MinDaysToRelease after
        /// recording (<see cref="EarliestRelease"/>). From an album project still in development (or finalised but not out
        /// yet) it is an advance single (S3); a track of an EP or album that is already out can be a later single, the same
        /// recording carrying on (its history still starts with the record). A recording goes out as a single only once.
        /// Promotion still waiting from a cancelled release starts on the new date.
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
                // S3: a track of an EP or album can go out as a single before the record (advance) or after it (later single).
                if (r.AppearsOn.Any(id => next.Releases.Any(x => x.Id == id && x.Kind == ReleaseKind.Single))) throw new ArgumentException("already released: " + r.SongKey);
                if (date.Day < r.RecordedOn.Day + t.MinDaysToRelease) throw new ArgumentException("a release needs at least " + t.MinDaysToRelease + " days after recording");
            }

            if (date < next.Today) throw new ArgumentException("the release date has passed", nameof(date));
            if (!IsReleaseDay(date)) throw new ArgumentException("singles come out on Fridays", nameof(date));
            var waiting = new[] { a, b }.Where(r => r != null && !r.ReleasedOn.HasValue).Select(r => r.Id).ToList();
            // Its first release? (A later single from a record that's already out keeps the record as its first.)
            bool aFirst = !a.FirstReleaseId.HasValue || OutLaterOnARecord(next, a, date);
            bool bFirst = b != null && (!b.FirstReleaseId.HasValue || OutLaterOnARecord(next, b, date));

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
            if (aFirst)
            {
                a.FirstReleaseId = release.Id;
                a.ReleasedOn = date;
                a.BSide = false;
                Nearby(next, a, date);
            }

            if (bFirst)
            {
                b.FirstReleaseId = release.Id;
                b.ReleasedOn = date;
                b.BSide = true;
            }

            LinkSingle(next, release, a, b);
            foreach (var p in next.Promotions.Where(p => waiting.Contains(p.RecordingId))) p.Start = date;
            return new Outcome<Release>(next, release);
        }

        /// <summary>The people already around a small band hear its first few singles: friends, and whoever was at the last gigs.</summary>
        private void Nearby(CareerState next, Recording rec, GameDate date)
        {
            var t = Tuning.Release;
            if (t.NearbyShare <= 0 || next.Releases.Count(r => r.Kind == ReleaseKind.Single) > t.NearbySingles) return;
            foreach (var gig in next.Gigs.Where(g => g.VenueId != null && next.Today.DaysSince(g.Date) <= t.NearbyDays))
            {
                var scenes = World.City.Venue(gig.VenueId)?.Scenes;
                double all = scenes == null ? 0 : scenes.Values.Sum();
                if (all <= 0) continue;
                foreach (var s in scenes.OrderBy(s => s.Key, StringComparer.Ordinal)) rec.In(s.Key).Pending += gig.Attendance * t.NearbyShare * s.Value / all;
            }

            if (World.Scenes.Count == 0 || !next.Repertoire.TryGetValue(rec.SongKey, out var entry)) return;
            var profile = World.Songs.Profile(entry.Song);
            rec.In(World.Scenes.OrderByDescending(s => Fit.Of(profile, s)).ThenBy(s => s.Id, StringComparer.Ordinal).First().Id).Pending += FriendsNow(next);
        }

        /// <summary>
        /// Pushes a released or scheduled recording (an A-side, a B-side or an old one) with a campaign, a video or a
        /// radio pitch. It starts today, or on the release day if that is later. Promotion buys reach, never liking.
        /// </summary>
        public Outcome<Promotion> Promote(CareerState state, int recordingId, PromotionKind kind)
        {
            if (Channels.Is(kind)) throw new ArgumentException("a channel needs a budget", nameof(kind));
            return Promote(state, recordingId, kind, null);
        }

        private Outcome<Promotion> Promote(CareerState state, int recordingId, PromotionKind kind, int? budget)
        {
            var t = Tuning.Release;
            var next = state.Clone();
            var rec = next.Recordings.FirstOrDefault(r => r.Id == recordingId) ?? throw new ArgumentException("no such recording", nameof(recordingId));
            if (!rec.ReleasedOn.HasValue) throw new ArgumentException("only a recording with a release date can be promoted", nameof(recordingId));
            int cost = budget ?? PromotionCost(t, kind);
            Money.Spend(next, LedgerKinds.Promotion, cost, "that", recording: recordingId); // MONEY T127
            // A campaign for a single still to come starts with it (a later single from a record that's out, S3, too).
            var upcoming = next.Releases.Where(r => r.Kind == ReleaseKind.Single && (r.ASide == rec.Id || r.BSide == rec.Id) && r.Date > next.Today)
                .OrderBy(r => r.Date.Day).FirstOrDefault();
            var start = upcoming != null ? upcoming.Date : rec.ReleasedOn.Value > next.Today ? rec.ReleasedOn.Value : next.Today;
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
