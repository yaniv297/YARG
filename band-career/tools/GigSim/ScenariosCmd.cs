using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>The exploit scenarios of S1-rules 4.10: short scripted careers over many seeds, each PASS or FLAG.</summary>
    static class ScenariosCmd
    {
        sealed class Res
        {
            public string Name, Criterion, Numbers;
            public bool Pass;
        }

        static readonly string[] IndieT1 = { "dublin-castle", "sebright-arms", "the-windmill" };
        static readonly string[] AllT1 = { "dublin-castle", "sebright-arms", "the-windmill", "hope-and-anchor", "the-black-heart" };

        public static int Run(Rig rig, Dictionary<string, string> a)
        {
            int seeds = a.Int("seeds", 20);
            var only = a.ContainsKey("only") ? new HashSet<int>(a["only"].Split(',').Select(int.Parse)) : null;
            var all = new List<(string, Func<Rig, int, Res>)>
            {
                ("Rotating clubs vs the same club", Rotation),
                ("Minimal manual part vs playing everything", MinimalManual),
                ("Quitting after the first song; skip-heavy sets", QuitAndSkip),
                ("Short sets", ShortSets),
                ("Booking above your level early", AboveLevel),
                ("Cancel-and-rebook churn", Churn),
                ("Tiny venues forever", TinyForever),
                ("Eclectic vs focused band", EclecticVsFocused),
                ("Early bad attempts, then improvement", Improvement),
                ("A disliked song played often", DislikedSong),
                ("One huge-resonance song in a bad-fit room", HugeResonance),
                ("Growth over 50 gigs: diminishing returns", Growth),
            };

            Console.WriteLine("Scenarios over {0} seeds (seeds 1..{0}); deterministic.", seeds);
            int flags = 0;
            for (int i = 0; i < all.Count; i++)
            {
                if (only != null && !only.Contains(i + 1)) continue;
                var r = all[i].Item2(rig, seeds);
                if (!r.Pass) flags++;
                Console.WriteLine();
                Console.WriteLine("[{0,2}] {1}  {2}", i + 1, r.Pass ? "PASS" : "FLAG", all[i].Item1);
                Console.WriteLine("      criterion: " + r.Criterion);
                foreach (var line in r.Numbers.Split('\n')) Console.WriteLine("      " + line);
            }

            Console.WriteLine();
            Console.WriteLine("{0} flag(s).", flags);
            return 0;
        }

        // ---- helpers ----
        static Player Band(Rig rig, int seed, string scene = "indie", int songs = 30, double pct = 0.93)
        {
            var list = rig.TopFit(scene, songs);
            var p = new Player(rig, (ulong) seed, list);
            p.RehearseToMastery(list.Select(s => s.Key), pct);
            return p;
        }

        static double Avg(IEnumerable<double> v) { var l = v.ToList(); return l.Count == 0 ? 0 : l.Average(); }
        static IEnumerable<GigLine> Played(Player p) => p.Log.Where(l => !l.Cancelled);
        static double Net(Player p) => p.S.Funds - p.R.World.Tuning.Start.Funds;
        static string N(double v, string f = "0.0") => F.N(v, f);
        static SetFn Normal => Sets.Best(new SetOpts());

        static Res Result(string name, bool pass, string criterion, string numbers) => new Res { Name = name, Pass = pass, Criterion = criterion, Numbers = numbers };

        // ---- 1 ----
        static Res Rotation(Rig rig, int seeds)
        {
            Player Go(int sd, VenueFn v, int gap) { var p = Band(rig, sd); p.GapDays = gap; p.Run(12, v, Normal); return p; }
            var same = Par.Seeds(seeds, sd => Go(sd, Venues.Fixed("the-windmill"), 7));
            var rot = Par.Seeds(seeds, sd => Go(sd, Venues.Rotate(IndieT1), 7));
            var spaced = Par.Seeds(seeds, sd => Go(sd, Venues.Rotate(IndieT1), 14)); // no venue fatigue, no fan fatigue
            double att(IEnumerable<Player> ps, int n) => Avg(ps.Select(p => Played(p).Take(n).Average(l => (double) l.Attendance)));
            double aSame = att(same, 12), aRot = att(rot, 12), a6Rot = att(rot, 6), a6Sp = att(spaced, 6);
            double fSame = Avg(same.Select(p => (double) p.Fans)), fRot = Avg(rot.Select(p => (double) p.Fans));
            bool pass = aRot >= 1.10 * aSame && a6Rot >= 0.85 * a6Sp;
            return Result("", pass, "weekly rotation beats the same club weekly by >=10% attendance, and costs <=15% vs spacing the gigs a fortnight apart (first 6 gigs)",
                $"mean attendance over 12 weekly gigs: same club {N(aSame)}, rotating {N(aRot)} ({N(aRot / aSame, "0.00")}x)\n" +
                $"fans after 12 gigs: same {N(fSame)}, rotating {N(fRot)}\n" +
                $"first 6 gigs, mean attendance: rotating weekly {N(a6Rot)} vs rotating fortnightly {N(a6Sp)} ({N(a6Rot / a6Sp, "0.00")}x)");
        }

        // ---- 2 ----
        static Res MinimalManual(Rig rig, int seeds)
        {
            Player Go(int sd, bool minimal)
            {
                var p = Band(rig, sd);
                var shortest = p.S.Repertoire.Values.Where(e => e.Song.LengthSeconds > 0).OrderBy(e => e.Song.LengthSeconds).First().Song.Key;
                p.Run(1, Venues.Rotate(IndieT1), Normal); // nothing is debuted yet: the first gig is played in full by both
                p.Run(8, Venues.Rotate(IndieT1), minimal ? Sets.Best(new SetOpts { Sim = true, Always = shortest, OnlyManual = shortest }) : Normal);
                return p;
            }

            var full = Par.Seeds(seeds, sd => Go(sd, false));
            var min = Par.Seeds(seeds, sd => Go(sd, true));
            double react(IEnumerable<Player> ps) => Avg(ps.Select(p => Avg(Played(p).Skip(1).Select(l => l.Reaction))));
            double rF = react(full), rM = react(min);
            double fF = Avg(full.Select(p => (double) p.Fans)), fM = Avg(min.Select(p => (double) p.Fans));
            double nF = Avg(full.Select(Net)), nM = Avg(min.Select(Net));
            double manualM = Avg(min.Select(p => Played(p).Skip(1).Average(l => (double) l.Result.Slots.Count(s => s.Mode == SlotMode.Play))));
            double manualF = Avg(full.Select(p => Played(p).Skip(1).Average(l => (double) l.Result.Slots.Count(s => s.Mode == SlotMode.Play))));
            bool pass = fM <= 1.03 * fF && rM <= rF + 0.01 && nM <= nF + 1;
            return Result("", pass, "after the unavoidable first full gig, the minimum manual slots + simulation must not beat full play: fans <=103%, reaction <= +0.01 and funds no higher",
                $"gigs 2-8 mean reaction: all manual {N(rF, "0.000")}, minimal manual {N(rM, "0.000")} (diff {N(rM - rF, "+0.000;-0.000")})\n" +
                $"fans after 8 gigs: {N(fF)} vs {N(fM)} ({N(fM / fF, "0.00")}x);  net funds: {N(nF)} vs {N(nM)}\n" +
                $"manual slots per gig: {N(manualF)} vs {N(manualM)}  (money is the same fee either way)");
        }

        // ---- 3 ----
        static Res QuitAndSkip(Rig rig, int seeds)
        {
            Player Go(int sd, Func<GigScript, GigScript> tweak)
            {
                var p = Band(rig, sd);
                p.Run(8, Venues.Rotate(IndieT1), (pl, v) => tweak(Sets.Script(pl, v, new SetOpts())));
                return p;
            }

            var normal = Par.Seeds(seeds, sd => Go(sd, s => s));
            var quit = Par.Seeds(seeds, sd => Go(sd, s => { s.CutShort = true; s.ManualLimit = 1; return s; }));
            var skip1 = Par.Seeds(seeds, sd => Go(sd, s => { for (int i = 1; i < s.Slots.Count; i++) s.Slots[i].Skip = true; return s; }));
            var skipHalf = Par.Seeds(seeds, sd => Go(sd, s => { for (int i = s.Slots.Count / 2; i < s.Slots.Count; i++) s.Slots[i].Skip = true; return s; }));
            string row(string n, Player[] ps) =>
                $"{n,-26} net funds {N(Avg(ps.Select(Net)),"0"),6}  fans {N(Avg(ps.Select(p => (double) p.Fans))),6}  buzz {N(Avg(ps.Select(p => p.S.Buzz)), "0.00")}  mean reaction {N(Avg(ps.Select(p => Avg(Played(p).Select(l => l.Reaction)))), "0.000")}  bad gigs {N(Avg(ps.Select(p => (double) Played(p).Count(l => l.Bad))))}";
            double nQ = Avg(quit.Select(Net)), nN = Avg(normal.Select(Net));
            double fN = Avg(normal.Select(p => (double) p.Fans));
            double fS1 = Avg(skip1.Select(p => (double) p.Fans)), fSH = Avg(skipHalf.Select(p => (double) p.Fans));
            bool quitOk = quit.All(p => Net(p) < 0 && p.Fans == 0);
            bool skipOk = fS1 <= 0.5 * fN && fSH <= 0.75 * fN;
            return Result("", quitOk && skipOk,
                "quit after 1 song: negative funds and zero fans in every seed. skip-heavy (1 played, rest skipped; and half skipped): fans <=50% / <=75% of normal play",
                row("normal (8 gigs)", normal) + "\n" + row("quit after the first song", quit) + "\n" + row("1 played, rest skipped", skip1) + "\n" + row("second half skipped", skipHalf) +
                $"\nquit: {(quitOk ? "never profitable" : "SOME SEED PROFITABLE")}; skip-heavy keeps the fee (gate = one Performed slot) so money equals normal play");
        }

        // ---- 4 ----
        static Res ShortSets(Rig rig, int seeds)
        {
            Player Go(int sd, double fill) { var p = Band(rig, sd); p.Run(10, Venues.Rotate(IndieT1), Sets.Best(new SetOpts { Fill = fill })); return p; }
            var full = Par.Seeds(seeds, sd => Go(sd, 1.0));
            var shortS = Par.Seeds(seeds, sd => Go(sd, 0.5));
            var one = Par.Seeds(seeds, sd => Go(sd, 0.01));
            string row(string n, Player[] ps) =>
                $"{n,-12} songs/gig {N(Avg(ps.Select(p => Avg(Played(p).Select(l => (double) l.Result.Slots.Count))))),5}  reaction {N(Avg(ps.Select(p => Avg(Played(p).Select(l => l.Reaction)))), "0.000")}  fans {N(Avg(ps.Select(p => (double) p.Fans))),6}  buzz {N(Avg(ps.Select(p => p.S.Buzz)), "0.00")}  net funds {N(Avg(ps.Select(Net)), "0")}";
            double fF = Avg(full.Select(p => (double) p.Fans)), fS = Avg(shortS.Select(p => (double) p.Fans)), fO = Avg(one.Select(p => (double) p.Fans));
            return Result("", fS <= 0.9 * fF && fO <= fS, "a half-length set grows fans <=90% of a full set; a one-song set no better than the half set",
                row("full set", full) + "\n" + row("half set", shortS) + "\n" + row("one song", one) + $"\nfans vs full: half {N(fS / fF, "0.00")}x, one song {N(fO / fF, "0.00")}x. Money is the same fixed fee for all three.");
        }

        // ---- 5 ----
        static Res AboveLevel(Rig rig, int seeds)
        {
            int[] after = { 0, 3, 6, 12 };
            var rows = Par.Seeds(seeds, sd =>
            {
                var res = new Dictionary<int, double[]>(); // k -> accepted share per tier 1..5
                var p = Band(rig, sd);
                int played = 0;
                foreach (int k in after)
                {
                    if (k > played) { p.Run(k, Venues.Rotate(IndieT1), Normal); played = k; }
                    var acc = new int[5]; var tot = new int[5];
                    foreach (var v in rig.World.City.Venues)
                    {
                        var dates = rig.Career.BookingDates(p.S, v.Id);
                        if (dates.Count == 0) continue;
                        tot[v.Tier - 1]++;
                        if (rig.Career.RequestBooking(p.S, v.Id, dates[0]).Value.Accepted) acc[v.Tier - 1]++;
                    }

                    res[k] = Enumerable.Range(0, 5).Select(t => tot[t] == 0 ? double.NaN : acc[t] / (double) tot[t]).ToArray();
                }

                return res;
            });
            var sb = new System.Text.StringBuilder("share of venues that accept a request, by tier, after k gigs at tier-1 rooms (mean over seeds):\n");
            sb.AppendLine("  k     T1    T2    T3    T4    T5");
            bool ok = true;
            foreach (int k in after)
            {
                sb.Append($"  {k,-4}");
                for (int t = 0; t < 5; t++)
                {
                    double m = Avg(rows.Select(r => r[k][t]).Where(x => !double.IsNaN(x)));
                    sb.Append($"{m,6:0.00}");
                    if (k == 0 && t >= 1 && m > 0) ok = false;
                    if (k <= 6 && t >= 2 && m > 0) ok = false;
                }

                sb.AppendLine();
            }

            return Result("", ok, "a brand-new band is accepted by no venue above tier 1; after 6 tier-1 gigs by none above tier 2", sb.ToString().TrimEnd());
        }

        // ---- 6 ----
        static Res Churn(Rig rig, int seeds)
        {
            const int Horizon = 84;
            Player Go(int sd, int mode)
            {
                var p = Band(rig, sd);
                var climb = Venues.Climb(false);
                SetFn set = Normal;
                Func<Player, bool> book = null;
                Func<Player, VenueDef, bool> late = null;
                if (mode == 1) // shop around: request several venues, keep the best forecast, cancel the rest for free
                {
                    book = pl =>
                    {
                        int target = pl.LastCommittedDay() + pl.GapDays;
                        var got = new List<(Booking b, int draw)>();
                        foreach (var id in climb(pl))
                        {
                            var ans = pl.TryBook(id, target);
                            if (ans != null && ans.Accepted) got.Add((ans.Booking, ans.Forecast.Attendance));
                            if (got.Count == 4) break;
                        }

                        if (got.Count == 0) return false;
                        var best = got.OrderByDescending(g => g.draw).First();
                        foreach (var g in got.Where(g => g.b.Id != best.b.Id)) pl.S = pl.R.Career.CancelBooking(pl.S, g.b.Id).State;
                        return true;
                    };
                }

                if (mode == 2) // cancel on the day when the forecast is under 80% of the recent average crowd
                {
                    late = (pl, v) =>
                    {
                        var recent = pl.Log.Where(l => !l.Cancelled).Skip(Math.Max(0, pl.Log.Count - 5)).ToList();
                        return recent.Count >= 3 && Attendance.Compute(pl.R.World, pl.S, v, pl.S.Today, true).Attendance < 0.8 * recent.Average(l => (double) l.Attendance);
                    };
                }

                p.Run(999, climb, set, Horizon, book, late);
                return p;
            }

            var steady = Par.Seeds(seeds, sd => Go(sd, 0));
            var shop = Par.Seeds(seeds, sd => Go(sd, 1));
            var lateC = Par.Seeds(seeds, sd => Go(sd, 2));
            string row(string n, Player[] ps) =>
                $"{n,-22} gigs {N(Avg(ps.Select(p => (double) Played(p).Count()))),5}  cancelled {N(Avg(ps.Select(p => (double) p.Log.Count(l => l.Cancelled)))),4}  net funds {N(Avg(ps.Select(Net)), "0"),6}  fans {N(Avg(ps.Select(p => (double) p.Fans))),6}  buzz {N(Avg(ps.Select(p => p.S.Buzz)), "0.00")}  attendance {N(Avg(ps.Select(p => Avg(Played(p).Select(l => (double) l.Attendance)))))}";
            double fS = Avg(steady.Select(p => (double) p.Fans)), fH = Avg(shop.Select(p => (double) p.Fans)), fL = Avg(lateC.Select(p => (double) p.Fans));
            double nS = Avg(steady.Select(Net)), nH = Avg(shop.Select(Net)), nL = Avg(lateC.Select(Net));
            bool ok = fH <= 1.05 * fS && nH <= nS + 0.05 * Math.Abs(nS) && fL <= 1.05 * fS && nL <= nS + 0.05 * Math.Abs(nS);
            return Result("", ok, "within 12 weeks neither shopping around (book the first 4 venues that accept, keep the best forecast, cancel 3) nor late-cancelling below-par nights beats steady booking by >5% on fans or funds",
                row("steady (best accepting)", steady) + "\n" + row("shop & free-cancel", shop) + "\n" + row("late-cancel poor nights", lateC));
        }

        // ---- 7 ----
        static Res TinyForever(Rig rig, int seeds)
        {
            var ps = Par.Seeds(seeds, sd => { var p = Band(rig, sd); p.Run(50, Venues.Rotate(AllT1), Normal); return p; });
            string blocks = "";
            var gain = new double[5]; var net = new double[5]; var att = new double[5];
            for (int b = 0; b < 5; b++)
            {
                gain[b] = Avg(ps.Select(p => Played(p).Skip(b * 10).Take(10).Average(l => l.NewFans)));
                net[b] = Avg(ps.Select(p => Played(p).Skip(b * 10).Take(10).Average(l => (double) l.Net)));
                att[b] = Avg(ps.Select(p => Played(p).Skip(b * 10).Take(10).Average(l => (double) l.Attendance)));
                blocks += $"  gigs {b * 10 + 1,2}-{b * 10 + 10,2}: new fans/gig {N(gain[b]),6}  net/gig {N(net[b]),5}  attendance {N(att[b]),6}\n";
            }

            double fans = Avg(ps.Select(p => (double) p.Fans));
            double funds = Avg(ps.Select(p => (double) p.S.Funds));
            bool income = net[4] <= 1.2 * net[1];
            bool fansPlateau = gain[4] <= 0.5 * gain[0];
            return Result("", income && fansPlateau, "income per gig flat (last block <=120% of block 2) and new fans per gig in gigs 41-50 <=50% of gigs 1-10",
                "fifty weekly gigs in the five tier-1 rooms:\n" + blocks + $"fans after 50: {N(fans, "0")}; funds after 50: {N(funds, "0")}; income {(income ? "plateaus" : "GROWS")}, fan growth {(fansPlateau ? "plateaus" : "does NOT plateau")}");
        }

        // ---- 8 ----
        static Res EclecticVsFocused(Rig rig, int seeds)
        {
            Player Go(int sd, bool eclectic)
            {
                var songs = eclectic ? rig.World.Scenes.SelectMany(s => rig.TopFit(s.Id, 5)).GroupBy(s => s.Key).Select(g => g.First()).ToList() : rig.TopFit("indie", 35);
                var p = new Player(rig, (ulong) sd, songs);
                p.RehearseToMastery(songs.Select(s => s.Key), 0.93);
                p.Run(40, Venues.Climb(false), Normal);
                return p;
            }

            var foc = Par.Seeds(seeds, sd => Go(sd, false));
            var ecl = Par.Seeds(seeds, sd => Go(sd, true));
            string row(string n, Player[] ps) =>
                $"{n,-9} fans {N(Avg(ps.Select(p => (double) p.Fans)), "0"),5}  in {N(Avg(ps.Select(p => (double) p.S.Fans.Count(f => f.Value.Total >= 5)))),3} scenes  funds {N(Avg(ps.Select(p => (double) p.S.Funds)), "0"),6}  reaction {N(Avg(ps.Select(p => Avg(Played(p).Select(l => l.Reaction)))), "0.000")}  best tier {N(Avg(ps.Select(p => (double) Played(p).Max(l => l.Tier))), "0.0")}  tier-2 reached by gig {N(Avg(ps.Select(p => (double) (Played(p).ToList().FindIndex(l => l.Tier >= 2) + 1))), "0")} (0 = never)";
            bool grows(Player[] ps) => ps.All(p => p.Fans >= 100 && p.S.Funds > p.R.World.Tuning.Start.Funds);
            return Result("", grows(foc) && grows(ecl), "both bands, in every seed, end 40 gigs with >=100 fans and more funds than they started with",
                row("focused", foc) + "\n" + row("eclectic", ecl) + $"\nseeds growing: focused {foc.Count(p => p.Fans >= 100 && p.S.Funds > 500)}/{seeds}, eclectic {ecl.Count(p => p.Fans >= 100 && p.S.Funds > 500)}/{seeds}");
        }

        // ---- 9 ----
        static Res Improvement(Rig rig, int seeds)
        {
            var rows = Par.Seeds(seeds, sd =>
            {
                var songs = rig.TopFit("indie", 8);
                var x = songs[3].Key;
                var p = new Player(rig, (ulong) sd, songs);
                p.RehearseToMastery(songs.Where(s => s.Key != x).Select(s => s.Key), 0.93);
                p.Rehearse(new[] { x }, 0.60, 10); // learning it badly: mastered, but at 60%
                var all = new SetOpts { Pool = songs.Select(s => s.Key).ToList(), KeepOrder = true };
                p.Force("the-windmill", 28);
                p.PlayToday((pl, v) => { var sc = Sets.Script(pl, v, all); foreach (var s in sc.Slots.Where(s => s.Key == x)) s.Pct = 0.60; return sc; }); // debut
                double simPct(int day)
                {
                    p.Force("the-windmill", day);
                    var r = p.PlayToday(Sets.Best(new SetOpts { Pool = all.Pool, KeepOrder = true, Sim = true, Always = x, Fill = 0.5 }));
                    return r.Slots.First(s => s.SongKey == x).Performance.Percent;
                }

                double bad = simPct(40);
                p.Rehearse(new[] { x }, 0.95, 5);
                double good = simPct(60);
                var e = p.S.Repertoire[x];
                return (bad, good, mastered: RepertoireRules.IsMastered(e, rig.World.Tuning));
            });
            double bad = Avg(rows.Select(r => r.bad)), good = Avg(rows.Select(r => r.good));
            bool ok = rows.All(r => r.good >= 0.92 && r.bad <= 0.65 && r.mastered);
            return Result("", ok, "a song learned at ~60% is simulated at ~60%; after 5 real plays at ~95% every seed's simulated slot is >=92%",
                $"simulated performance of the song: while learned at 60% {N(bad * 100)}%  ->  after 5 plays at 95%: {N(good * 100)}%  (min {N(rows.Min(r => r.good) * 100)}%, max bad {N(rows.Max(r => r.bad) * 100)}%)");
        }

        // ---- 10 ----
        static Res DislikedSong(Rig rig, int seeds)
        {
            var disliked = rig.Library.OrderBy(s => rig.Fit(s.Key, "folk")).ThenBy(s => s.Key, StringComparer.Ordinal).First();
            var rows = Par.Seeds(seeds, sd =>
            {
                var songs = rig.TopFit("folk", 25);
                songs.Add(disliked);
                var p = new Player(rig, (ulong) sd, songs);
                p.RehearseToMastery(songs.Select(s => s.Key), 0.93);
                p.Run(30, Venues.Climb(false), Sets.Best(new SetOpts { Always = disliked.Key }));
                double att = 0, evidence = 0;
                if (p.S.Reputation.TryGetValue(disliked.Key, out var rep) && rep.Scenes.Count > 0)
                {
                    att = rep.Scenes.Values.Max(m => m.Attachment);
                    evidence = rep.Scenes.Values.Max(m => m.Evidence);
                }

                var good = songs.First();
                double goodAtt = p.S.Reputation.TryGetValue(good.Key, out var gr) && gr.Scenes.TryGetValue("folk", out var gm) ? gm.Attachment : 0;
                return (att, evidence, goodAtt, rep == null ? 0 : rep.TimesPlayedLive, folkFans: p.S.FansIn("folk").Total, res: Resonance.Live((ulong) sd, disliked.Key, rig.World.Tuning.Reception.Resonance));
            });
            double max = rows.Max(r => r.att);
            return Result("", max < 0.2, "after 30 gigs with the song in every set, its attachment in every scene stays < 0.2 in every seed (beloved would be >= 0.5)",
                $"song: {disliked.Artist} - {disliked.Title}, Fit(folk) {N(rig.Fit(disliked.Key, "folk"), "0.00")}\n" +
                $"attachment after 30 gigs: mean {N(Avg(rows.Select(r => r.att)), "0.000")}, max {N(max, "0.000")} (resonance of the worst seed {N(rows.OrderByDescending(r => r.att).First().res, "0.00")}); times seen by fans ~{N(Avg(rows.Select(r => r.evidence)), "0")}\n" +
                $"for comparison, the best-fitting folk song's attachment in folk: mean {N(Avg(rows.Select(r => r.goodAtt)), "0.000")};  folk fans at the end {N(Avg(rows.Select(r => (double) r.folkFans)), "0")}");
        }

        // ---- 11 ----
        static Res HugeResonance(Rig rig, int seeds)
        {
            var room = rig.Venue("the-black-heart");
            var rows = Par.Seeds(seeds, sd =>
            {
                var res = rig.World.Tuning.Reception.Resonance;
                var good = rig.Library.OrderByDescending(s => rig.VenueFit(s.Key, room)).ThenBy(s => s.Key, StringComparer.Ordinal).Take(7).Select(s => s.Key).ToList();
                var trap = rig.Library.Where(s => rig.VenueFit(s.Key, room) <= -0.3).OrderByDescending(s => Resonance.Live((ulong) sd, s.Key, res)).First();
                double Gig(List<string> keys)
                {
                    var p = new Player(rig, (ulong) sd, keys.Select(rig.Song));
                    p.Force(room.Id, 28);
                    var r = p.PlayToday((pl, v) => new GigScript { Slots = keys.Select(k => new Slot { Key = k }).ToList() });
                    return r.Reaction;
                }

                var withTrap = good.Concat(new[] { trap.Key }).ToList();
                var p2 = new Player(rig, (ulong) sd, withTrap.Select(rig.Song));
                p2.Force(room.Id, 28);
                var r2 = p2.PlayToday((pl, v) => new GigScript { Slots = withTrap.Select(k => new Slot { Key = k }).ToList() });
                double trapR = r2.Slots.Last().Reaction.Reaction;
                double goodR = r2.Slots.Take(7).Average(s => s.Reaction.Reaction);
                return (trapR, goodR, gigWith: r2.Reaction, gigWithout: Gig(good), resonance: Resonance.Live((ulong) sd, trap.Key, res), fit: rig.VenueFit(trap.Key, room));
            });
            bool ok = rows.All(r => r.trapR < r.goodR - 0.05);
            return Result("", ok, "at a metal/punk pub, the most resonant song that fits it badly (venue fit <= -0.3) reacts at least 0.05 below the room's 7 best-fitting songs, in every seed",
                $"the-black-heart, new band, songs at 93%. trap resonance {N(Avg(rows.Select(r => r.resonance)), "0.00")} (min {N(rows.Min(r => r.resonance), "0.00")}), its venue fit {N(Avg(rows.Select(r => r.fit)), "0.00")}\n" +
                $"reaction: trap song {N(Avg(rows.Select(r => r.trapR)), "0.000")} vs the 7 good songs {N(Avg(rows.Select(r => r.goodR)), "0.000")}; worst-seed gap {N(rows.Min(r => r.goodR - r.trapR), "0.000")}\n" +
                $"gig reaction with the trap in the set {N(Avg(rows.Select(r => r.gigWith)), "0.000")} vs without {N(Avg(rows.Select(r => r.gigWithout)), "0.000")} ({seeds - rows.Count(r => r.trapR < r.goodR - 0.05)} seeds where the trap song was within 0.05 of the good ones)");
        }

        // ---- 12 ----
        static Res Growth(Rig rig, int seeds)
        {
            var ps = Par.Seeds(seeds, sd => { var p = Band(rig, sd); p.Run(50, Venues.Climb(false), Normal); return p; });
            var gain = new double[5]; var fansAt = new double[5]; var net = new double[5]; var att = new double[5]; var tier = new double[5];
            string blocks = "";
            for (int b = 0; b < 5; b++)
            {
                gain[b] = Avg(ps.Select(p => Played(p).Skip(b * 10).Take(10).Average(l => l.NewFans)));
                fansAt[b] = Avg(ps.Select(p => (double) Played(p).ElementAt(b * 10 + 9).FansTotal));
                net[b] = Avg(ps.Select(p => Played(p).Skip(b * 10).Take(10).Average(l => (double) l.Net)));
                att[b] = Avg(ps.Select(p => Played(p).Skip(b * 10).Take(10).Average(l => (double) l.Attendance)));
                tier[b] = Avg(ps.Select(p => Played(p).Skip(b * 10).Take(10).Average(l => (double) l.Tier)));
                blocks += $"  gigs {b * 10 + 1,2}-{b * 10 + 10,2}: new fans/gig {N(gain[b]),6}  fans at end {N(fansAt[b], "0"),6}  net/gig {N(net[b], "0"),6}  attendance {N(att[b], "0"),5}  mean tier {N(tier[b]),4}\n";
            }

            double room = Avg(ps.Select(p => p.S.Fans.Where(f => f.Value.Total > 0).Select(f => 1 - f.Value.Total / (double) rig.World.SceneAudience(f.Key)).DefaultIfEmpty(1).Min()));
            bool ok = gain[4] <= gain[2] && gain[4] <= gain[3];
            return Result("", ok, "new fans per gig in gigs 41-50 are no higher than in 21-30 or 31-40 (returns diminish) for a band climbing tiers",
                "sensible band (top-fit indie songs, climbing to the best venue that accepts):\n" + blocks + $"lowest room factor (1 - fans/sceneAudience) at gig 50, mean: {N(room, "0.000")}  (1.0 = no diminishing returns from audience size yet)");
        }
    }
}
