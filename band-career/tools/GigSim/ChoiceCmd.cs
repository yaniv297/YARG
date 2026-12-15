using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// The single-choice experiment (12-16): "If I have ten mastered songs and choose one to release, how much does an
    /// intelligent musical choice improve my chances over a random one?" Each band gets ten songs drawn from its scene's
    /// forty best-fitting, masters them and plays some weekly gigs. Then, from that one saved state (same date, budget,
    /// fans and history), each of the ten songs is released on its own as an A-side with the same promotion and followed for
    /// two years without further gigs. Picks are read off those ten outcomes, so every pick is compared on equal terms and
    /// "random" is the average over all ten.
    /// The promotion benchmark uses the same saved state: a big campaign, or none, on the best-fitting song, a random
    /// middling one and the worst-fitting one.
    /// </summary>
    static class ChoiceCmd
    {
        static readonly string[] Picks = { "best fit", "random", "live favourite", "most accessible", "broadest appeal", "most unconventional", "worst fit" };
        static bool NoHeadStart;

        sealed class Song
        {
            public string Key;
            public double Fit, Live, Access, Unconv, Broad;
            public CareerCmd.Single S;
            public int Peak, Fans;
            public long Total;
        }

        sealed class Band
        {
            public string Scene;
            public int Seed;
            public List<Song> Songs = new List<Song>();
            public double Median;
            /// <summary>Promotion benchmark: (song role, big campaign?) -> outcome.</summary>
            public Dictionary<(string, bool), Song> Promo = new Dictionary<(string, bool), Song>();
        }

        public static int Run_(Rig rig, Dictionary<string, string> a)
        {
            var scenes = a.Get("scenes", "indie,rock,pop,punk,metal,folk,prog").Split(',');
            int seeds = a.Int("seeds", 100), gigs = a.Int("gigs", 16), weeks = a.Int("weeks", 104);
            double pct = a.Dbl("percent", 0.93);
            string promo = a.Get("promo", "small+pitch");
            bool promoBench = !a.ContainsKey("no-promo-bench");
            CareerCmd.Override(rig.World, a.Get("set", ""));
            NoHeadStart = a.ContainsKey("no-head-start");
            if (a.ContainsKey("scenefit")) return SceneFit(rig, a);

            var jobs = (from sc in scenes from sd in Enumerable.Range(1, seeds) select (sc, sd)).ToList();
            var res = new Band[jobs.Count];
            var clock = System.Diagnostics.Stopwatch.StartNew();
            System.Threading.Tasks.Parallel.For(0, jobs.Count, i => res[i] = Play(rig, jobs[i].sc, jobs[i].sd, pct, gigs, weeks, promo, promoBench));
            var all = res.ToList();

            Console.WriteLine("# Single choice: {0} bands ({1} scenes x {2} seeds), ten songs each, {3} gigs first, ~{4:0}% played, promotion {5}, {6} weeks after release ({7:0}s){8}",
                all.Count, scenes.Length, seeds, gigs, pct * 100, promo, weeks, clock.Elapsed.TotalSeconds, a.ContainsKey("set") ? ", --set " + a["set"] : "");
            Console.WriteLine();
            Console.WriteLine("Per pick: median peak, peak / the band's median song (median), P(peak above the band's median song), P(the band's best of ten), P(flop), P(breakthrough), P(grower), median and mean fans won.");
            Console.WriteLine();
            Table(all, "all scenes");
            foreach (var sc in scenes) Table(all.Where(b => b.Scene == sc).ToList(), sc);
            Console.WriteLine();
            Distributions(all);
            Console.WriteLine();
            Console.WriteLine("Per scene, P(peak above the band's median song): best fit / random / live favourite / most accessible / broadest appeal / most unconventional; median ten-song fit range (max - min)");
            foreach (var sc in scenes)
            {
                var bs = all.Where(b => b.Scene == sc).ToList();
                Console.WriteLine("  {0,-6} {1}   fit range {2:0.00}", sc, string.Join(" / ", Picks.Where(x => x != "worst fit").Select(pk =>
                {
                    var xs = bs.SelectMany(b => pk == "random" ? b.Songs.Select(q => (b, s: q)) : new[] { (b, s: Pick(b, pk)) }).ToList();
                    return Pct(xs, x => x.s.Peak > x.b.Median).ToString("0") + "%";
                })), Median(bs.Select(b => b.Songs.Max(q => q.Fit) - b.Songs.Min(q => q.Fit))));
            }

            // How much does fit explain? Rank correlation of fit and peak inside each band.
            Console.WriteLine();
            Console.WriteLine("Rank correlation inside a band (median over bands): fit vs peak {0:0.00}, live reaction vs peak {1:0.00}, accessibility vs peak {2:0.00}",
                Median(all.Select(b => Spearman(b.Songs.Select(s => s.Fit), b.Songs.Select(s => (double) s.Peak)))),
                Median(all.Select(b => Spearman(b.Songs.Select(s => s.Live), b.Songs.Select(s => (double) s.Peak)))),
                Median(all.Select(b => Spearman(b.Songs.Select(s => s.Access), b.Songs.Select(s => (double) s.Peak)))));
            Console.WriteLine("Spread of the ten songs' peaks: best / median song {0:0.0}x, median / worst {1:0.0}x (medians over bands)",
                Median(all.Select(b => b.Songs.Max(s => s.Peak) / Math.Max(1.0, b.Median))), Median(all.Select(b => b.Median / Math.Max(1.0, b.Songs.Min(s => s.Peak)))));

            if (promoBench)
            {
                Console.WriteLine();
                Console.WriteLine("Promotion benchmark (same saved state): a big campaign or none on the best-fitting song, a random middling song and the worst-fitting song.");
                Console.WriteLine("  {0,-10}{1,-6}{2,10}{3,10}{4,10}{5,8}{6,8}{7,8}{8,14}", "song", "promo", "peak", "x band", "fans", "flop", "break", ">med", "big/none peak");
                foreach (var role in new[] { "strong", "random", "poor" })
                    foreach (bool big in new[] { true, false })
                    {
                        var xs = all.Where(b => b.Promo.ContainsKey((role, big))).Select(b => (b, s: b.Promo[(role, big)])).ToList();
                        var ratio = all.Where(b => b.Promo.ContainsKey((role, true)) && b.Promo.ContainsKey((role, false)))
                            .Select(b => b.Promo[(role, true)].Peak / Math.Max(1.0, b.Promo[(role, false)].Peak)).ToList();
                        Console.WriteLine("  {0,-10}{1,-6}{2,10:0}{3,10:0.00}{4,10:0}{5,7:0}%{6,7:0}%{7,7:0}%{8,14}", role, big ? "big" : "none",
                            Median(xs.Select(x => (double) x.s.Peak)), Median(xs.Select(x => x.s.Peak / Math.Max(1.0, x.b.Median))), Median(xs.Select(x => (double) x.s.Fans)),
                            Pct(xs, x => x.s.S.Shapes.Contains("flop")), Pct(xs, x => x.s.S.Shapes.Contains("breakthrough")), Pct(xs, x => x.s.Peak > x.b.Median),
                            big ? Median(ratio).ToString("0.00") + "x" : "");
                    }
            }

            return 0;
        }

        static void Table(List<Band> bands, string label)
        {
            Console.WriteLine("{0} ({1} bands)", label, bands.Count);
            Console.WriteLine("  {0,-20}{1,9}{2,9}{3,8}{4,8}{5,8}{6,8}{7,8}{8,9}{9,9}", "pick", "peak", "x band", ">med", "top", "flop", "break", "grower", "fans", "mean fans");
            foreach (var pick in Picks)
            {
                // random = every song with equal weight
                var xs = bands.SelectMany(b => pick == "random" ? b.Songs.Select(s => (b, s)) : new[] { (b, Pick(b, pick)) }).ToList();
                Console.WriteLine("  {0,-20}{1,9:0}{2,9:0.00}{3,7:0}%{4,7:0}%{5,7:0}%{6,7:0}%{7,7:0}%{8,9:0}{9,9:0}", pick,
                    Median(xs.Select(x => (double) x.s.Peak)), Median(xs.Select(x => x.s.Peak / Math.Max(1.0, x.b.Median))),
                    Pct(xs, x => x.s.Peak > x.b.Median), Pct(xs, x => x.s.Peak == x.b.Songs.Max(q => q.Peak)),
                    Pct(xs, x => x.s.S.Shapes.Contains("flop")), Pct(xs, x => x.s.S.Shapes.Contains("breakthrough")), Pct(xs, x => x.s.S.Shapes.Contains("grower")),
                    Median(xs.Select(x => (double) x.s.Fans)), xs.Average(x => (double) x.s.Fans));
            }
        }

        static Song Pick(Band b, string pick)
        {
            switch (pick)
            {
                case "best fit": return b.Songs.OrderByDescending(s => s.Fit).First();
                case "worst fit": return b.Songs.OrderBy(s => s.Fit).First();
                case "live favourite": return b.Songs.OrderByDescending(s => s.Live).First();
                case "most accessible": return b.Songs.OrderByDescending(s => s.Access).First();
                case "most unconventional": return b.Songs.OrderByDescending(s => s.Unconv).First();
                case "broadest appeal": return b.Songs.OrderByDescending(s => s.Broad).First();
                default: throw new ArgumentException(pick);
            }
        }

        static readonly double[] Bins = { 0.25, 0.5, 1, 2, 4 };
        static readonly string[] BinNames = { "<0.25x", "0.25-0.5x", "0.5-1x", "1-2x", "2-4x", "4x+" };

        /// <summary>Full outcome distribution per pick: the peak over the band's median song.</summary>
        static void Distributions(List<Band> all)
        {
            Console.WriteLine("Distribution of peak / the band's median song, per pick (all scenes). flop and breakthrough as in CareerCmd.Classify:");
            Console.WriteLine("  flop = under 1.6 plays per person reached over its life, or under 40% of the band's usual early peak and down to a quarter of its own by week 12;");
            Console.WriteLine("  breakthrough = after week 4, a week at 4x the week before and at least 2x the band's usual early peak.");
            Console.WriteLine("  {0,-20}{1,7}{2,7}{3,7}{4,7}{5,7}{6,7}{7,7}{8,7}{9,7}", "pick", "p10", "p25", "p50", "p75", "p90", ">med", "top", "flop", "break");
            foreach (var pick in Picks)
            {
                var xs = all.SelectMany(b => pick == "random" ? b.Songs.Select(s => (b, s)) : new[] { (b, Pick(b, pick)) }).ToList();
                var r = xs.Select(x => x.s.Peak / Math.Max(1.0, x.b.Median)).OrderBy(v => v).ToList();
                double Q(double q) => r[(int) Math.Min(r.Count - 1, Math.Floor(q * r.Count))];
                Console.WriteLine("  {0,-20}{1,7:0.00}{2,7:0.00}{3,7:0.00}{4,7:0.00}{5,7:0.00}{6,6:0}%{7,6:0}%{8,6:0}%{9,6:0}%", pick, Q(0.1), Q(0.25), Q(0.5), Q(0.75), Q(0.9),
                    Pct(xs, x => x.s.Peak > x.b.Median), Pct(xs, x => x.s.Peak == x.b.Songs.Max(q => q.Peak)),
                    Pct(xs, x => x.s.S.Shapes.Contains("flop")), Pct(xs, x => x.s.S.Shapes.Contains("breakthrough")));
            }

            Console.WriteLine();
            Console.WriteLine("Histogram (% of releases by peak / band median; one # = 2%):");
            foreach (var pick in Picks)
            {
                var xs = all.SelectMany(b => pick == "random" ? b.Songs.Select(s => (b, s)) : new[] { (b, Pick(b, pick)) }).ToList();
                var r = xs.Select(x => x.s.Peak / Math.Max(1.0, x.b.Median)).ToList();
                Console.WriteLine("  " + pick);
                for (int i = 0; i <= Bins.Length; i++)
                {
                    double lo = i == 0 ? double.MinValue : Bins[i - 1], hi = i == Bins.Length ? double.MaxValue : Bins[i];
                    double pc = 100.0 * r.Count(v => v >= lo && v < hi) / r.Count;
                    Console.WriteLine("    {0,-10}{1,4:0}% {2}", BinNames[i], pc, new string('#', (int) Math.Round(pc / 2)));
                }
            }
        }

        /// <summary>How many library songs each scene likes, and how spread a band's top 40 is.</summary>
        static int SceneFit(Rig rig, Dictionary<string, string> a)
        {
            int n = rig.Library.Count, rated = rig.Library.Count(s => rig.World.Songs.RatedProfile(s.Key) != null);
            Console.WriteLine("# Scene fit: {0} library songs, {1} rated (the rest use their genre's average)", n, rated);
            Console.WriteLine("  {0,-6}{1,9}{2,9}{3,9}{4,9}{5,9}{6,9}{7,9}{8,12}", "scene", "fit>0.2", "fit>0.4", "fit>0.6", "#1", "#10", "#20", "#40", "top40 rated");
            foreach (var sc in rig.World.Scenes.Select(x => x.Id))
            {
                var f = rig.Library.Select(s => rig.Fit(s.Key, sc)).OrderByDescending(v => v).ToList();
                var top = rig.TopFit(sc, 40);
                Console.WriteLine("  {0,-6}{1,9}{2,9}{3,9}{4,9:0.00}{5,9:0.00}{6,9:0.00}{7,9:0.00}{8,12}", sc, f.Count(v => v > 0.2), f.Count(v => v > 0.4), f.Count(v => v > 0.6),
                    f[0], f[9], f[19], f[39], top.Count(s => rig.World.Songs.RatedProfile(s.Key) != null));
            }

            return 0;
        }

        static double Pct<T>(List<T> xs, Func<T, bool> f) => xs.Count == 0 ? 0 : 100.0 * xs.Count(f) / xs.Count;

        static double Median(IEnumerable<double> v)
        {
            var l = v.Where(x => !double.IsNaN(x)).OrderBy(x => x).ToList();
            if (l.Count == 0) return double.NaN;
            return l.Count % 2 == 1 ? l[l.Count / 2] : (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2;
        }

        static double Spearman(IEnumerable<double> xa, IEnumerable<double> ya)
        {
            var x = Ranks(xa.ToList());
            var y = Ranks(ya.ToList());
            double mx = x.Average(), my = y.Average();
            double num = 0, dx = 0, dy = 0;
            for (int i = 0; i < x.Count; i++) { num += (x[i] - mx) * (y[i] - my); dx += (x[i] - mx) * (x[i] - mx); dy += (y[i] - my) * (y[i] - my); }
            return dx <= 0 || dy <= 0 ? double.NaN : num / Math.Sqrt(dx * dy);
        }

        static List<double> Ranks(List<double> v)
        {
            var order = Enumerable.Range(0, v.Count).OrderBy(i => v[i]).ToList();
            var r = new double[v.Count];
            for (int i = 0; i < order.Count;)
            {
                int j = i;
                while (j + 1 < order.Count && v[order[j + 1]] == v[order[i]]) j++;
                for (int k = i; k <= j; k++) r[order[k]] = (i + j) / 2.0;
                i = j + 1;
            }

            return r.ToList();
        }

        // ---- one band ----

        static Band Play(Rig rig, string scene, int seed, double pct, int gigs, int weeks, string promo, bool promoBench)
        {
            var top = rig.TopFit(scene, 40);
            var rng = Rng.For((ulong) seed, "choice", scene);
            var pool = top.ToList();
            var ten = new List<LibrarySong>();
            for (int i = 0; i < 10; i++)
            {
                int k = rng.Int(0, pool.Count);
                ten.Add(pool[k]);
                pool.RemoveAt(k);
            }

            var p = new Player(rig, (ulong) seed, ten);
            p.RehearseToMastery(ten.Select(s => s.Key), pct);
            if (gigs > 0) p.Run(gigs, Venues.Climb(false), Sets.Best(new SetOpts { Pct = pct }));
            var saved = p.S.Clone();
            foreach (var b in saved.Bookings.Where(b => b.Status == BookingStatus.Booked)) b.Status = BookingStatus.Cancelled;
            // the live favourite is read before any head start is wiped: the pick still uses the crowds' reactions
            var liveBest = ten.ToDictionary(s => s.Key, s => saved.Reputation.TryGetValue(s.Key, out var rep) && rep.TimesPlayedLive + rep.TimesSimulated > 0 ? rep.BestReaction : -1);
            if (NoHeadStart) saved.Reputation.Clear(); // what London crowds remember of each song (known, attachment): the only live trace a record could read
            saved.Funds = 100000; // the same budget for every pick: money never decides here

            var band = new Band { Scene = scene, Seed = seed };
            foreach (var s in ten)
            {
                var prof = rig.World.Songs.Profile(s);
                var song = new Song
                {
                    Key = s.Key, Fit = rig.Fit(s.Key, scene),
                    Live = liveBest[s.Key],
                    Access = prof["catchiness"] + prof["accessibility"],
                    Unconv = prof["experimentalism"] + prof["complexity"],
                    // what the Sim treats as a wider audience: fit to every scene, weighted by how many people the scene holds
                    Broad = rig.World.Scenes.Sum(x => Listening.WorldSize(rig.World.Tuning.Release, x.Id) * Math.Max(0, rig.Fit(s.Key, x.Id)))
                            / rig.World.Scenes.Sum(x => Listening.WorldSize(rig.World.Tuning.Release, x.Id)),
                };
                Release(rig, p, saved, song, promo, pct, weeks);
                band.Songs.Add(song);
            }

            var early = band.Songs.Select(x => x.S.Listens.Take(26).DefaultIfEmpty(0).Max()).OrderBy(x => x).ToList();
            double typical = early[early.Count / 2];
            foreach (var s in band.Songs) CareerCmd.Classify(s.S, typical);
            var peaks = band.Songs.Select(x => (double) x.Peak).OrderBy(x => x).ToList();
            band.Median = (peaks[4] + peaks[5]) / 2;

            if (promoBench)
            {
                var byFit = band.Songs.OrderByDescending(x => x.Fit).ToList();
                var mid = byFit.Skip(1).Take(8).ToList();
                var roles = new Dictionary<string, Song> { ["strong"] = byFit[0], ["random"] = mid[rng.Int(0, mid.Count)], ["poor"] = byFit[9] };
                foreach (var kv in roles)
                    foreach (bool big in new[] { true, false })
                    {
                        var song = new Song { Key = kv.Value.Key, Fit = kv.Value.Fit };
                        Release(rig, p, saved, song, big ? "big" : "none", pct, weeks);
                        CareerCmd.Classify(song.S, typical);
                        band.Promo[(kv.Key, big)] = song;
                    }
            }

            return band;
        }

        /// <summary>Records and releases one song from the saved state, then follows it for the given weeks (no gigs).</summary>
        static void Release(Rig rig, Player p, CareerState saved, Song song, string promo, double pct, int weeks)
        {
            var c = rig.Career;
            var t = rig.World.Tuning.Release;
            var take = new List<RawSlotResult> { p.Raw(song.Key, pct, "choice-studio") };
            var session = c.RecordSingle(saved, song.Key, null, take);
            var st = session.State;
            int id = session.Value.Recordings[0].Id;
            st = c.ScheduleSingle(st, id, null, c.EarliestRelease(st, id)).State;
            if (promo.Contains("small")) st = c.Promote(st, id, PromotionKind.CampaignSmall).State;
            if (promo.Contains("big")) st = c.Promote(st, id, PromotionKind.CampaignBig).State;
            if (promo.Contains("pitch")) st = c.Promote(st, id, PromotionKind.RadioPitch).State;
            Recording rec = null;
            for (int guard = 0; guard < weeks * 3 + 20; guard++)
            {
                st = c.Continue(st).State;
                rec = st.Recordings.First(r => r.Id == id);
                if (rec.WeeklyListens.Count >= weeks) break;
            }

            song.S = new CareerCmd.Single { Rec = rec, Title = st.Repertoire[song.Key].Song.Title, Listens = rec.WeeklyListens, R = CareerCmd.R0(rig, st, rec) };
            song.Peak = rec.PeakListens;
            song.Fans = rec.FansWon;
            song.Total = rec.TotalListens;
        }
    }
}
