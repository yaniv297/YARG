using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// RoadSim 12-21 (Yaniv): what promotion buys at each budget. A band plays --years of an every18 career (no promotion of its
    /// own), records its next single and schedules it; from that one state, each budget is spent on the single and the band
    /// lives on for --weeks with no gigs booked (they're cancelled first, in every branch alike). Compared per budget: the
    /// single's listens, fans gained, record money earned, and that money less what was spent; with each step up's extra
    /// listens per pound, to see the returns fall away. A budget the band can't afford is left out.
    ///   promo --scenes indie,metal --seeds 6 --years 3 --weeks 52 --budgets 0,500,2000,10000,50000,200000
    /// </summary>
    static partial class CareerCmd
    {
        public static int Promo_(Rig rig, Dictionary<string, string> a)
        {
            var inv = CultureInfo.InvariantCulture;
            var scenes = a.Get("scenes", "indie,metal").Split(',');
            int seeds = a.Int("seeds", 6), years = a.Int("years", 3), weeks = a.Int("weeks", 52);
            var budgets = a.Get("budgets", "0,500,2000,10000,50000,200000").Split(',').Select(x => int.Parse(x, inv)).ToArray();
            var jobs = (from sc in scenes from sd in Enumerable.Range(1, seeds) select (sc, sd)).ToList();
            var rows = new List<(string sc, int sd, int budget, int avail, double listens, double fans, double income, double spent)>[jobs.Count];
            var opts = new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = a.Int("threads", 6) };
            System.Threading.Tasks.Parallel.For(0, jobs.Count, opts, i =>
            {
                var (sc, sd) = jobs[i];
                rows[i] = new List<(string, int, int, int, double, double, double, double)>();
                var (p, _) = PlayWith(rig, sc, "every18", sd, years, 0.93, pl => { pl.ProShare = 0.3; pl.RecordPromo = 0; });
                var c = rig.Career;
                foreach (var b in p.Pending.ToList()) p.S = c.CancelBooking(p.S, b.Id).State;
                var run = new Run { Scene = sc, Home = sc, Strategy = "every18", Seed = sd, P = p };
                EnsureMaterial(rig, p, "every18", run, 0.93);
                var unreleased = Unreleased(rig, p);
                if (unreleased.Count < 2) return;
                var pick = unreleased.OrderByDescending(e => rig.Fit(e.Song.Key, sc)).ThenBy(e => e.Song.Key, StringComparer.Ordinal).First();
                var bside = unreleased.Where(e => e.Song.Key != pick.Song.Key).OrderBy(e => e.Song.Key, StringComparer.Ordinal).First();
                var levels = p.StudioFor(new[] { pick.Song.Key, bside.Song.Key });
                if (levels == null) return;
                var takes = new List<RawSlotResult> { p.Raw(pick.Song.Key, 0.93, "studio"), p.Raw(bside.Song.Key, 0.93, "studio") };
                var session = c.RecordSingle(p.S, pick.Song.Key, bside.Song.Key, takes, levels: levels);
                p.S = session.State;
                if (session.Value.Recordings.Count < 2) return;
                var release = c.ScheduleSingle(p.S, session.Value.Recordings[0].Id, session.Value.Recordings[1].Id, c.EarliestRelease(p.S, session.Value.Recordings[0].Id, session.Value.Recordings[1].Id));
                p.S = release.State;
                int id = release.Value.ASide;
                var fork = p.S.Clone();
                int avail = Money.Available(fork);
                int ledgerFrom = fork.Ledger.Count;
                double FansOf(CareerState s) => s.Fans.Values.Sum(f => f.Total) + s.FansAway.Values.Sum(d => d.Values.Sum());
                double fans0 = FansOf(fork);

                foreach (int budget in budgets)
                {
                    if (budget > avail) continue;
                    p.S = fork.Clone();
                    if (budget > 0) p.SpendPounds(id, false, budget);
                    int end = p.S.Today.Day + weeks * 7;
                    while (p.S.Today.Day < end)
                    {
                        int before = p.S.Today.Day;
                        p.S = p.Step();
                        if (p.S.Today.Day == before) break;
                    }

                    var rec = p.S.Recordings.FirstOrDefault(r => r.Id == id);
                    var after = p.S.Ledger.Skip(ledgerFrom).ToList();
                    double income = after.Where(e => e.Kind == LedgerKinds.Streaming || e.Kind == LedgerKinds.DirectSales).Sum(e => (double) e.Amount);
                    double spent = -after.Where(e => e.Kind == LedgerKinds.Promotion).Sum(e => (double) e.Amount);
                    rows[i].Add((sc, sd, budget, avail, rec?.WeeklyListens.Sum() ?? 0, FansOf(p.S) - fans0, income, spent));
                }

                Console.Error.WriteLine("  {0} seed {1}: {2} available, {3} budgets", sc, sd, avail, rows[i].Count);
            });

            var all = rows.Where(r => r != null).SelectMany(r => r).ToList();
            Console.WriteLine("Promotion ladder: {0} years in, a new single, {1} weeks on; medians over the careers that could afford each budget.", years, weeks);
            Console.WriteLine("Money available at the fork: median {0}, range {1} to {2}.",
                Med(all.GroupBy(r => (r.sc, r.sd)).Select(g => (double) g.First().avail)), all.Min(r => r.avail), all.Max(r => r.avail));
            Console.WriteLine();
            Console.WriteLine("| budget | careers | single's listens | fans gained | record money | money less promotion | extra listens per extra pound |");
            Console.WriteLine("|---|---|---|---|---|---|---|");
            int? prev = null;
            foreach (int b in budgets)
            {
                var rs = all.Where(r => r.budget == b).ToList();
                if (rs.Count == 0) { Console.WriteLine("| " + b + " | 0 | - | - | - | - | - |"); continue; }
                string marginal = "-";
                if (prev.HasValue)
                {
                    // Paired: the same career at this budget and the one below.
                    var steps = rs.Select(r => (r, lo: all.FirstOrDefault(x => x.sc == r.sc && x.sd == r.sd && x.budget == prev.Value))).Where(x => x.lo.sc != null && x.r.spent > x.lo.spent)
                        .Select(x => (x.r.listens - x.lo.listens) / (x.r.spent - x.lo.spent)).ToList();
                    if (steps.Count > 0) marginal = Med(steps).ToString("0.00", inv);
                }

                Console.WriteLine("| {0} | {1} | {2:0} | {3:0} | {4:0} | {5:0} | {6} |", b, rs.Count, Med(rs.Select(r => r.listens)), Med(rs.Select(r => r.fans)), Med(rs.Select(r => r.income)), Med(rs.Select(r => r.income - r.spent)), marginal);
                prev = b;
            }

            return 0;
        }

        static double Med(IEnumerable<double> xs)
        {
            var l = xs.OrderBy(x => x).ToList();
            return l.Count == 0 ? 0 : l.Count % 2 == 1 ? l[l.Count / 2] : (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2;
        }
    }
}
