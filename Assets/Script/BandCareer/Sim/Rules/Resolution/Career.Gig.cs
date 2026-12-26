using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>One slot of a played gig, as it ended up.</summary>
    public sealed class GigSlotResult
    {
        public int Position;
        public string SongKey;
        public SlotMode Mode;
        public SongPerformance Performance;
        /// <summary>Null for a slot that was not reached.</summary>
        public SongReaction Reaction;
        public int MasteryGained;
        public bool Debuted;
    }

    /// <summary>What happened to one scene's fans at a gig.</summary>
    public sealed class SceneFanChange
    {
        public string SceneId;
        public int DevotedBefore, CasualBefore, EstablishedBefore;
        public int NewCasual;
        /// <summary>Diagnostics (12-16): locals of this scene in the crowd, and how many of them hadn't seen the band before.</summary>
        public int Locals;
        public double Newcomers;
        /// <summary>T136: friends of fans and curious newcomers in the crowd (all new to the band).</summary>
        public int Brought, Curious;
        /// <summary>Casual fans who became established tonight (FANS T88; before T88 this was casual → devoted).</summary>
        public int Promoted;
        /// <summary>FANS T88: established fans who became devoted tonight.</summary>
        public int Deepened;
        /// <summary>FANS T88: how meaningful the night was for this scene's fans (0..1): new or beloved songs, not a repeated set.</summary>
        public double Meaning = 1;
        public int DriftedAway;
        public int DevotedAfter, CasualAfter, EstablishedAfter;
        /// <summary>Minutes-weighted reaction of this scene's locals and fans (null where none came).</summary>
        public double? LocalReaction, CasualReaction;
    }

    /// <summary>Live play of a released song: locals new to it who look it up afterwards (S2 "Live play").</summary>
    public sealed class LivePlayContacts
    {
        public string SongKey;
        public int RecordingId;
        public string SceneId;
        /// <summary>Locals in the crowd who had neither seen the band at this venue before nor heard the record.</summary>
        public double NewToIt;
        /// <summary>That scene's locals' reaction to the song.</summary>
        public double Reaction;
        /// <summary>Contacts added to the recording's pending exposure (counted next Monday).</summary>
        public double Contacts;
    }

    public enum SingAlongKind
    {
        /// <summary>First sung back at least liveRelease.sungBackLateDays after it came out.</summary>
        Late,
        /// <summary>A B-side or album track that never caught on, sung back for the first time.</summary>
        Overlooked,
    }

    public sealed class RemarkableSingAlong
    {
        public string SongKey;
        public int RecordingId;
        public SingAlongKind Kind;
    }

    public sealed class GigResult
    {
        public GigRecord Record;
        public Crowd Crowd;
        /// <summary>A festival set: how many watched, song by song, and why it changed. Null for any other gig.</summary>
        public FestivalCrowdFlow CrowdFlow;
        public List<GigSlotResult> Slots = new List<GigSlotResult>();
        public double Reaction;
        public bool CutShort;
        public bool GatePassed;
        public bool BadGig;
        public int Fee;
        public int Costs;
        /// <summary>The fee or door money minus costs, as the gig report says it. Merch is on top.</summary>
        public int Net => Fee - Costs;
        /// <summary>MONEY T128: merch sold on the night, after its own costs.</summary>
        public int Merch;
        /// <summary>How the night was paid (DealKinds), for the words.</summary>
        public string DealKind;
        /// <summary>Everything the night made.</summary>
        public int Earned => Net + Merch;
        public double BuzzBefore, BuzzAfter;
        public bool FirstSellOut;
        /// <summary>True while repeated bad gigs have word going round (this one included).</summary>
        public bool LiveRepDamaged;
        public List<SceneFanChange> Fans = new List<SceneFanChange>();
        /// <summary>S2: released songs played tonight, per scene of locals.</summary>
        public List<LivePlayContacts> LivePlay = new List<LivePlayContacts>();
        /// <summary>S2: the song of the band's first sung-back gig, when it was this one.</summary>
        public string SungBackSong;
        /// <summary>Every released song the crowd sang back tonight (logged on each song; most are only logged).</summary>
        public List<string> SungBackSongs = new List<string>();
        /// <summary>A rare sing-along story tonight (a song first sung back long after release, or an overlooked track), at most one.</summary>
        public RemarkableSingAlong SingAlongStory;
        /// <summary>S2: released songs that had caught on and were played live tonight for the first time.</summary>
        public List<string> CaughtOnDebuts = new List<string>();
        /// <summary>The other band on the bill and how they did. Null = the band's own night.</summary>
        public GuestSet Guest;
        public Breakdown Breakdown;
    }

    public sealed partial class Career
    {
        /// <summary>
        /// Resolves today's gig (S1-rules 4.3, 4.6, 4.7). <paramref name="manual"/> holds YARG's results for the PLAY
        /// slots in set order; a PLAY slot with no result, and every slot after the first unreached one, was not
        /// reached. <paramref name="cutShort"/> is true when the player quit (or the game found a crash on open).
        /// </summary>
        public Outcome<GigResult> PlayGig(CareerState state, GigPlan plan, IReadOnlyList<RawSlotResult> manual, bool cutShort)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            manual = manual ?? Array.Empty<RawSlotResult>();

            var next = state.Clone();
            var booking = next.Bookings.FirstOrDefault(b => b.Id == plan.BookingId);
            if (booking == null) throw new ArgumentException("no booking " + plan.BookingId, nameof(plan));
            if (booking.Status != BookingStatus.Booked) throw new InvalidOperationException("booking " + booking.Id + " is not booked");
            if (booking.Date != next.Today) throw new InvalidOperationException("booking " + booking.Id + " is not today");
            if (plan.Slots.Count == 0) throw new ArgumentException("a gig needs at least one slot", nameof(plan));
            if (plan.Slots.Select(s => s.SongKey).Distinct().Count() != plan.Slots.Count)
                throw new ArgumentException("a song can only be in the set once", nameof(plan));
            int needManual = ManualSlotsNeeded(Tuning, state, plan.Slots.Select(s => s.SongKey), booking.ReleaseShowFor.HasValue);
            if (plan.Slots.Count(sl => sl.Mode == SlotMode.Play) < needManual)
                throw new ArgumentException("at least " + needManual + " songs must be played for real", nameof(plan));

            var venue = Venue(booking.VenueId);
            var t = Tuning;
            var today = next.Today;
            var result = new GigResult { CutShort = cutShort, BuzzBefore = next.Buzz };
            var bd = new Breakdown("Gig", 0, venue.Name + ", " + today + ", seed " + next.Seed.ToString(CultureInfo.InvariantCulture));
            result.Breakdown = bd;

            // ---- 1. who came (from the state before the gig) ----
            var crowd = Attendance.Compute(World, state, venue, today, false);
            result.Crowd = crowd;
            bd.Parts.Add(crowd.Breakdown);

            // ---- 2. the slots: classify, simulate, react (all against the state before the gig) ----
            int m = 0;
            bool stopped = false;
            var slotsPart = bd.Add("Set", 0, plan.Slots.Count + " slots");
            for (int i = 0; i < plan.Slots.Count; i++)
            {
                var slot = plan.Slots[i];
                if (!state.Repertoire.TryGetValue(slot.SongKey, out var entry))
                    throw new ArgumentException("song " + slot.SongKey + " is not in the repertoire", nameof(plan));
                var line = new GigSlotResult { Position = i + 1, SongKey = slot.SongKey, Mode = slot.Mode };

                if (slot.Mode == SlotMode.Play)
                {
                    var raw = m < manual.Count ? manual[m] : null;
                    m++;
                    if (raw != null && raw.SongKey != null && raw.SongKey != slot.SongKey)
                        throw new ArgumentException("manual result " + m + " is for " + raw.SongKey + ", slot " + (i + 1) + " is " + slot.SongKey);
                    var outcome = stopped || raw == null ? SlotOutcome.NotReached : PerformanceRules.Classify(raw);
                    line.Performance = new SongPerformance
                    {
                        SongKey = slot.SongKey,
                        Outcome = outcome,
                        Percent = raw?.BestHumanPercent ?? 0,
                        FullCombo = raw?.BestHumanFullCombo ?? false,
                        GoldStars = raw?.BestHumanGoldStars ?? false,
                    };
                }
                else
                {
                    if (!RepertoireRules.IsEligible(entry, t))
                        throw new InvalidOperationException(slot.SongKey + " is not mastered and debuted, so it can't be simulated");
                    line.Performance = stopped
                        ? new SongPerformance { SongKey = slot.SongKey, Outcome = SlotOutcome.NotReached }
                        : Reception.Simulate(World, state, entry);
                }

                if (line.Performance.Outcome == SlotOutcome.NotReached)
                {
                    stopped = true;
                }
                else
                {
                    line.Reaction = Reception.React(World, state, crowd, line.Performance, SongMinutes(entry), i == plan.Slots.Count - 1);
                    var p = slotsPart.Add("#" + line.Position + " " + entry.Song.Title, line.Reaction.Reaction,
                        line.Performance.Outcome + (slot.Mode == SlotMode.Sim ? " (sim)" : ""));
                    p.Parts.Add(line.Reaction.Breakdown);
                }

                result.Slots.Add(line);
            }

            var heard = result.Slots.Where(s => s.Reaction != null).ToList();
            var setKeys = heard.Where(l => l.Performance.Outcome != SlotOutcome.Skipped).Select(l => l.SongKey).Distinct().ToList();
            var reactions = heard.Select(s => s.Reaction).ToList();
            double setMinutes = heard.Where(s => s.Performance.Outcome != SlotOutcome.Skipped).Sum(s => s.Reaction.Minutes);
            double slotMinutes = SlotMinutes(state, booking);
            if (reactions.Count > 0)
            {
                var order = SetOrderOf(state, result);
                result.Reaction = Reception.GigReaction(World, reactions, setMinutes, ExpectedMinutes(state, booking), order, out var gigBd);
                gigBd.Add("set minutes", setMinutes, "slot " + slotMinutes.ToString("0", CultureInfo.InvariantCulture));
                bd.Parts.Add(gigBd);
            }

            var outcomes = result.Slots.Select(s => s.Performance.Outcome).ToList();
            result.GatePassed = PerformanceRules.RewardGate(outcomes, cutShort);
            // A whole-gig simulation (FullSimulation: only allowed once the band has earned it) pays and grows the band exactly
            // as a played gig does; the gate otherwise wants at least one song played for real.
            if (!result.GatePassed && !cutShort && !plan.Slots.Any(sl => sl.Mode == SlotMode.Play) && outcomes.Contains(SlotOutcome.Simulated))
                result.GatePassed = true;
            result.BadGig = reactions.Count > 0 && result.Reaction < t.Resolution.BadGig;

            // ---- 2b. a festival set: people come and go song by song; what counts is who watched (FestivalCrowd.cs) ----
            var flow = CrowdFlowFor(state, booking, crowd, heard.Count);
            if (flow != null)
            {
                foreach (var h in heard) flow.Step(h.Reaction.Reaction);
                crowd = flow.Watched(crowd);
                result.Crowd = crowd;
                result.CrowdFlow = flow;
                bd.Add("festival crowd", crowd.Attendance, "came " + flow.Counts[0] + ", peak " + flow.Peak + ", end " + flow.Counts[flow.Counts.Count - 1]);
            }

            // ---- 3. money ----
            var deal = booking.Deal ?? Deals.For(World, state, venue); // MONEY T128
            result.DealKind = deal.Kind;
            if (result.GatePassed)
            {
                result.Fee = deal.Pays(crowd.Attendance);
                result.Merch = HasMerch(state) ? Deals.Merch(World, crowd) : 0;
            }

            int firstEntry = next.NextMoneyId;
            result.Costs = Money.Settle(next, booking.Id, result.Fee, result.Merch, deal.Costs);
            var money = bd.Add("Money", result.Earned, deal.Kind + ", ticket " + deal.Ticket);
            money.Add("fee", result.Fee, result.GatePassed ? deal.Kind == DealKinds.Flat ? "paid in full" : Num(deal.Share) + " of " + crowd.Attendance + " tickets, guarantee " + deal.Fee
                : cutShort ? "cut short: no fee" : "nothing performed: no fee");
            money.Add("merch", result.Merch);
            money.Add("gig costs", -result.Costs, "tier " + venue.Tier);

            // ---- 4. the songs: mastery, debut, reputation ----
            foreach (var line in result.Slots)
            {
                var entry = next.Repertoire[line.SongKey];
                var perf = line.Performance;
                if (perf.Outcome == SlotOutcome.NotReached) continue;
                if (line.Mode == SlotMode.Play)
                {
                    bool before = entry.Debuted;
                    line.MasteryGained = RepertoireRules.ApplyManual(entry, perf, today, t, true);
                    line.Debuted = !before && entry.Debuted;
                }
                else
                {
                    entry.TimesSimulated++;
                }
            }

            var fanReaction = SceneReactions(heard);
            var repPart = bd.Add("Song reputation", 0);
            foreach (var line in heard)
            {
                if (line.Performance.Outcome == SlotOutcome.Skipped) continue;
                UpdateReputation(next, state, crowd, line, repPart);
            }

            // ---- 5. fans ----
            var rng = Rng.For(next.Seed, "fans", booking.Id);
            var fansPart = bd.Add("Fans", 0, result.GatePassed ? "gate passed" : "gate failed: no growth");
            // Short sets convert less, by the share of the booked time actually played (not the song count).
            double coverage = slotMinutes <= 0 ? 1 : Math.Min(1, setMinutes / slotMinutes);
            fansPart.Add("set coverage", coverage, Num(setMinutes) + " of " + Num(slotMinutes) + " minutes");
            // Repeat crowds: this venue's regulars who already saw you don't convert again. Some turn over each week.
            var here = next.VenueWith(venue.Id);
            if (here.LastPlayed.HasValue && here.Reached.Count > 0)
            {
                double weeks = today.DaysSince(here.LastPlayed.Value) / 7.0;
                double keep = Math.Pow(1 - t.Resolution.RegularsTurnoverPerWeek, weeks);
                foreach (var k in here.Reached.Keys.ToList()) here.Reached[k] *= keep;
            }
            var newShare = new Dictionary<string, double>();
            var sceneIds = crowd.Segments.Where(s => s.SceneId != null).Select(s => s.SceneId).Distinct().OrderBy(s => s, StringComparer.Ordinal).ToList();
            foreach (var sceneId in sceneIds)
            {
                var fans = next.Fans.TryGetValue(sceneId, out var f) ? f : (next.Fans[sceneId] = new SceneFans());
                var change = new SceneFanChange
                {
                    SceneId = sceneId,
                    DevotedBefore = fans.Devoted,
                    CasualBefore = fans.Casual,
                    EstablishedBefore = fans.Established,
                };
                var rLocal = ConversionReaction(fanReaction, sceneId, CrowdGroup.Local, t.Resolution.StandoutWeight);
                var rCasual = ConversionReaction(fanReaction, sceneId, CrowdGroup.Casual, t.Resolution.StandoutWeight);
                var rEstablished = ConversionReaction(fanReaction, sceneId, CrowdGroup.Established, t.Resolution.StandoutWeight);
                change.Meaning = Meaning(next, setKeys, sceneId) * (1 + World.Tuning.Atmosphere.Conversion * Atmosphere.Of(World, crowd)); // PACKED T97
                change.LocalReaction = rLocal;
                change.CasualReaction = rCasual;
                var part = fansPart.Add(sceneId, 0);
                int audience = World.SceneAudience(sceneId);
                double room = audience <= 0 ? 0 : Math.Max(0, 1 - fans.Total / (double) audience);
                part.Add("room", room, fans.Total + " of " + audience);
                int locals = crowd.Count(CrowdGroup.Local, sceneId);
                int casualThere = crowd.Count(CrowdGroup.Casual, sceneId);
                double pool = World.Regulars(venue) * venue.Share(sceneId) * t.Resolution.CatchmentFactor;
                here.Reached.TryGetValue(sceneId, out var seen);
                double newFraction = pool <= 0 ? 1 : Math.Max(0, 1 - seen / pool);
                double newcomers = locals * newFraction;
                change.Locals = locals;
                change.Brought = crowd.Count(CrowdGroup.Brought, sceneId);
                change.Curious = crowd.Count(CrowdGroup.Curious, sceneId);
                change.Newcomers = newcomers + change.Brought + change.Curious;
                newShare[sceneId] = newFraction;
                part.Add("new faces", newcomers, Num(seen) + " of " + Num(pool) + " of this venue's crowd already saw you");
                if (pool > 0 && locals > 0) here.Reached[sceneId] = Math.Min(pool, seen + newcomers);

                if (result.GatePassed)
                {
                    double wantNew = 0;
                    if (rLocal.HasValue && newcomers > 0)
                    {
                        wantNew += newcomers * t.Resolution.Conversion(rLocal.Value);
                    }

                    foreach (var (group, n) in new[] { (CrowdGroup.Brought, change.Brought), (CrowdGroup.Curious, change.Curious) }) // T136
                    {
                        var r = ConversionReaction(fanReaction, sceneId, group, t.Resolution.StandoutWeight);
                        if (r.HasValue && n > 0)
                            wantNew += n * t.Resolution.Conversion(r.Value) * (group == CrowdGroup.Curious && booking.Festival != null ? t.Resolution.FestivalPassersBy : 1);
                    }

                    if (wantNew > 0)
                    {
                        wantNew *= t.Resolution.ConvLocal * room * coverage * (1 + t.Atmosphere.Conversion * Atmosphere.Of(World, crowd)) // PACKED T97
                            * (booking.ReleaseShowFor.HasValue ? ReleaseShowFans : 1);
                        change.NewCasual = Whole(wantNew, ref rng);
                        part.Add("new faces -> casual", change.NewCasual, Num(wantNew) + " expected from " + Num(change.Newcomers) + " new faces"
                                                                          + (rLocal.HasValue ? ", regulars at r " + Num(rLocal.Value) : ""));
                    }

                    double devotion = World.Scenes.FirstOrDefault(x => x.Id == sceneId)?.Devotion ?? 1;
                    if (rCasual.HasValue && casualThere > 0)
                    {
                        double want = casualThere * t.Resolution.ConvCasual * t.Resolution.Conversion(rCasual.Value) * devotion * room * coverage * change.Meaning;
                        change.Promoted = Math.Min(fans.Casual, Whole(want, ref rng));
                        part.Add("casual -> established", change.Promoted, Num(want) + " expected from " + casualThere + " casual at r " + Num(rCasual.Value)
                                                                           + (devotion != 1 ? ", scene devotion " + Num(devotion) : "")
                                                                           + ", meaning " + Num(change.Meaning));
                    }

                    int establishedThere = crowd.Count(CrowdGroup.Established, sceneId);
                    if (rEstablished.HasValue && establishedThere > 0)
                    {
                        // FANS T88: the next step is harder (convEstablished), and needs a meaningful night just the same.
                        double want = establishedThere * t.Resolution.ConvEstablished * t.Resolution.Conversion(rEstablished.Value) * devotion * coverage * change.Meaning;
                        change.Deepened = Math.Min(fans.Established, Whole(want, ref rng));
                        part.Add("established -> devoted", change.Deepened, Num(want) + " expected from " + establishedThere + " established at r " + Num(rEstablished.Value));
                    }
                }

                if (result.BadGig && rCasual.HasValue && casualThere > 0)
                {
                    double want = casualThere * t.Resolution.BadGigCasualLoss * Math.Max(0, -rCasual.Value);
                    change.DriftedAway = Math.Min(fans.Casual - change.Promoted, Whole(want, ref rng));
                    part.Add("casual drifted away", -change.DriftedAway, "bad gig");
                }

                int oldTotal = fans.Total;
                fans.Casual += change.NewCasual - change.Promoted - change.DriftedAway;
                if (change.NewCasual > 0) Eras.Discovered(next, sceneId, change.NewCasual); // T91
                fans.Established += change.Promoted - change.Deepened;
                WordOfMouth.KeenAfterGig(next, change); // T137
                fans.Devoted += change.Deepened;
                change.DevotedAfter = fans.Devoted;
                change.CasualAfter = fans.Casual;
                change.EstablishedAfter = fans.Established;
                part.Value = fans.Total - oldTotal;

                // Leavers take their share of what the scene knows; newcomers know tonight's songs.
                foreach (var rep in next.Reputation.Values)
                {
                    if (!rep.Scenes.TryGetValue(sceneId, out var mem)) continue;
                    if (change.DriftedAway > 0 && oldTotal > 0) mem.Known *= (oldTotal - change.DriftedAway) / (double) oldTotal;
                }

                if (change.NewCasual > 0)
                {
                    foreach (var line in heard.Where(l => l.Performance.Outcome != SlotOutcome.Skipped))
                    {
                        var mem = Memory(next, line.SongKey, sceneId);
                        mem.Known = Math.Min(fans.Total, mem.Known + change.NewCasual);
                    }
                }

                if (change.NewCasual + change.Promoted + change.DriftedAway > 0 || oldTotal > 0) result.Fans.Add(change);
            }

            result.Guest = GuestSetOf(World, state, state.Bookings.First(b => b.Id == plan.BookingId));
            // Away, the new fans live there: still the band's fans, counted where they live.
            var awayCity = World.IsAway(venue) ? World.CityOf(venue) : null;
            if (awayCity != null)
            {
                if (!next.FansAway.TryGetValue(awayCity.Id, out var livesThere)) next.FansAway[awayCity.Id] = livesThere = new Dictionary<string, double>();
                foreach (var change in result.Fans.Where(f => f.NewCasual > 0))
                    livesThere[change.SceneId] = (livesThere.TryGetValue(change.SceneId, out var n) ? n : 0) + change.NewCasual;
            }

            if (result.Guest != null && result.Fans.FirstOrDefault(f => f.SceneId == result.Guest.Scene) is SceneFanChange theirs && theirs.Newcomers > 0)
                result.Guest.Won = (int) Math.Round(theirs.NewCasual * Math.Min(1, result.Guest.Fans / theirs.Newcomers));

            // ---- 5a. word of mouth (T136) ----
            WordOfMouth.AfterGig(World, state, next, venue, crowd, result, (sc, g) => fanReaction.TryGetValue((sc, g), out var fr) ? fr.mean : (double?) null, bd);

            // ---- 5b. released songs: live play as exposure, sung back, first plays (S2) ----
            LivePlay(next, state, heard, newShare, bd, result);
            ReleasedSongMilestones(state, crowd, heard, bd, result);

            // ---- 6. buzz ----
            var buzzPart = bd.Add("Buzz", 0);
            double fullness = venue.Capacity <= 0 ? 0 : crowd.Attendance / (double) venue.Capacity;
            if (result.GatePassed)
            {
                double gain = t.Resolution.BuzzGain * fullness * Math.Max(0, result.Reaction);
                next.Buzz += gain;
                buzzPart.Add("gain", gain, "fullness " + Num(fullness) + " x reaction " + Num(result.Reaction));
            }

            // PACKED T97: a sell-out makes more noise, the promoter warms to the band, and the people turned away are keener next time.
            if (crowd.SoldOut)
            {
                if (result.GatePassed) next.Buzz += t.Atmosphere.SoldOutBuzz;
                next.VenueWith(venue.Id).SoldOuts++;
                buzzPart.Add("sold out", t.Atmosphere.SoldOutBuzz);
            }

            foreach (var sc in next.TurnedAway.Keys.ToList()) next.TurnedAway[sc] *= 1 - t.Atmosphere.TurnedAwayReturn; // the keen ones came tonight
            if (crowd.TurnedAway > 0)
            {
                var fanSegs = crowd.Segments.Where(x => x.SceneId != null).GroupBy(x => x.SceneId).ToDictionary(g => g.Key, g => (double) g.Sum(x => x.Count));
                double sum = fanSegs.Values.Sum();
                if (sum > 0)
                    foreach (var kv in fanSegs) next.TurnedAway[kv.Key] = (next.TurnedAway.TryGetValue(kv.Key, out var v) ? v : 0) + crowd.TurnedAway * kv.Value / sum;
            }

            if (result.BadGig)
            {
                next.Buzz -= t.Resolution.BadGigBuzz;
                buzzPart.Add("bad gig", -t.Resolution.BadGigBuzz);
            }

            next.Buzz = Math.Max(0, Math.Min(1, next.Buzz));
            result.BuzzAfter = next.Buzz;
            buzzPart.Value = result.BuzzAfter - result.BuzzBefore;

            // ---- 7. the venue, the booking, the history ----
            var rel = next.VenueWith(venue.Id);
            rel.LastPlayed = today;
            rel.TimesPlayed++;
            if (result.BadGig)
            {
                var until = today.AddDays(t.Resolution.BadGigVenueDays);
                if (!rel.WaryUntil.HasValue || until > rel.WaryUntil.Value) rel.WaryUntil = until;
            }

            booking = next.Bookings.First(b => b.Id == plan.BookingId);
            booking.Status = BookingStatus.Played;
            next.LastGigDate = today;
            next.SimulatedInARow = plan.Slots.Any(s => s.Mode == SlotMode.Play) ? 0 : next.SimulatedInARow + 1;
            next.FriendsGigs++;

            if (crowd.SoldOut && !next.FirstSellOutDone)
            {
                next.FirstSellOutDone = true;
                result.FirstSellOut = true;
            }

            var record = new GigRecord
            {
                Id = next.TakeId(),
                BookingId = booking.Id,
                VenueId = venue.Id,
                Date = today,
                Attendance = crowd.Attendance,
                Capacity = venue.Capacity,
                SoldOut = crowd.SoldOut,
                Fee = result.Fee,
                Costs = result.Costs,
                Merch = result.Merch,
                Reaction = result.Reaction,
                NewFans = result.Fans.Sum(f => f.NewCasual),
                CutShort = cutShort,
                FullCombo = !cutShort && result.Slots.Count > 0 && result.Slots.All(l => plan.Slots[l.Position - 1].Mode == SlotMode.Play
                    && l.Performance.Outcome == SlotOutcome.Performed && l.Performance.FullCombo),
                SongKeys = result.Slots.Select(s => s.SongKey).ToList(),
                Outcomes = outcomes,
                CrowdFlow = flow?.Counts.ToList(),
                SongReactions = result.Slots.Select(s => s.Reaction?.Reaction ?? -1).ToList(),
            };
            next.Gigs.Add(record);
            result.Record = record;
            if (result.Slots.Any(s => s.Reaction != null))
                MoveLiveStanding(next, venue, result.Reaction, crowd.Attendance / (double) Math.Max(1, venue.Capacity), crowd.SoldOut, booking.Festival != null);
            foreach (var e in next.Ledger.Where(e => e.Id >= firstEntry)) e.GigId = record.Id; // MONEY T128
            LogReleasedSongs(next, state, heard, result, record.Id, World);

            // ---- 7b. repeated bad gigs damage the live reputation (one bad gig never does) ----
            bool repNewlyDamaged = false;
            if (result.BadGig)
            {
                var window = next.Gigs.Skip(Math.Max(0, next.Gigs.Count - t.Resolution.RepWindowGigs)).ToList();
                int bad = window.Count(g => !g.CutShort && g.Reaction < t.Resolution.BadGig || g.CutShort);
                var livePart = bd.Add("Live reputation", bad, "bad or cut-short gigs in the last " + window.Count);
                if (bad >= t.Resolution.RepBadGigs)
                {
                    var until = today.AddDays(t.Resolution.RepDamageDays);
                    repNewlyDamaged = !(next.LiveRepDamagedUntil.HasValue && next.LiveRepDamagedUntil.Value > today);
                    if (!next.LiveRepDamagedUntil.HasValue || until > next.LiveRepDamagedUntil.Value) next.LiveRepDamagedUntil = until;
                    livePart.Add("damaged until", until.Day, until.ToString());
                }
            }

            result.LiveRepDamaged = next.LiveRepDamagedUntil.HasValue && next.LiveRepDamagedUntil.Value > today;

            // ---- 8. messages (words come from the Words module) ----
            var report = Words.GigReport(World, next, result);
            var extra = new List<string>();
            if (result.SungBackSong != null) extra.Add(LiveReleaseWords.SungBackLine(next, record.Id, result.SungBackSong));
            foreach (var key in result.CaughtOnDebuts) extra.Add(LiveReleaseWords.FirstPlayCaughtOnLine(next, record.Id, key));
            if (extra.Count > 0) report.Short = string.Join(" ", new[] { report.Short }.Concat(extra));
            Post(next, "gig", report.Headline, report.Short, record.Id);
            TourEnds(next);
            FestivalPlayed(next, booking, record);
            if (repNewlyDamaged)
            {
                var msg = Words.RepDamaged(World, next, record.Id);
                Post(next, "reputation", msg.Title, msg.Body, record.Id);
            }
            if (result.FirstSellOut)
            {
                var sellOut = Words.FirstSellOut(World, next, result);
                Post(next, "milestone", sellOut.Title, sellOut.Body, record.Id);
            }
            if (result.SungBackSong != null)
            {
                next.FirstSungBackDone = true;
                var sung = LiveReleaseWords.SungBack(next, record.Id, result.SungBackSong, venue.Name);
                Post(next, "milestone", sung.Title, sung.Body, record.Id, Reception.ReleasedRecording(state, result.SungBackSong)?.Id);
            }

            if (result.SingAlongStory != null)
            {
                var story = LiveReleaseWords.SingAlongStory(next, record.Id, result.SingAlongStory, venue.Name);
                Post(next, "milestone", story.Title, story.Body, record.Id, result.SingAlongStory.RecordingId);
            }

            // S4: gig-driven events (with events on).
            if (Tuning.Events.Enabled) EventEngine.AfterGig(this, next, record, bd.Add("events", 0));

            Achievements.Check(this, next, false); // T175
            bd.Value = result.Reaction;
            return new Outcome<GigResult>(next, result);
        }

        /// <summary>
        /// Live play of released songs (S2 "Live play"): locals who are new to a song, new to the band at this venue (the
        /// venue's repeat-crowd memory) and haven't heard the record, look it up afterwards, more the better it went down
        /// (none at a reaction of 0 or below). They become contacts in the recording's scene, counted next Monday by the
        /// weekly listening model, so returning to the same venues brings fewer and fewer new listeners.
        /// Only locals count:
        ///  - friends never do;
        ///  - the band's fans hear releases through the following share each Monday (pending contacts only reach the
        ///    public), and their attachment to the song already moves with the S1 song reputation when they hear it live;
        ///  - engaged listeners in the crowd get no extra bump in S2: a recording keeps no per-person attachment (it comes
        ///    from appeal), so there is nothing to raise without double-counting the fans' S1 attachment.
        /// </summary>
        private void LivePlay(CareerState next, CareerState before, List<GigSlotResult> heard, Dictionary<string, double> newShare, Breakdown bd, GigResult result)
        {
            var t = Tuning.LiveRelease;
            Breakdown part = null;
            foreach (var line in heard)
            {
                if (line.Performance.Outcome == SlotOutcome.Skipped) continue;
                var rec = Reception.ReleasedRecording(before, line.SongKey);
                if (rec == null) continue;
                var target = next.Recordings.First(r => r.Id == rec.Id);
                part = part ?? bd.Add("Live play (released songs)", 0, "locals new to the song who look it up; counted next Monday");
                var songPart = part.Add(line.SongKey, 0, "recording " + rec.Id);
                foreach (var sr in line.Reaction.Segments)
                {
                    var seg = sr.Segment;
                    if (!seg.IsStranger || seg.Count <= 0) continue;
                    double fresh = seg.Group != CrowdGroup.Local ? 1 : newShare.TryGetValue(seg.SceneId, out var ns) ? ns : 1;
                    double recognition = Reception.LocalRecognition(World, rec, seg.SceneId);
                    double newToIt = seg.Count * fresh * (1 - recognition);
                    double ramp = t.LookUpFullReaction <= 0 ? (sr.Total > 0 ? 1 : 0) : Math.Min(1, Math.Max(0, sr.Total) / t.LookUpFullReaction);
                    double contacts = newToIt * t.LookUpShare * ramp;
                    if (contacts > 0)
                    {
                        target.In(seg.SceneId).Pending += contacts;
                        // S3: some of them look up the EP or album the song is on as well.
                        foreach (var album in Listening.OutAlbums(next).Where(a => a.Tracks.Contains(rec.Id)))
                            album.Album.In(seg.SceneId).Pending += contacts * Tuning.Album.LiveSpill;
                    }
                    result.LivePlay.Add(new LivePlayContacts
                    {
                        SongKey = line.SongKey, RecordingId = rec.Id, SceneId = seg.SceneId, NewToIt = newToIt, Reaction = sr.Total, Contacts = contacts,
                    });
                    var p = songPart.Add(seg.SceneId, contacts, Num(newToIt) + " new to it at r " + Num(sr.Total));
                    p.Add("locals", seg.Count);
                    p.Add("new to the band here", fresh);
                    p.Add("recognition (heard the record)", recognition);
                    p.Add("look-up share", t.LookUpShare * ramp);
                    songPart.Value += contacts;
                }

                part.Value += songPart.Value;
            }
        }

        /// <summary>
        /// S2 gig moments for released songs, judged on the crowd as it came in (the state before the gig):
        ///  - sung back: the band's first gig where a released song goes down warm (words.reactionWarm) with a crowd of
        ///    whom at least liveRelease.sungBackKnownShare RECOGNIZE it (have heard it; friends left out). Recognition only:
        ///    neither popularity nor attachment decides who knows it;
        ///  - a released song that had caught on (current POPULARITY at least liveRelease.caughtOnPopularity) played live for
        ///    the first time.
        /// </summary>
        private void ReleasedSongMilestones(CareerState before, Crowd crowd, List<GigSlotResult> heard, Breakdown bd, GigResult result)
        {
            var t = Tuning.LiveRelease;
            bool sungBackDone = LiveReleaseWords.SungBackDone(before);
            Breakdown part = null;
            double best = double.NegativeInfinity;
            foreach (var line in heard)
            {
                if (line.Performance.Outcome == SlotOutcome.Skipped) continue;
                var rec = Reception.ReleasedRecording(before, line.SongKey);
                if (rec == null) continue;

                double people = 0, knowing = 0;
                foreach (var seg in crowd.Segments)
                {
                    if (seg.Group == CrowdGroup.Friends || seg.SceneId == null || seg.Count <= 0) continue;
                    people += seg.Count;
                    knowing += seg.Count * Reception.Recognition(World, before, seg, line.SongKey);
                }

                double share = people <= 0 ? 0 : knowing / people;
                double reaction = line.Reaction.Reaction;
                part = part ?? bd.Add("Released songs", 0);
                var p = part.Add(line.SongKey, share, "share of the crowd who know it; reaction " + Num(reaction) + ", popularity " + Num(rec.Popularity));
                if (share >= t.SungBackKnownShare && reaction >= Tuning.Words.ReactionWarm)
                {
                    result.SungBackSongs.Add(line.SongKey);
                    if (!sungBackDone && reaction > best)
                    {
                        best = reaction;
                        result.SungBackSong = line.SongKey;
                    }
                    else if (sungBackDone && result.SingAlongStory == null)
                    {
                        result.SingAlongStory = Remarkable(before, rec, line.SongKey);
                        if (result.SingAlongStory != null) p.Add("sung back: " + result.SingAlongStory.Kind, reaction);
                    }
                }

                bool firstLive = !before.Reputation.TryGetValue(line.SongKey, out var rep) || rep.TimesPlayedLive + rep.TimesSimulated == 0;
                if (firstLive && rec.Popularity >= t.CaughtOnPopularity)
                {
                    result.CaughtOnDebuts.Add(line.SongKey);
                    p.Add("first live play of a song that caught on", rec.Popularity);
                }
            }

            if (result.SungBackSong != null) part.Add("sung back", best, result.SungBackSong);
        }

        /// <summary>
        /// A first sing-along worth its own message (DECISIONS "Recording screens answers"): the song is sung back for the
        /// first time long after its release, or it is an overlooked track (never an A-side, never caught on). Null otherwise.
        /// </summary>
        private RemarkableSingAlong Remarkable(CareerState before, Recording rec, string songKey)
        {
            if (before.Reputation.TryGetValue(songKey, out var rep) && rep.TimesSungBack > 0) return null;
            var t = Tuning.LiveRelease;
            SingAlongKind? kind = null;
            if (rec.ReleasedOn.HasValue && before.Today.DaysSince(rec.ReleasedOn.Value) >= t.SungBackLateDays) kind = SingAlongKind.Late;
            else if (!before.Releases.Any(r => r.Kind == ReleaseKind.Single && r.ASide == rec.Id) && rec.PeakPopularity < t.CaughtOnPopularity)
                kind = SingAlongKind.Overlooked;
            return kind.HasValue ? new RemarkableSingAlong { SongKey = songKey, RecordingId = rec.Id, Kind = kind.Value } : null;
        }

        /// <summary>
        /// After the gig: each song's sung-back history (first date and gig, how often) and the chart moments of released
        /// songs (the first live play since release, the first sing-along).
        /// </summary>
        private static void LogReleasedSongs(CareerState next, CareerState before, List<GigSlotResult> heard, GigResult result, int gigId, World world)
        {
            foreach (var key in result.SungBackSongs)
            {
                var rep = next.ReputationOf(key);
                if (!rep.SungBackOn.HasValue)
                {
                    rep.SungBackOn = next.Today;
                    rep.SungBackGig = gigId;
                }

                rep.TimesSungBack++;
            }

            foreach (var line in heard)
            {
                if (line.Performance.Outcome == SlotOutcome.Skipped) continue;
                var released = Reception.ReleasedRecording(before, line.SongKey);
                if (released == null) continue;
                var rec = next.Recordings.First(r => r.Id == released.Id);
                if (rec.Moments.All(m => m.Kind != RecordingMomentKind.FirstLivePlay))
                    Listening.AddMoment(rec, next.Today, RecordingMomentKind.FirstLivePlay, null, gigId);
                if (result.SungBackSongs.Contains(line.SongKey))
                {
                    Heat.Add(rec, Heat.Live, world.Tuning.Release.HeatLive * Heat.Affinity(world, next, rec, Heat.Live)); // T176: a crowd singing it back sends people to the record
                    if (rec.Moments.All(m => m.Kind != RecordingMomentKind.SungBack))
                        Listening.AddMoment(rec, next.Today, RecordingMomentKind.SungBack, null, gigId);
                }
            }
        }

        /// <summary>Song length in minutes; 4 when the library doesn't know it.</summary>
        /// <summary>
        /// How many songs of a set this long must be played for real: resolution.manualShare of it, rounded up, at least one,
        /// never more than the set. The setlist screen and the gig both use this, so they agree. Songs that can't be
        /// simulated yet count towards it.
        /// </summary>
        public static int ManualSlotsNeeded(Tuning tuning, int songs)
        {
            if (songs <= 0) return 0;
            int need = (int) Math.Ceiling(songs * tuning.Resolution.ManualShare - 1e-9);
            return Math.Min(songs, Math.Max(1, need));
        }

        /// <summary>
        /// How many songs of this set must be played for real tonight: the usual share, or none when the band has earned a
        /// whole-gig simulation (FullSimulation), or just one when it has but already simulated MaxInARow gigs in a row.
        /// </summary>
        public static int ManualSlotsNeeded(Tuning tuning, CareerState state, IEnumerable<string> songKeys, bool releaseShow)
        {
            var set = songKeys?.ToList() ?? new List<string>();
            int needed = ManualSlotsNeeded(tuning, state, set);
            // A release show can't be simulated: some of it is played, however well the band knows the songs.
            return releaseShow ? Math.Max(needed, Math.Min(ReleaseShowPlayed, set.Count)) : needed;
        }

        public static int ManualSlotsNeeded(Tuning tuning, CareerState state, IEnumerable<string> songKeys)
        {
            var keys = songKeys?.ToList() ?? new List<string>();
            int usual = ManualSlotsNeeded(tuning, keys.Count);
            if (keys.Count == 0) return 0;
            var check = FullSimulation.Check(tuning, state, keys);
            // A set that is simulable bar a few new songs: only those songs are played, not a share of the whole set.
            if (!check.Earned) return check.GigsOk && check.InARowOk && check.SetReady > 0 && check.SetSongs > check.SetReady ? Math.Min(usual, check.SetSongs - check.SetReady) : usual;
            return check.InARowOk ? 0 : Math.Min(1, usual);
        }

        internal static double SongMinutes(RepertoireEntry entry) => entry.Song.LengthSeconds > 0 ? entry.Song.Minutes : 4.0;

        /// <summary>
        /// V4: what the order of a played gig's set did (SetOrder.cs), from its slots and crowd. Pure; the gig and its report
        /// both read it, so they agree. <paramref name="state"/> only needs the band's repertoire (before or after the gig).
        /// </summary>
        public SetOrderResult SetOrderOf(CareerState state, GigResult r) => SetOrder.Of(World, state, r);

        private void UpdateReputation(CareerState next, CareerState before, Crowd crowd, GigSlotResult line, Breakdown part)
        {
            var t = Tuning.Resolution;
            if (!next.Reputation.TryGetValue(line.SongKey, out var rep)) next.Reputation[line.SongKey] = rep = new SongReputation();
            bool first = rep.TimesPlayedLive + rep.TimesSimulated == 0;
            if (line.Mode == SlotMode.Sim) rep.TimesSimulated++;
            else rep.TimesPlayedLive++;
            double reaction = line.Reaction.Reaction;
            rep.BestReaction = first ? reaction : Math.Max(rep.BestReaction, reaction);
            rep.LastReaction = reaction;
            rep.PeakCrowd = Math.Max(rep.PeakCrowd, crowd.Attendance);

            var songPart = part.Add(line.SongKey, reaction);
            foreach (var group in line.Reaction.Segments.Where(s => s.Segment.IsFan).GroupBy(s => s.Segment.SceneId).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                string sceneId = group.Key;
                int fansThere = group.Sum(s => s.Segment.Count);
                int fans = before.FansIn(sceneId).Total;
                if (fansThere <= 0 || fans <= 0) continue;
                double baseMean = group.Sum(s => s.Base * s.Segment.Count) / fansThere;
                var mem = Memory(next, line.SongKey, sceneId);
                double recognition = Math.Min(1, mem.Known / fans);
                double exposure = Math.Min(1, fansThere / (double) fans);
                mem.Known = Math.Min(fans, mem.Known + fansThere * (1 - recognition));
                double from = mem.Attachment;
                mem.Attachment = Math.Max(-1, Math.Min(1, mem.Attachment + t.AttachRate * exposure * (baseMean - mem.Attachment)));
                mem.Evidence++;
                var p = songPart.Add(sceneId, mem.Attachment, "attachment " + Num(from) + " -> " + Num(mem.Attachment));
                p.Add("fans there", fansThere);
                p.Add("exposure", exposure);
                p.Add("fan base reaction", baseMean);
                p.Add("known", mem.Known);
            }
        }

        private static SceneSongMemory Memory(CareerState state, string songKey, string sceneId)
        {
            if (!state.Reputation.TryGetValue(songKey, out var rep)) state.Reputation[songKey] = rep = new SongReputation();
            if (!rep.Scenes.TryGetValue(sceneId, out var mem)) rep.Scenes[sceneId] = mem = new SceneSongMemory();
            return mem;
        }

        /// <summary>Per (scene, group): the minutes-weighted mean reaction over the songs it heard, and its best song.</summary>
        private static Dictionary<(string, CrowdGroup), (double mean, double peak)> SceneReactions(List<GigSlotResult> heard)
        {
            var sum = new Dictionary<(string, CrowdGroup), (double total, double weight, double peak)>();
            foreach (var line in heard)
            {
                bool played = line.Performance.Outcome != SlotOutcome.Skipped;
                foreach (var seg in line.Reaction.Segments)
                {
                    if (seg.Segment.SceneId == null || seg.Segment.Count <= 0) continue;
                    var k = (seg.Segment.SceneId, seg.Segment.Group);
                    var acc = sum.TryGetValue(k, out var a) ? a : (0, 0, double.NegativeInfinity);
                    double peak = played ? Math.Max(acc.Item3, seg.Total) : acc.Item3;
                    sum[k] = (acc.Item1 + seg.Total * line.Reaction.Minutes, acc.Item2 + line.Reaction.Minutes, peak);
                }
            }

            return sum.Where(kv => kv.Value.weight > 0).ToDictionary(kv => kv.Key,
                kv => (kv.Value.total / kv.Value.weight, double.IsNegativeInfinity(kv.Value.peak) ? kv.Value.total / kv.Value.weight : kv.Value.peak));
        }

        /// <summary>
        /// The reaction that converts people: the night as a whole plus a standout effect, so one extraordinary
        /// song can be why someone follows the band (mean + standout × (best − mean)).
        /// </summary>
        /// <summary>
        /// FANS T88, how meaningful tonight was for a scene's fans (0..1): floor + (1 - floor) x the share of the set that is new
        /// to them (not in the last few gigs) or beloved by them (attachment at least meaningBeloved), times repeatDecay for
        /// each of the latest gigs that played nearly the same set. Signature songs keep counting; grinding one set wears off.
        /// </summary>
        private double Meaning(CareerState s, List<string> set, string sceneId)
        {
            var t = World.Tuning.Resolution;
            if (set.Count == 0) return t.MeaningFloor;
            var recent = s.Gigs.Where(g => g.SongKeys != null && g.SongKeys.Count > 0).Reverse().Take(t.MeaningRecentGigs).Select(g => new HashSet<string>(g.SongKeys)).ToList();
            if (recent.Count == 0) return 1;
            int counts = set.Count(k =>
                !recent.Any(r => r.Contains(k))
                || (s.Reputation.TryGetValue(k, out var rep) && rep.Scenes.TryGetValue(sceneId, out var mem) && mem.Attachment >= t.MeaningBeloved));
            double meaning = t.MeaningFloor + (1 - t.MeaningFloor) * counts / set.Count;
            var mine = new HashSet<string>(set);
            foreach (var r in recent)
            {
                double overlap = mine.Intersect(r).Count() / (double) Math.Max(mine.Count, r.Count);
                if (overlap < t.MeaningSameSet) break;
                meaning *= t.MeaningRepeatDecay;
            }

            return Math.Max(0, Math.Min(1, meaning));
        }

        private static double? ConversionReaction(Dictionary<(string, CrowdGroup), (double mean, double peak)> r, string scene, CrowdGroup group, double standout)
        {
            if (!r.TryGetValue((scene, group), out var v)) return null;
            return v.mean + standout * Math.Max(0, v.peak - v.mean);
        }


        /// <summary>Whole people from an expected number: the fraction becomes a seeded chance.</summary>
        private static int Whole(double expected, ref Rng rng)
        {
            if (expected <= 0) return 0;
            int n = (int) Math.Floor(expected);
            return n + (rng.Chance(expected - n) ? 1 : 0);
        }

        private static string Num(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
