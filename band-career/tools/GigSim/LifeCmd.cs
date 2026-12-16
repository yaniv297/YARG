using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// T133: whole careers with real money, one line of summary numbers per career (nothing kept after it), so hundreds fit in
    /// little memory and a run can be stopped and carried on: careers already in --out are skipped.
    ///   life --scenes indie,metal --strategies every18,q7-commercial --players excellent,average,careless --promos 0,0.05
    ///        --gigs weekly --years 5 --from 1 --seeds 5 --out life.tsv
    /// Players (SPIRIT 8): excellent = plays at 97%, picks its best-fitting songs, books what it can fill; average = 90%, songs from
    /// further down its library; careless = 78%, songs from much further down, books too big.
    /// </summary>
    static partial class CareerCmd
    {
        static int SongSkip;
        static Action<Player> EveryMonth;

        static readonly Dictionary<string, (double Pct, int Skip, string Booking)> PlayerKinds = new Dictionary<string, (double, int, string)>
        {
            ["excellent"] = (0.97, 0, "balanced"), ["average"] = (0.90, 80, "balanced"), ["careless"] = (0.78, 250, "ambitious"),
        };

        public static int Life(Rig rig, Dictionary<string, string> a)
        {
            var inv = CultureInfo.InvariantCulture;
            int years = a.Int("years", 5), from = a.Int("from", 1), seeds = a.Int("seeds", 2);
            string path = a.Get("out", "life.tsv");
            Override(rig.World, a.Get("set", ""));
            var kinds = new[] { LedgerKinds.GigFee, LedgerKinds.GigCosts, LedgerKinds.Merch, LedgerKinds.Recording, LedgerKinds.Promotion, LedgerKinds.Streaming, LedgerKinds.DirectSales, LedgerKinds.DayJobs };
            var head = new List<string> { "scene", "strategy", "player", "promo", "recpromo", "gigs", "seed" };
            for (int y = 1; y <= years; y++) head.AddRange(new[] { "fans" + y, "everywhere" + y, "funds" + y, "bigcrowd" + y, "ngigs" + y, "plays" + y });
            for (int y = 1; y <= years; y++) head.AddRange(kinds.Select(k => k.Replace(' ', '_') + y));
            head.AddRange(new[] { "minavail", "brokemonths", "singles", "eps", "albums", "peakweek", "bestsong", "totalplays", "home", "basic", "pro", "showpromo", "recordpromo", "promogigs", "selfgigs", "biggestcap", "reaction", "error", "secs" });
            var done = new HashSet<string>();
            if (File.Exists(path)) foreach (var l in File.ReadLines(path).Skip(1)) done.Add(string.Join("|", l.Split('\t').Take(7)));
            else File.WriteAllText(path, string.Join("\t", head) + "\n");

            foreach (int seed in Enumerable.Range(from, seeds))
            foreach (var gigs in a.Get("gigs", "weekly").Split(','))
            foreach (var who in a.Get("players", "excellent,average,careless").Split(','))
            foreach (var promo in a.Get("promos", "0.05").Split(','))
            foreach (var rp in a.Get("recpromos", "0.2").Split(','))
            foreach (var st in ExpandStrategies(a.Get("strategies", "every18")))
            foreach (var sc in a.Get("scenes", "indie").Split(','))
            {
                var id = new[] { sc, st, who, promo, rp, gigs, seed.ToString(inv) };
                if (done.Contains(string.Join("|", id))) continue;
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var k = PlayerKinds[who];
                SongSkip = k.Skip;
                BookingStyle = k.Booking;
                GigPattern = gigs;
                Player.ShowPromo = double.Parse(promo, inv);
                Player.RecordPromo = double.Parse(rp, inv);
                Player.ProShare = 0.25;
                int[] fans = new int[years + 1], all = new int[years + 1], funds = new int[years + 1];
                int min = int.MaxValue;
                var broke = new HashSet<int>();
                void Look(Player q)
                {
                    int y = Math.Min(years, q.S.Today.Day / 364);
                    // the last look inside a year stands for its end
                    int slot = Math.Min(years, y + 1);
                    fans[slot] = q.Fans;
                    all[slot] = (int) q.S.Fans.Values.Sum(f => (double) f.Everywhere);
                    funds[slot] = q.S.Funds;
                    int av = Money.Available(q.S);
                    min = Math.Min(min, av);
                    if (av < 30) broke.Add(q.S.Today.Day / 30);
                }

                string error = "";
                Player p = null;
                EveryMonth = q => { p = q; Look(q); };
                try { p = Play(rig, sc, st, seed, years, k.Pct).P; Look(p); fans[years] = p.Fans; }
                catch (Exception e) { error = (e.InnerException ?? e).Message.Replace('\t', ' ').Replace('\n', ' '); }
                var row = new List<string>(id);
                var s = p.S;
                var cap = s.Gigs.Select(g => g.Capacity).DefaultIfEmpty(0).Max();
                for (int y = 1; y <= years; y++)
                {
                    var gs = s.Gigs.Where(g => YearOf(s, g.Date) == y).ToList();
                    long plays = 0;
                    foreach (var r in s.Recordings.Where(r => r.ReleasedOn.HasValue))
                        for (int w = 0; w < r.WeeklyListens.Count; w++)
                            if ((r.ReleasedOn.Value.DaysSince(s.StartedOn) + 7 * w) / 364 + 1 == y) plays += (long) r.WeeklyListens[w];
                    row.AddRange(new[] { fans[y].ToString(inv), all[y].ToString(inv), funds[y].ToString(inv), gs.Select(g => g.Attendance).DefaultIfEmpty(0).Max().ToString(inv), gs.Count.ToString(inv), plays.ToString(inv) });
                }

                for (int y = 1; y <= years; y++) row.AddRange(kinds.Select(x => s.Ledger.Where(e => e.Kind == x && YearOf(s, e.Date) == y).Sum(e => e.Amount).ToString(inv)));
                var heard = s.Recordings.Where(r => r.WeeklyListens.Count > 0).ToList();
                row.AddRange(new[]
                {
                    min.ToString(inv), broke.Count.ToString(inv), s.Releases.Count(r => r.Kind == ReleaseKind.Single).ToString(inv), s.Releases.Count(r => r.Kind == ReleaseKind.EP).ToString(inv),
                    s.Releases.Count(r => r.Kind == ReleaseKind.Album).ToString(inv), heard.Select(r => (double) r.WeeklyListens.Max()).DefaultIfEmpty(0).Max().ToString("0", inv),
                    heard.Select(r => r.WeeklyListens.Sum(v => (double) v)).DefaultIfEmpty(0).Max().ToString("0", inv), heard.Sum(r => r.WeeklyListens.Sum(v => (double) v)).ToString("0", inv),
                    s.Recordings.Count(r => r.Studio == StudioLevel.Home).ToString(inv), s.Recordings.Count(r => r.Studio == StudioLevel.Basic).ToString(inv), s.Recordings.Count(r => r.Studio == StudioLevel.Professional).ToString(inv),
                    p.PromoSpent.ToString(inv), p.RecordPromoSpent.ToString(inv), p.PromoterGigs.ToString(inv), p.SelfGigs.ToString(inv), cap.ToString(inv), s.Gigs.Select(g => g.Reaction).DefaultIfEmpty(0).Average().ToString("0.000", inv), error, clock.Elapsed.TotalSeconds.ToString("0", inv),
                });
                File.AppendAllText(path, string.Join("\t", row) + "\n");
                p = null;
                EveryMonth = null;
                GC.Collect();
            }

            return 0;
        }
    }
}
