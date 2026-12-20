using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>A festival's edition in one calendar year.</summary>
    public sealed class FestivalEdition
    {
        public FestivalDef Festival;
        public int Year;
        public GameDate First;
        public int Days;

        public GameDate Last => First.AddDays(Days - 1);
        public IEnumerable<GameDate> Dates => Enumerable.Range(0, Days).Select(First.AddDays);
    }

    /// <summary>
    /// Festivals, step one (2026-12-20; specs/S5-the-road.md "Festivals"): every festival has an edition every year, on a
    /// seeded weekend in one of its months. Its poster is drawn from the acts active in the music world that year, by how well
    /// they fit the festival's crowd and vibe, with the biggest at the top. The band applies to small festivals
    /// (<see cref="ApplyMaxAttendance"/>) while applications are open, and hears back a fortnight later; a yes books an early
    /// set on the festival's smallest stage, played like any gig, in front of a crowd of festival-goers who mostly don't know
    /// the band. Every set is kept in the festival's history with that year's poster.
    /// </summary>
    public sealed partial class Career
    {
        public const int ApplyMaxAttendance = 15000, ApplyOpensDays = 200, ApplyClosesDays = 45, ApplyAnswerDays = 14, FestivalSetMinutes = 30;

        // ---- editions ----

        public FestivalEdition Edition(CareerState state, string festivalId, int year)
        {
            var f = World.Festival(festivalId) ?? throw new KeyNotFoundException("festival " + festivalId);
            var rng = Rng.For(state.Seed, "festival-date", festivalId, year);
            int month = f.Months.Count == 0 ? 7 : f.Months[rng.Int(0, f.Months.Count)];
            int days = Math.Max(1, Math.Min(4, f.Days));
            // Three days or more end on a Sunday; one or two are a Saturday (and Sunday).
            var startDay = days >= 3 ? (DayOfWeek) ((7 + (int) DayOfWeek.Sunday - (days - 1)) % 7) : DayOfWeek.Saturday;
            var firstOfMonth = new DateTime(year, month, 1);
            var first = firstOfMonth.AddDays(((int) startDay - (int) firstOfMonth.DayOfWeek + 7) % 7);
            int weeks = 0;
            while (first.AddDays(7 * (weeks + 1)).Month == month) weeks++;
            first = first.AddDays(7 * rng.Int(0, weeks + 1));
            var today = state.Today;
            return new FestivalEdition { Festival = f, Year = year, Days = days, First = new GameDate(today.Day + (int) (first - today.Calendar.Date).TotalDays) };
        }

        /// <summary>How many years ahead a festival that's taking a year off is still listed.</summary>
        public const int EditionLookAhead = 3;

        /// <summary>
        /// This year's edition, or the next one once this year's is over; null when it doesn't run again in the next few years
        /// (2026-12-20: festivals start and stop in the years they really did).
        /// </summary>
        public FestivalEdition NextEdition(CareerState state, string festivalId)
        {
            var f = World.Festival(festivalId) ?? throw new KeyNotFoundException("festival " + festivalId);
            int year = state.Today.Calendar.Year;
            for (int y = year; y <= year + EditionLookAhead; y++)
            {
                if (!f.Runs(y)) continue;
                // A festival that hasn't started yet is heard of the year before its first edition, not sooner.
                if (y > year + 1 && !Enumerable.Range(year - 30, 31).Any(f.Runs)) continue;
                var e = Edition(state, festivalId, y);
                if (e.Last >= state.Today) return e;
            }

            return null;
        }

        // ---- posters ----

        private static int ActsOn(string kind) => kind == "main" || kind == "second" ? 5 : 4;
        private static bool RealActs(string kind) => FestivalStageDef.Rank(kind) <= 3;

        /// <summary>How well an act fits a festival, roughly 0..2: its scenes against the crowd's, its vibe, the festival's own history.</summary>
        public double ActFit(FestivalDef f, RealArtistDef a)
        {
            double top = Math.Max(1e-9, f.SceneMix.Values.DefaultIfEmpty(1).Max());
            double scenes = f.SceneMix.Sum(kv => kv.Value * a.Affinity(kv.Key) / 3.0) / top;
            double vibe = f.Vibes.Count == 0 ? 0 : a.Vibes.Count(v => f.Vibes.Contains(v)) / (double) f.Vibes.Count;
            double pool = f.HeadlinerPool.Contains(a.Key) ? 1 : f.FitPool.Contains(a.Key) ? 0.6 : 0;
            return scenes + 0.5 * vibe + 0.6 * pool;
        }

        /// <summary>
        /// An edition's lineup, the same every time for the same save, festival and year (while the music world is the same).
        /// The bigger stages bill real acts active that year; the club and discovery stages, and any slot left over, are local
        /// bands. The band appears where it is booked.
        /// </summary>
        public FestivalPoster Poster(CareerState state, string festivalId, int year) => Poster(state, festivalId, year, new Dictionary<string, FestivalPoster>());

        /// <summary>Which festival picks its acts first when two share a date: the bigger, then by id.</summary>
        private static bool PicksFirst(FestivalDef a, FestivalDef b) =>
            a.DailyAttendance != b.DailyAttendance ? a.DailyAttendance > b.DailyAttendance : string.CompareOrdinal(a.Id, b.Id) < 0;

        /// <summary>
        /// Acts that can't play this edition on a date (2026-12-20: one festival per act on the same date): billed that day
        /// at a festival that picks first, or on a tour date with the band.
        /// </summary>
        private HashSet<(string key, int day)> Elsewhere(CareerState state, FestivalEdition e, Dictionary<string, FestivalPoster> memo)
        {
            var busy = new HashSet<(string, int)>();
            var days = new HashSet<int>(e.Dates.Select(d => d.Day));
            foreach (var b in state.Bookings.Where(b => b.Supporting != null && b.Status != BookingStatus.Cancelled && days.Contains(b.Date.Day)))
                busy.Add((b.Supporting, b.Date.Day));
            foreach (var g in World.Festivals.Where(g => g.Id != e.Festival.Id && g.Runs(e.Year) && PicksFirst(g, e.Festival)))
            {
                var ge = Edition(state, g.Id, e.Year);
                if (!ge.Dates.Any(d => days.Contains(d.Day))) continue;
                foreach (var day in Poster(state, g.Id, e.Year, memo).Days.Where(d => days.Contains(d.Date.Day)))
                    foreach (var key in day.Stages.SelectMany(s => s.Keys).Where(k => k != null))
                        busy.Add((key, day.Date.Day));
            }

            return busy;
        }

        private FestivalPoster Poster(CareerState state, string festivalId, int year, Dictionary<string, FestivalPoster> memo)
        {
            if (memo.TryGetValue(festivalId, out var known)) return known;
            var e = Edition(state, festivalId, year);
            var f = e.Festival;
            var rng = Rng.For(state.Seed, "festival-poster", festivalId, year);
            var stages = f.Stages.OrderBy(s => FestivalStageDef.Rank(s.Kind)).ThenByDescending(s => s.Capacity).ToList();
            int realSlots = e.Days * stages.Where(s => RealActs(s.Kind)).Sum(s => ActsOn(s.Kind));

            var acts = new List<(string key, RealArtistDef def, double power)>();
            if (state.MusicWorld?.Artists != null)
                foreach (var kv in state.MusicWorld.Artists.OrderBy(k => k.Key, StringComparer.Ordinal))
                {
                    var def = World.RealArtist(kv.Key);
                    if (def == null || !kv.Value.Active || kv.Value.SplitUp) continue;
                    double fit = ActFit(f, def) + rng.NextDouble() * 0.3;
                    if (fit < 0.55) continue;
                    acts.Add((kv.Key, def, fit));
                }

            // Acts billed elsewhere on every day of this one are out; for each one busy on some days, one more is drawn.
            var busy = Elsewhere(state, e, memo);
            var busyDays = busy.GroupBy(b => b.key).ToDictionary(g => g.Key, g => g.Count());
            var ordered = acts.OrderByDescending(a => a.power).Where(a => !busyDays.TryGetValue(a.key, out int n) || n < e.Days).ToList();
            int extra = ordered.Take(realSlots).Count(a => busyDays.ContainsKey(a.key));
            var chosen = ordered.Take(realSlots + extra)
                .Select(a => (a.key, a.def, power: (state.MusicWorld.Artists[a.key].Heat * 0.7 + a.def.Stature / 3.0 * 0.3)))
                .OrderByDescending(a => a.power).ThenBy(a => a.key, StringComparer.Ordinal).ToList();

            var poster = new FestivalPoster { FestivalId = f.Id, Year = year };
            foreach (var date in e.Dates)
                poster.Days.Add(new PosterDay
                {
                    Date = date,
                    Stages = stages.Select(s => new PosterStage { StageId = s.Id, Acts = new string[ActsOn(s.Kind)].ToList(), Keys = new string[ActsOn(s.Kind)].ToList() }).ToList(),
                });

            // The biggest acts go to the top lines first: every day's main stage headliner, then every day's second stage, and so on.
            // An act billed elsewhere that day goes to another of this festival's days, or makes way for the next one down.
            var left = chosen.ToList();
            int lines = stages.Max(s => ActsOn(s.Kind));
            for (int line = 0; line < lines; line++)
                for (int st = 0; st < stages.Count; st++)
                {
                    if (!RealActs(stages[st].Kind) || line >= ActsOn(stages[st].Kind)) continue;
                    foreach (var day in poster.Days)
                    {
                        int k = left.FindIndex(a => !busy.Contains((a.key, day.Date.Day)));
                        if (k < 0) continue;
                        day.Stages[st].Acts[line] = left[k].def.Name;
                        day.Stages[st].Keys[line] = left[k].key;
                        left.RemoveAt(k);
                    }
                }

            // Local bands fill the rest.
            foreach (var day in poster.Days)
                for (int st = 0; st < stages.Count; st++)
                {
                    var ps = day.Stages[st];
                    int empty = ps.Acts.Count(a => a == null);
                    if (empty == 0) continue;
                    var names = Letters.Bill(state.Seed, stages[st].Venue?.Id ?? f.Id + stages[st].Id, day.Date, empty);
                    int n = 0;
                    for (int i = 0; i < ps.Acts.Count; i++)
                        if (ps.Acts[i] == null) ps.Acts[i] = n < names.Count ? names[n++] : "";
                }

            // The band, on the bottom line of its stage that day, or the top when it headlines.
            foreach (var b in state.Bookings.Where(b => b.Festival == f.Id && b.Status != BookingStatus.Cancelled))
            {
                var day = poster.Days.FirstOrDefault(d => d.Date == b.Date);
                var ps = day?.Stages.FirstOrDefault(s => b.VenueId == "fest-" + f.Id + "-" + s.StageId);
                if (ps == null) continue;
                ps.Band = b.Headline ? 0 : ps.Acts.Count - 1;
                ps.Acts[ps.Band] = state.BandName;
                ps.Keys[ps.Band] = null;
            }

            memo[festivalId] = poster;
            return poster;
        }

        // ---- applying ----

        public FestivalApplication ApplicationFor(CareerState state, string festivalId, int year) =>
            state.FestivalApplications.FirstOrDefault(a => a.FestivalId == festivalId && a.Year == year);

        /// <summary>Why the band can't apply to the festival's next edition now, or null when it can.</summary>
        public string CantApply(CareerState state, string festivalId)
        {
            var e = NextEdition(state, festivalId);
            if (FestivalOffer(state, festivalId) != null) return "They've asked you to play. The answer is in your inbox.";
            if (e == null) return "It isn't running any more.";
            if (e.Festival.DailyAttendance > ApplyMaxAttendance) return "Too big to apply to. Festivals this size ask you.";
            var applied = ApplicationFor(state, festivalId, e.Year);
            if (applied != null)
                return applied.Status == ApplicationStatus.Pending ? "You've applied. They'll answer by " + Long(applied.AnswerOn) + "."
                    : applied.Status == ApplicationStatus.Accepted ? "You're playing it." : "Not this year. Try again next year.";
            int until = e.First.DaysSince(state.Today);
            if (until > ApplyOpensDays) return "Applications open around " + Long(e.First.AddDays(-ApplyOpensDays)) + ".";
            if (until < ApplyClosesDays) return "Applications for this year have closed.";
            if (!e.Dates.Any(d => BandFree(state, d, d))) return "You're busy every day of it.";
            return null;
        }

        public Outcome<FestivalApplication> ApplyToFestival(CareerState state, string festivalId)
        {
            string why = CantApply(state, festivalId);
            if (why != null) throw new InvalidOperationException(why);
            var next = state.Clone();
            var e = NextEdition(next, festivalId);
            var app = new FestivalApplication
            {
                Id = next.TakeId(), FestivalId = festivalId, Year = e.Year, AppliedOn = next.Today, AnswerOn = next.Today.AddDays(ApplyAnswerDays),
                Status = ApplicationStatus.Pending,
            };
            next.FestivalApplications.Add(app);
            return new Outcome<FestivalApplication>(next, app);
        }

        /// <summary>How much a festival's crowd would take to the band, 0..1: the scenes of its fans against the festival's mix.</summary>
        public double FitToFestival(CareerState s, FestivalDef f)
        {
            double fans = s.Fans.Values.Sum(x => x?.Total ?? 0);
            double top = Math.Max(1e-9, f.SceneMix.Values.DefaultIfEmpty(1).Max());
            if (fans <= 0) return 0.5;
            return World.Scenes.Sum(sc => (s.Fans.TryGetValue(sc.Id, out var x) ? x?.Total ?? 0 : 0) / fans * (f.SceneMix.TryGetValue(sc.Id, out var m) ? m : 0)) / top;
        }

        /// <summary>Mondays: answers that are due.</summary>
        internal void FestivalWeek(CareerState next)
        {
            foreach (var app in next.FestivalApplications.Where(a => a.Status == ApplicationStatus.Pending && a.AnswerOn <= next.Today).ToList())
                Answer(next, app);
        }

        private void Answer(CareerState s, FestivalApplication app)
        {
            var f = World.Festival(app.FestivalId);
            if (f == null)
            {
                app.Status = ApplicationStatus.Declined;
                return;
            }

            var e = Edition(s, f.Id, app.Year);
            var rng = Rng.For(s.Seed, "festival-answer", f.Id, app.Year);
            double fit = FitToFestival(s, f);
            double fans = s.Fans.Values.Sum(x => x?.Total ?? 0) + s.FansAway.Values.Sum(d => d?.Values.Sum() ?? 0);
            double draw = Math.Min(1, fans / 800);
            double live = Math.Min(1, s.Gigs.Count / 15.0);
            double before = s.FestivalHistory.Any(h => h.FestivalId == f.Id) ? 0.15 : 0;
            double score = 0.4 * fit + 0.35 * draw + 0.25 * live + before + rng.Signed(0.1);
            double need = 0.45 + 0.25 * f.DailyAttendance / (double) ApplyMaxAttendance;
            var free = e.Dates.Where(d => d > s.Today && BandFree(s, d, d)).ToList();

            if (score < need || free.Count == 0)
            {
                app.Status = ApplicationStatus.Declined;
                app.Reason = free.Count == 0 ? "They had a slot for you, but you're busy every day of it."
                    : fit < 0.45 ? "Lovely stuff, they said, but not really what their crowd comes for."
                    : draw < 0.4 ? "They want bands a few more people have heard of. Next year, maybe."
                    : "They had more good bands than slots. Next year, maybe.";
                Post(s, "festival", f.Name + ": not this year", app.Reason);
                return;
            }

            // The smallest stage that takes new bands, on a seeded day the band is free.
            // A band that went down well here before goes a stage higher (see StageFor).
            var stage = (LastSetAt(s, f.Id) != null ? StageFor(s, f, false) : null) ?? f.Stages.OrderByDescending(x => FestivalStageDef.Rank(x.Kind)).ThenBy(x => x.Capacity).First();
            var date = free[rng.Int(0, free.Count)];
            var venue = stage.Venue;
            var deal = new VenueDeal { Kind = DealKinds.Flat, Fee = FestivalFee(stage.Kind), Costs = World.TravelCost(venue, s.Today) + World.PapersCost(venue, date) };
            var b = new Booking { Id = s.TakeId(), VenueId = venue.Id, Date = date, BookedOn = s.Today, Status = BookingStatus.Booked, Deal = deal, Festival = f.Id };
            s.Bookings.Add(b);
            int reserve = Math.Min(deal.Costs, Math.Max(0, Money.Available(s)));
            if (reserve > 0) Money.Reserve(s, LedgerKinds.GigCosts, reserve, booking: b.Id);
            app.Status = ApplicationStatus.Accepted;
            app.BookingId = b.Id;
            string cur = World.City.Currency ?? "";
            Post(s, "festival", "You're on at " + f.Name,
                "They want you on the " + stage.Name + " on " + Long(date) + ". " + Capital(SetWords(FestivalMinutes(stage.Kind))) + " in the afternoon, " + cur + deal.Fee.ToString(CultureInfo.InvariantCulture)
                + " for the set, and you get yourselves there.");
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>What a festival pays for a set, by stage kind.</summary>
        public static int FestivalFee(string kind)
        {
            switch (kind)
            {
                case "main": return 3000;
                case "second": return 1200;
                case "specialist": return 400;
                case "tent": return 300;
                case "club": return 200;
                default: return 150;
            }
        }

        /// <summary>How full a stage is when a band comes on early in the day: the share of its capacity.</summary>
        public static double SlotFill(string kind)
        {
            switch (kind)
            {
                case "main": return 0.15;
                case "second": return 0.2;
                case "specialist": return 0.3;
                case "tent": return 0.3;
                case "club": return 0.45;
                default: return 0.4;
            }
        }

        /// <summary>After a festival set: kept in the festival's history, with the poster as it was.</summary>
        internal void FestivalPlayed(CareerState next, Booking booking, GigRecord record)
        {
            if (booking.Festival == null) return;
            var f = World.Festival(booking.Festival);
            if (f == null) return;
            int year = booking.Date.Calendar.Year;
            next.FestivalHistory.Add(new FestivalAppearance
            {
                FestivalId = f.Id, Year = year, StageId = f.Stages.FirstOrDefault(s => s.Venue?.Id == booking.VenueId)?.Id, Date = booking.Date, GigId = record.Id,
                Attendance = record.Attendance, Capacity = record.Capacity, Reaction = record.Reaction, NewFans = record.NewFans,
                Poster = Poster(next, f.Id, year),
            });
        }
    }
}
