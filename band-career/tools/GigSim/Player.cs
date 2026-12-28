using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    sealed class Slot
    {
        public string Key;
        public SlotMode Mode = SlotMode.Play;
        public double Pct = 0.93;
        public bool Skip;
    }

    /// <summary>What the band does on the night: the slots, and whether the player quits after some manual slots.</summary>
    sealed class GigScript
    {
        public List<Slot> Slots = new List<Slot>();
        public bool CutShort;
        /// <summary>When set, only this many manual results exist (the player quit after them).</summary>
        public int? ManualLimit;
    }

    delegate GigScript SetFn(Player p, VenueDef v);
    delegate List<string> VenueFn(Player p);

    sealed class GigLine
    {
        public GameDate Date;
        public string VenueId;
        public int Tier, Attendance, Capacity, Fee, Costs, Funds;
        public bool SoldOut, Cancelled, Bad;
        public double Reaction, Buzz;
        public int FansTotal;
        /// <summary>Diagnostics (12-16): expected demand at the same venue a week later.</summary>
        public int NextForecast;
        public Dictionary<string, (int dev, int cas)> Fans;
        public double NewFans;
        public GigResult Result;
        public int Net => Fee - Costs;
    }

    /// <summary>A band driven like a player would: rehearse, book, Continue, play. All through the public Career commands.</summary>
    sealed class Player
    {
        public readonly Rig R;
        public CareerState S;
        public readonly ulong Seed;
        public readonly List<GigLine> Log = new List<GigLine>();
        public int GapDays = 7;
        /// <summary>RoadSim personalities (T169): this band's booking style and gig pattern; null = the command's own.</summary>
        public string BookingStyle, GigPattern;
        public int Ahead = 3;
        /// <summary>
        /// T143: "auto" = self-promoted unless the night could cost more than half the money available (or more than there is),
        /// then promoter-backed; "never" = the old way (a hall the band can't cover is refused); "always" = promoter-backed
        /// wherever there is one. Set for every player by --promoter.
        /// </summary>
        public static string DefPromoterMode = "auto";
        public string PromoterMode = DefPromoterMode;
        /// <summary>T145: share of the money available spent on promoting each show above a pub (--showpromo 0.1).</summary>
        public static double DefShowPromo = 0;
        public double ShowPromo = DefShowPromo;
        /// <summary>T133: the largest share of its money a band puts into a professional session (0 = never books one).</summary>
        public static double DefProShare = 0;
        public double ProShare = DefProShare;
        /// <summary>T131: the share of its money a band puts behind each record, through the channels. Negative = the old fixed campaigns.</summary>
        public static double DefRecordPromo = -1;
        public double RecordPromo = DefRecordPromo;
        /// <summary>sensible = spread by budget; or everything into local, press, radio or national.</summary>
        public static string DefChannel = "sensible";
        public string Channel = DefChannel;
        /// <summary>T169: the most a band puts behind a single, per fan it has (album x3); 0 = no ceiling.</summary>
        public double PromoPerFan;
        public int RecordPromoSpent;
        /// <summary>T133: songs the player has actually played: rehearsals, gig slots played for real, studio takes.</summary>
        public int SongsPlayed;
        readonly Dictionary<string, int> _byTag = new Dictionary<string, int>();
        public int ByTag(string tag) => _byTag.TryGetValue(tag, out var n) ? n : 0;
        /// <summary>
        /// T133: a strategic spender, using only what a player can see: how the song went down at their own gigs against their other
        /// songs, how their earlier records did and whether this one is like the ones that did well, and whether a record already out
        /// is growing. Never the song's hidden appeal. Catchy songs go national, the rest to the specialist press; shows get the money
        /// when it's the biggest place yet or a record is fresh.
        /// </summary>
        public static bool DefSmart;
        public bool Smart = DefSmart;
        readonly Dictionary<string, (double sum, int n)> _seen = new Dictionary<string, (double, int)>();
        readonly HashSet<int> _pushed = new HashSet<int>();

        /// <summary>How promising a record looks from the outside, about -2..2; 0 = like any other, or nothing to go on yet.</summary>
        double Promise(IEnumerable<string> keys)
        {
            var known = _seen.Where(x => x.Value.n >= 2).ToDictionary(x => x.Key, x => x.Value.sum / x.Value.n);
            double mean = known.Count == 0 ? 0 : known.Values.Average();
            double sd = known.Count < 5 ? 1 : Math.Sqrt(known.Values.Average(v => (v - mean) * (v - mean))) + 1e-6;
            // Earlier songs that came out on their own or got heard: their best week, against the band's usual best week.
            var past = S.Recordings.Where(r => r.WeeklyListens.Count >= 4).Select(r => (r.SongKey, best: Math.Log(1 + r.WeeklyListens.Max()))).ToList();
            double usual = past.Count == 0 ? 0 : past.Average(x => x.best);
            var scores = new List<double>();
            foreach (var key in keys)
            {
                double live = known.TryGetValue(key, out var v) ? Math.Max(-2, Math.Min(2, (v - mean) / sd)) : 0;
                double like = 0, w = 0;
                var me = C.Profile(S, key);
                foreach (var (other, best) in past)
                {
                    var o = C.Profile(S, other);
                    double near = Math.Exp(-me.Values.Keys.Sum(a => (me[a] - o[a]) * (me[a] - o[a])) / me.Values.Count / 4);
                    like += near * (best - usual);
                    w += near;
                }

                scores.Add(0.6 * live + 0.6 * Math.Max(-2, Math.Min(2, w > 0.3 ? like / w : 0)));
            }

            return scores.Average();
        }

        /// <summary>Recent momentum: a song out for two to nine weeks that's still growing gets one more push.</summary>
        public void PushWhatGrows()
        {
            if (!Smart) return;
            foreach (var r in S.Recordings.Where(r => r.ReleasedOn.HasValue && S.Today.Day - r.ReleasedOn.Value.Day is >= 14 and <= 63 && r.WeeklyListens.Count >= 2 && !_pushed.Contains(r.Id)).ToList())
            {
                int n = r.WeeklyListens.Count;
                if (r.WeeklyListens[n - 1] < 500 || r.WeeklyListens[n - 1] < 1.15 * r.WeeklyListens[n - 2]) continue;
                _pushed.Add(r.Id);
                Spend(r.Id, false, RecordPromo * 1.5, new[] { r.SongKey });
            }
        }

        double ShowShare(VenueDef v)
        {
            if (!Smart) return ShowPromo;
            bool step = v.Capacity > S.Gigs.Select(g => g.Capacity).DefaultIfEmpty(0).Max();
            bool fresh = S.Releases.Any(r => r.Kind != ReleaseKind.Single && S.Today.Day - r.Date.Day is >= -14 and <= 56);
            return ShowPromo * (step || fresh ? 2.5 : 0.3);
        }

        /// <summary>T131: promotes a song or (album true) a whole record with RecordPromo of what the band has.</summary>
        public void PromoteRecord(int id, bool album)
        {
            var keys = album ? S.Releases.First(r => r.Id == id).Tracks.Select(x => S.Recordings.First(r => r.Id == x).SongKey).ToList() : new List<string> { S.Recordings.First(r => r.Id == id).SongKey };
            double share = RecordPromo;
            if (Smart)
            {
                double promise = Promise(keys);
                share *= promise > 0.4 ? 3 : promise > -0.3 ? 1 : 0.25;
            }

            Spend(id, album, share, keys);
        }

        void Spend(int id, bool album, double share, IList<string> keys)
        {
            string channel = !Smart ? Channel : keys.Average(k => C.Profile(S, k)["catchiness"]) >= 7 ? "broad" : "specialist";
            int pounds = (int) (Math.Min(0.6, share) * Math.Max(0, Money.Available(S)));
            // T169 (Yaniv 12-21): a band budgets by the size of the opportunity, not by how much it has: at most PromoPerFan
            // pounds per fan it has (three times that for an album). 0 = no ceiling (the old way, other commands).
            if (PromoPerFan > 0)
            {
                double fans = S.Fans.Values.Sum(f => f.Total) + S.FansAway.Values.Sum(d => d.Values.Sum());
                pounds = (int) Math.Min(pounds, PromoPerFan * (album ? 3 : 1) * Math.Max(100, fans));
            }

            SpendPounds(id, album, pounds, channel);
        }

        /// <summary>Puts this many pounds behind a record, spread over the channels.</summary>
        public void SpendPounds(int id, bool album, int budget, string channel = "sensible")
        {
            if (budget < 20) return;
            // A small budget goes on posters and the local radio; a big one mostly on people who've never been near the band.
            var mix = channel == "specialist" && budget >= 300 ? new[] { 0.15, 0.7, 0.15, 0 } : channel == "broad" && budget >= 300 ? new[] { 0.1, 0.15, 0.15, 0.6 } : channel == "local" ? new[] { 1.0, 0, 0, 0 } : channel == "press" ? new[] { 0, 1.0, 0, 0 } : channel == "radio" ? new[] { 0, 0, 1.0, 0 } : channel == "national" ? new[] { 0, 0, 0, 1.0 }
                : budget < 300 ? new[] { 0.5, 0.2, 0.3, 0 } : budget < 3000 ? new[] { 0.25, 0.3, 0.2, 0.25 } : new[] { 0.1, 0.3, 0.15, 0.45 };
            if (channel == "noradio") mix = new[] { mix[0] / (1 - mix[2]), mix[1] / (1 - mix[2]), 0, mix[3] / (1 - mix[2]) };
            if (album && mix[2] > 0) mix = mix[2] >= 1 ? new[] { 0.0, 0, 0, 0 } : new[] { mix[0] / (1 - mix[2]), mix[1] / (1 - mix[2]), 0, mix[3] / (1 - mix[2]) };
            var kinds = new[] { PromotionKind.Local, PromotionKind.Press, PromotionKind.Radio, PromotionKind.National };
            for (int i = 0; i < 4; i++)
            {
                int pounds = (int) (budget * mix[i]);
                if (pounds < 5) continue;
                // T174: big press and national pushes go multinational when the band is set to; campaigns can run for months.
                bool abroad = AbroadFrom > 0 && budget >= AbroadFrom && (kinds[i] == PromotionKind.Press || kinds[i] == PromotionKind.National);
                int weeks = kinds[i] == PromotionKind.Radio ? 0 : CampaignWeeks;
                S = album ? C.PromoteAlbum(S, id, kinds[i], pounds, weeks, abroad).State : C.Promote(S, id, kinds[i], pounds, weeks, abroad).State;
                RecordPromoSpent += pounds;
            }
        }
        public int PromoSpent;
        public int PromoterGigs, SelfGigs;
        /// <summary>T174: the weeks a record campaign is bought for (0 = one burst that fades), and the budget from which press and national go multinational (0 = never).</summary>
        public int CampaignWeeks;
        public int AbroadFrom;

        /// <summary>
        /// T130: the best studio the band can pay for (basic, else home) with this much kept for promotion, as a level per song;
        /// null = it can't even record at home yet, so it saves up.
        /// </summary>
        public Dictionary<string, StudioLevel> StudioFor(IEnumerable<string> keys, int keep = 0)
        {
            var ks = keys.ToList();
            foreach (var level in new[] { StudioLevel.Professional, StudioLevel.Basic, StudioLevel.Home })
            {
                var levels = Career.AllAt(ks, level);
                if (level == StudioLevel.Professional && Money.Available(S) * ProShare < C.SessionCost(S, ks, levels)) continue;
                if (Money.Available(S) >= C.SessionCost(S, ks, levels) + keep) return levels;
            }

            return null;
        }

        Career C => R.Career;

        public Player(Rig rig, ulong seed, IEnumerable<LibrarySong> songs)
        {
            R = rig;
            Seed = seed;
            S = rig.Career.CreateBand("Test Band", seed, new GameDate(0), songs);
        }

        public int Fans => S.Fans.Values.Sum(f => f.Total);

        /// <summary>song -> how much better it goes down than its fit promised (in fit points), averaged over the nights it was played.</summary>
        readonly Dictionary<string, (double sum, int n)> _learned = new Dictionary<string, (double, int)>();

        public double Learned(string key) => _learned.TryGetValue(key, out var x) ? x.sum / (x.n + 0.5) : 0;

        void Learn(GigResult r, VenueDef v)
        {
            var played = r.Slots.Where(x => x.Reaction != null).ToList();
            foreach (var s in played)
            {
                _seen.TryGetValue(s.SongKey, out var y);
                _seen[s.SongKey] = (y.sum + s.Reaction.Reaction, y.n + 1);
                _learned.TryGetValue(s.SongKey, out var x);
                _learned[s.SongKey] = (x.sum + s.Reaction.Reaction / 0.5 - R.VenueFit(s.SongKey, v), x.n + 1);
            }
        }

        // ---- results as the game would report them ----
        public RawSlotResult Raw(string key, double pct, string tag, int n = 0, bool skip = false)
        {
            if (skip) return new RawSlotResult { SongKey = key, Skipped = true };
            SongsPlayed++;
            _byTag[tag] = ByTag(tag) + 1;
            var rng = Rng.For(Seed, "gigsim", tag, S.Today.Day, key, n);
            double p = Math.Min(1, Math.Max(0, pct + rng.Signed(0.02)));
            return new RawSlotResult { SongKey = key, BestHumanPercent = p, BestHumanFullCombo = pct >= 0.999 };
        }

        public void Rehearse(IEnumerable<string> keys, double pct, int rounds)
        {
            var list = new List<RawSlotResult>();
            var ks = keys.ToList();
            for (int r = 0; r < rounds; r++) foreach (var k in ks) list.Add(Raw(k, pct, "rehearse", r));
            S = C.RecordRehearsal(S, list).State;
        }

        /// <summary>Rehearses everything until every listed song is mastered (free, no game time).</summary>
        public void RehearseToMastery(IEnumerable<string> keys, double pct)
        {
            var ks = keys.ToList();
            for (int round = 0; round < 20; round++)
            {
                var todo = ks.Where(k => !RepertoireRules.IsMastered(S.Repertoire[k], R.World.Tuning)).ToList();
                if (todo.Count == 0) return;
                Rehearse(todo, pct, 1);
            }
        }

        // ---- booking ----
        /// <summary>
        /// The day of the band's last committed gig at home: tours, support slots, festivals and away dates are left out
        /// (RoadSim 12-21: counting a tour booked months ahead pushed every home gig past it, so a touring band never played home).
        /// </summary>
        public int LastCommittedDay()
        {
            int d = S.Today.Day;
            if (S.LastGigDate.HasValue) d = Math.Max(d, S.LastGigDate.Value.Day);
            foreach (var b in S.Bookings.Where(b => b.Status == BookingStatus.Booked && !IsRoad(b))) d = Math.Max(d, b.Date.Day);
            return d;
        }

        /// <summary>A booking on the road: on a tour, a support slot, a festival or away from home.</summary>
        public bool IsRoad(Booking b) => b.TourId.HasValue || b.Supporting != null || b.Festival != null || R.World.IsAway(R.World.City.Find(b.VenueId));

        /// <summary>The band is away (on a tour) or already playing that day.</summary>
        public bool Busy(GameDate d) => S.Tours.Any(t => t.Covers(d)) || S.Bookings.Any(b => b.Status == BookingStatus.Booked && b.Date == d);

        public IEnumerable<Booking> Pending => S.Bookings.Where(b => b.Status == BookingStatus.Booked).OrderBy(b => b.Date.Day);

        /// <summary>Home bookings still to play: what the band keeps Ahead of.</summary>
        public IEnumerable<Booking> PendingHome => Pending.Where(b => !IsRoad(b));

        public int LastAtDay(string venueId)
        {
            int d = int.MinValue;
            if (S.Venues.TryGetValue(venueId, out var rel) && rel.LastPlayed.HasValue) d = rel.LastPlayed.Value.Day;
            foreach (var b in Pending.Where(b => b.VenueId == venueId)) d = Math.Max(d, b.Date.Day);
            return d;
        }

        /// <summary>Asks one venue for its first free date on or after the target. Keeps the new state only when accepted.</summary>
        public BookingAnswer TryBook(string venueId, int targetDay)
        {
            var dates = C.BookingDates(S, venueId);
            if (dates.Count == 0) return null;
            // The date nearest the target, never earlier (a player keeps a steady cadence); none in the window = ask later.
            var later = dates.Where(d => d.Day >= targetDay && !Busy(d)).ToList();
            if (later.Count == 0) return null;
            var est = C.EstimateGig(S, venueId, later[0]);
            int available = Money.Available(S);
            bool backed = est.Promoter != null && (PromoterMode == "always" || (PromoterMode == "auto" && est.MaxLoss > available / 2));
            var o = C.RequestBooking(S, venueId, later[0], backed);
            if (o.Value.Accepted)
            {
                S = o.State;
                if (backed) PromoterGigs++;
                else if (est.Promoter != null) SelfGigs++;
                int promo = C.World.City.Venue(venueId).Tier < 2 ? 0 : (int) (ShowShare(C.World.City.Venue(venueId)) * Math.Max(0, Money.Available(S)));
                if (promo >= 10)
                {
                    S = C.PromoteShow(S, o.Value.Booking.Id, promo);
                    PromoSpent += promo;
                }
            }

            return o.Value;
        }

        /// <summary>Tries the candidates in order and books the first that accepts.</summary>
        public Booking BookFirst(IEnumerable<string> venues)
        {
            // The gap is between gigs (never from today, or a gap longer than a small room's booking window never books at all).
            int last = Pending.Select(b => b.Date.Day).Concat(new[] { S.LastGigDate?.Day ?? S.Today.Day + 7 - GapDays }).Max();
            int target = Math.Max(S.Today.Day + 1, last + GapDays);
            foreach (var v in venues)
            {
                var a = TryBook(v, target);
                if (a != null && a.Accepted) return a.Booking;
            }

            return null;
        }

        /// <summary>Puts a booking on the books for today + days, bypassing acceptance (tool setups only).</summary>
        public Booking Force(string venueId, int day)
        {
            S.Today = new GameDate(day);
            var b = new Booking { Id = S.TakeId(), VenueId = venueId, Date = S.Today, BookedOn = S.Today, Status = BookingStatus.Booked };
            S.Bookings.Add(b);
            return b;
        }

        /// <summary>Called after every Continue with the new state and what happened (CareerSim's album diagnostics). Null: nothing extra.</summary>
        public Action<CareerState, ContinueResult> OnContinue;

        /// <summary>One Continue, through OnContinue when set.</summary>
        public CareerState Step()
        {
            var o = C.Continue(S);
            OnContinue?.Invoke(o.State, o.Value);
            return AfterStep == null ? o.State : AfterStep(this, o.State);
        }

        /// <summary>Called after every Continue with the new state; returns the state to go on with (the road: offers, tours). Null: nothing.</summary>
        public Func<Player, CareerState, CareerState> AfterStep;

        public void ContinueToGig()
        {
            if (!Pending.Any()) throw new InvalidOperationException("no booking to continue to");
            // Stop if the booking goes away on the way (a road offer or tour took its place): the caller books again.
            for (int i = 0; i < 400 && C.GigToday(S) == null && Pending.Any(); i++) S = Step();
        }

        // ---- playing ----
        public GigResult PlayToday(SetFn set)
        {
            var b = C.GigToday(S) ?? throw new InvalidOperationException("no gig today");
            var venue = R.World.City.Venue(b.VenueId);
            var script = set(this, venue);
            var plan = new GigPlan { BookingId = b.Id };
            foreach (var s in script.Slots) plan.Slots.Add(new SlotPlan { SongKey = s.Key, Mode = s.Mode });
            var manual = new List<RawSlotResult>();
            foreach (var s in script.Slots.Where(s => s.Mode == SlotMode.Play))
            {
                if (script.ManualLimit.HasValue && manual.Count >= script.ManualLimit.Value) break;
                manual.Add(Raw(s.Key, s.Pct, "gig", manual.Count, s.Skip));
            }

            int before = Fans;
            var o = C.PlayGig(S, plan, manual, script.CutShort);
            S = o.State;
            var r = o.Value;
            Learn(r, venue);
            var line = new GigLine
            {
                Date = r.Record.Date, VenueId = venue.Id, Tier = venue.Tier, Attendance = r.Record.Attendance, Capacity = venue.Capacity,
                SoldOut = r.Record.SoldOut, Fee = r.Fee, Costs = r.Costs, Funds = S.Funds, Reaction = r.Reaction, Buzz = S.Buzz, Bad = r.BadGig,
                FansTotal = Fans, NewFans = Fans - before, Result = r,
                NextForecast = Attendance.Compute(R.World, S, venue, S.Today.AddDays(7), true).Demand,
                Fans = S.Fans.Where(f => f.Value.Total > 0).ToDictionary(f => f.Key, f => (f.Value.Devoted, f.Value.Casual)),
            };
            Log.Add(line);
            return r;
        }

        /// <summary>Late cancel on the gig day, as a player who doesn't like tonight's forecast would.</summary>
        public void CancelToday()
        {
            var b = C.GigToday(S);
            S = C.CancelBooking(S, b.Id).State;
            Log.Add(new GigLine { Date = S.Today, VenueId = b.VenueId, Cancelled = true, Funds = S.Funds, Buzz = S.Buzz, FansTotal = Fans, Fans = new Dictionary<string, (int, int)>() });
        }

        /// <summary>Plays gigs one after another: tops up the bookings, continues to the next gig, plays it.</summary>
        public void Run(int gigs, VenueFn venues, SetFn set, int? untilDay = null, Func<Player, bool> book = null, Func<Player, VenueDef, bool> lateCancel = null)
        {
            int played() => Log.Count(l => !l.Cancelled);
            int guard = 0;
            while (played() < gigs && guard++ < 4000)
            {
                int tries = 0;
                while (PendingHome.Count() < Ahead && tries++ < 2)
                {
                    bool ok = book != null ? book(this) : BookFirst(venues(this)) != null;
                    if (!ok) break;
                }

                var next = Pending.FirstOrDefault();
                if (next == null)
                {
                    if (untilDay.HasValue && S.Today.Day >= untilDay.Value) break;
                    S = Step(); // nobody will have us right now: let a week pass
                    if (S.Today.Day > 3000) throw new InvalidOperationException("career stuck");
                    continue;
                }

                if (untilDay.HasValue && next.Date.Day > untilDay.Value) break;
                ContinueToGig();
                if (C.GigToday(S) == null) continue; // the booking went away meanwhile (RoadSim 12-21)
                if (lateCancel != null && lateCancel(this, R.World.City.Venue(C.GigToday(S).VenueId))) { CancelToday(); continue; }
                PlayToday(set);
            }
        }
    }

    // ---- sets: which songs fill the slot ----
    sealed class SetOpts
    {
        public double Pct = 0.93;
        /// <summary>Simulate every eligible song (except OnlyManual).</summary>
        public bool Sim;
        public string OnlyManual;
        public double Fill = 1.0;
        /// <summary>The songs to choose from (default: the whole repertoire).</summary>
        public IList<string> Pool;
        /// <summary>Keep the pool's own order instead of ranking by the venue's taste.</summary>
        public bool KeepOrder;
        /// <summary>Played first, always.</summary>
        public string Always;
        /// <summary>12-15: learn from the nights so far: songs that went down better than their fit promised move up, flops move down.</summary>
        public bool Learn;
    }

    static class Sets
    {
        public static SetFn Best(SetOpts o) => (p, v) => Script(p, v, o);

        public static GigScript Script(Player p, VenueDef v, SetOpts o)
        {
            var pool = (o.Pool ?? p.S.Repertoire.Keys.ToList()).Where(k => k != o.Always).ToList();
            if (!o.KeepOrder) pool = pool.OrderByDescending(k => p.R.VenueFit(k, v) + (o.Learn ? p.Learned(k) : 0)).ThenBy(k => k, StringComparer.Ordinal).ToList();
            if (o.Always != null) pool.Insert(0, o.Always);
            double target = p.R.Career.SlotMinutes(p.S, v, p.S.Today) * o.Fill;
            double minutes = 0;
            var script = new GigScript();
            foreach (var key in pool)
            {
                if (minutes >= target) break;
                var entry = p.S.Repertoire[key];
                bool sim = o.Sim && key != o.OnlyManual && RepertoireRules.IsEligible(entry, p.R.World.Tuning);
                script.Slots.Add(new Slot { Key = key, Mode = sim ? SlotMode.Sim : SlotMode.Play, Pct = o.Pct });
                minutes += Career_SongMinutes(entry);
            }

            // The game's rule: a quarter of the set played for real, rounded up, at least one (Career.ManualSlotsNeeded).
            int need = Career.ManualSlotsNeeded(p.R.World.Tuning, script.Slots.Count);
            // Convert from the end of the set, so a scenario's chosen simulated song (usually first) stays simulated.
            foreach (var slot in Enumerable.Reverse(script.Slots).ToList())
            {
                if (script.Slots.Count(x => x.Mode == SlotMode.Play) >= need) break;
                slot.Mode = SlotMode.Play;
            }

            return script;
        }

        static double Career_SongMinutes(RepertoireEntry e) => e.Song.LengthSeconds > 0 ? e.Song.Minutes : 4.0;
    }

    // ---- venue choosers ----
    static class Venues
    {
        public static VenueFn Fixed(string id) => p => new List<string> { id };

        /// <summary>Always the one among these that was played (or is booked) longest ago.</summary>
        public static VenueFn Rotate(params string[] ids) => p => ids.OrderBy(i => p.LastAtDay(i)).ThenBy(i => i, StringComparer.Ordinal).ToList();

        /// <summary>
        /// The biggest venues first. gated = only up to one tier above the best tier that has sold out (a cautious player);
        /// not gated = the best venue that accepts (what the game lets you do). Within a tier: the venue that fits the band's identity best, and not one it played lately.
        /// </summary>
        /// <summary>
        /// 12-16 booking styles (ChatGPT's diagnostic): conservative = the biggest room it expects to sell out; balanced = the
        /// biggest it expects about three-quarters full; ambitious = the biggest that accepts (Climb(false), what CareerSim did
        /// until now). The first two fall back to the smallest rooms when nothing is expected to fill. Within a size, the room
        /// whose crowd fits the band best, as Climb.
        /// </summary>
        public static VenueFn Style(string style)
        {
            if (style == "conservative") return Draw(1.0);
            if (style == "balanced") return Draw(0.75);
            return Climb(false);
        }

        static VenueFn Draw(double fill) => p =>
        {
            var order = Climb(false)(p);
            var date = new GameDate(Math.Max(p.S.Today.Day + 1, p.LastCommittedDay() + p.GapDays));
            var fits = new List<string>();
            foreach (var id in order)
            {
                var v = p.R.World.City.Venue(id);
                if (Attendance.Compute(p.R.World, p.S, v, date, true).Demand >= fill * v.Capacity) fits.Add(id);
            }

            // Nothing it expects to fill: the smallest size of room, and there the ones that suit the band and it hasn't just played
            // (Climb's order). Until 12-15 this took the smallest capacity, so an indie band kept playing a folk cafe.
            var rest = order.Where(id => !fits.Contains(id)).OrderBy(id => p.R.World.City.Venue(id).Tier);
            return fits.Concat(rest).ToList();
        };

        public static VenueFn Climb(bool gated) => p =>
        {
            int allowed = 1;
            if (!gated) allowed = 5;
            else foreach (var g in p.Log.Where(l => !l.Cancelled && l.SoldOut)) allowed = Math.Max(allowed, g.Tier + 1);
            var id = p.R.World.Scenes.ToDictionary(s => s.Id, s => Attendance.IdentityFit(p.R.World, p.S, s));
            return p.R.World.City.Venues
                .Where(v => v.Tier <= allowed)
                .OrderByDescending(v => v.Tier)
                .ThenByDescending(v => p.LastAtDay(v.Id) < p.S.Today.Day + p.GapDays - 30 ? 1 : 0)
                .ThenByDescending(v => v.Scenes.Sum(kv => kv.Value * id[kv.Key]))
                .ThenBy(v => v.Id, StringComparer.Ordinal)
                .Select(v => v.Id).ToList();
        };
    }
}
