using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>How fast a sensible player grows on the real data.</summary>
    static class PacingCmd
    {
        public sealed class Summary
        {
            public int FirstSellOut, FirstT2, FirstT3, FirstT4, FirstT5; // gig numbers, 0 = never
            public int Fans, Funds, Gigs, LastTier;
            public double Reaction;
            public Player P;
        }

        public static int Run(Rig rig, Dictionary<string, string> a)
        {
            var scenes = a.Get("scenes", "indie,punk,folk").Split(',');
            int gigs = a.Int("gigs", 60);
            int seed = a.Int("seed", 1);
            int seeds = a.Int("seeds", 10);
            string policy = a.Get("policy", "best");
            StartFans = a.Int("start-fans", 0);
            Booking = a.Get("booking", "");
            Gap = a.Int("gap", 7);
            Learning = a.ContainsKey("learn");
            CareerCmd.Override(rig.World, a.Get("set", ""));
            bool quiet = a.ContainsKey("quiet");
            double pct = a.Dbl("percent", 0.93);

            foreach (var scene in scenes)
            {
                var s = Play(rig, scene, seed, gigs, policy, pct);
                Console.WriteLine();
                Console.WriteLine("=== {0}, seed {1}, policy {2}: {3} songs adopted, rehearsed to mastery, all played manually at ~{4:0}% ===", scene, seed, policy, 40, pct * 100);
                if (!quiet) Table(s.P, rig);
                if (a.ContainsKey("why")) Why(s.P);
                Console.WriteLine("first sell-out: gig {0}   first tier 2: gig {1}   tier 3: gig {2}   tier 4: gig {3}   tier 5: gig {4}   (0 = never in {5} gigs)",
                    s.FirstSellOut, s.FirstT2, s.FirstT3, s.FirstT4, s.FirstT5, gigs);
            }

            Console.WriteLine();
            Console.WriteLine("=== Summary over seeds 1..{0}, {1} gigs, policy {2}; medians (min-max); 'first' columns: median gig (min-max) and seeds that got there, '-' = never ===", seeds, gigs, policy);
            Console.WriteLine("{0,-7}{1,18}{2,18}{3,18}{4,18}{5,18}{6,17}{7,18}", "scene", "first sell-out", "first T2", "first T3", "first T4", "first T5", "fans@end", "funds@end");
            foreach (var scene in scenes.Concat(a.ContainsKey("all") ? rig.World.Scenes.Select(x => x.Id).Except(scenes) : new string[0]))
            {
                var all = Par.Seeds(seeds, sd => Play(rig, scene, sd, gigs, policy, pct));
                Console.WriteLine("{0,-7}{1,18}{2,18}{3,18}{4,18}{5,18}{6,17}{7,18}", scene, MedFirst(all.Select(x => x.FirstSellOut)), MedFirst(all.Select(x => x.FirstT2)),
                    MedFirst(all.Select(x => x.FirstT3)), MedFirst(all.Select(x => x.FirstT4)), MedFirst(all.Select(x => x.FirstT5)), Med(all.Select(x => x.Fans)), Med(all.Select(x => x.Funds)));
                int At(Summary x, int g) { var l = x.P.Log.Where(y => !y.Cancelled).ToList(); return g <= l.Count ? l[g - 1].Attendance : 0; }
                string Mid(IEnumerable<int> v) { var l = v.OrderBy(x => x).ToList(); return l[l.Count / 10] + "/" + l[l.Count / 2] + "/" + l[l.Count * 9 / 10]; }
                Console.WriteLine("        crowd at gig (worst tenth/median/best tenth): " + string.Join("  ", new[] { 1, 3, 5, 8, 12, 16, 20, 30, 40, 60, 80, 100 }.Where(g => g <= gigs).Select(g => g + ": " + Mid(all.Select(x => At(x, g))))));
                Console.WriteLine("        first 90%-full gig: " + MedFirst(all.Select(x => { int k = x.P.Log.Where(y => !y.Cancelled).ToList().FindIndex(y => y.Attendance >= 0.9 * y.Capacity); return k + 1; }))
                                  + "   strangers of all seen in the last 5 gigs: " + (100.0 * all.Average(x => { var l = x.P.Log.Where(y => !y.Cancelled && y.Result != null).Reverse().Take(5).ToList();
                                        double t = l.Sum(y => y.Attendance); return t <= 0 ? 0 : l.Sum(y => y.Result.Crowd.Segments.Where(z => z.Group == CrowdGroup.Local).Sum(z => z.Count)) / t; })).ToString("0") + "% venue regulars");
            }

            if (a.ContainsKey("matched"))
            {
                Console.WriteLine();
                Console.WriteLine("=== Matched bands: each scene's first 10 gigs over {0} seeds. own = strangers of the band's scene; react and parts are people-weighted ===", seeds);
                Console.WriteLine("{0,-7}{1,9}{2,9}{3,10} |{4,8}{5,8}{6,8}{7,8}{8,8} |{9,10}{10,10}{11,10} |{12,9}{13,9}", "scene", "crowd", "regulars", "own share", "own r", "fit", "luck", "new mat", "thin", "other r", "gig react", "r spread", "new/gig", "won/gig");
                foreach (var scene in scenes)
                {
                    var all = Par.Seeds(seeds, sd => Play(rig, scene, sd, 10, policy, pct));
                    double own = 0, other = 0, ownR = 0, otherR = 0, fit = 0, luck = 0, mat = 0, thin = 0, crowd = 0, regs = 0, fresh = 0, won = 0, gigN = 0, ownHeads = 0, strangers = 0;
                    var gigR = new List<double>();
                    foreach (var g in all.SelectMany(x => x.P.Log.Where(l => !l.Cancelled && l.Result != null)))
                    {
                        gigN++;
                        crowd += g.Attendance;
                        regs += g.Result.Crowd.Count(CrowdGroup.Local);
                        fresh += g.Result.Fans.Sum(f => f.Newcomers);
                        won += g.Result.Fans.Sum(f => f.NewCasual);
                        gigR.Add(g.Reaction);
                        strangers += g.Result.Crowd.Segments.Where(x => x.IsStranger).Sum(x => x.Count);
                        ownHeads += g.Result.Crowd.Segments.Where(x => x.IsStranger && x.SceneId == scene).Sum(x => x.Count);
                        foreach (var slot in g.Result.Slots.Where(x => x.Reaction != null))
                            foreach (var seg in slot.Reaction.Segments.Where(x => x.Segment.IsStranger && x.Segment.Count > 0))
                            {
                                double n = seg.Segment.Count;
                                if (seg.Segment.SceneId != scene) { other += n; otherR += n * seg.Total; continue; }
                                own += n;
                                ownR += n * seg.Total;
                                var bd = slot.Reaction.Breakdown;
                                double V(IEnumerable<Breakdown> ps, string l) => ps.FirstOrDefault(x => x.Label == l)?.Value ?? 0;
                                luck += n * V(bd.Parts, "resonance");
                                thin += n * V(bd.Parts, "atmosphere");
                                var mine = bd.Parts.First(x => x.Label == "segment " + scene + " " + seg.Segment.Group).Parts;
                                fit += n * V(mine, "wFit x fit (saturated)");
                                mat += n * V(mine, "newMaterial");
                            }
                    }

                    gigR.Sort();
                    own = Math.Max(1, own);
                    Console.WriteLine("{0,-7}{1,9:0}{2,9:0}{3,9:0}% |{4,8:0.000}{5,8:0.000}{6,8:0.000}{7,8:0.000}{8,8:0.000} |{9,10:0.000}{10,10:0.000}{11,10} |{12,9:0}{13,9:0.0}", scene, crowd / gigN, regs / gigN, 100 * ownHeads / Math.Max(1, strangers),
                        ownR / own, fit / own, luck / own, mat / own, thin / own, otherR / Math.Max(1, other), gigR.Average(), gigR[gigR.Count / 10].ToString("0.00") + "-" + gigR[gigR.Count * 9 / 10].ToString("0.00"), fresh / gigN, won / gigN);
                }
            }

            return 0;
        }

        /// <summary>The standard pacing band: top-fit songs of one scene, rehearsed, then gigs.</summary>
        /// <summary>12-16 studio-first diagnostic: London fans in the band's scene before its first gig (70% casual, 25% established, 5% devoted).</summary>
        static int StartFans;
        /// <summary>12-16: a CareerSim booking style (conservative, balanced, ambitious) instead of the policy.</summary>
        static string Booking = "";
        /// <summary>12-15: days between gigs (7 = weekly, 28 = monthly).</summary>
        static int Gap = 7;
        static bool Learning;

        public static Summary Play(Rig rig, string scene, int seed, int gigs, string policy, double pct = 0.93)
        {
            var songs = rig.TopFit(scene, 40);
            var p = new Player(rig, (ulong) seed, songs);
            p.GapDays = Gap;
            if (Gap > 14) p.Ahead = 1; // small rooms only book a few weeks ahead
            p.RehearseToMastery(songs.Select(x => x.Key), pct);
            if (StartFans > 0)
            {
                int dev = StartFans / 20, est = StartFans / 4;
                p.S.Fans[scene] = new SceneFans { Devoted = dev, Established = est, Casual = StartFans - dev - est };
            }

            p.Run(gigs, Booking != "" ? Venues.Style(Booking) : Venues.Climb(policy == "climb"), Sets.Best(new SetOpts { Pct = pct, Learn = Learning }));
            return Summarize(p);
        }

        public static Summary Summarize(Player p)
        {
            var played = p.Log.Where(l => !l.Cancelled).ToList();
            int First(Func<GigLine, bool> f) { int i = played.FindIndex(l => f(l)); return i < 0 ? 0 : i + 1; }
            return new Summary
            {
                P = p, Gigs = played.Count, Fans = p.Fans, Funds = p.S.Funds,
                FirstSellOut = First(l => l.SoldOut), FirstT2 = First(l => l.Tier >= 2), FirstT3 = First(l => l.Tier >= 3),
                FirstT4 = First(l => l.Tier >= 4), FirstT5 = First(l => l.Tier >= 5),
                Reaction = played.Count == 0 ? 0 : played.Average(l => l.Reaction),
                LastTier = played.Count == 0 ? 0 : played[played.Count - 1].Tier,
            };
        }

        static string Med(IEnumerable<int> v)
        {
            var l = v.OrderBy(x => x).ToList();
            return l[l.Count / 2] + " (" + l[0] + "-" + l[l.Count - 1] + ")";
        }

        /// <summary>Median of "first gig at" numbers where 0 means never (counted as later than any gig), plus how many seeds got there.</summary>
        static string MedFirst(IEnumerable<int> v)
        {
            var l = v.Select(x => x == 0 ? int.MaxValue : x).OrderBy(x => x).ToList();
            int hit = l.Count(x => x != int.MaxValue);
            string S(int x) => x == int.MaxValue ? "-" : x.ToString();
            return S(l[l.Count / 2]) + " (" + S(l[0]) + ".." + S(l[l.Count - 1]) + ") " + hit + "/" + l.Count;
        }

        /// <summary>12-15: where strangers' reactions come from, averaged over every song and gig (people-weighted), first and last ten gigs.</summary>
        static void Why(Player p)
        {
            var played = p.Log.Where(l => !l.Cancelled && l.Result != null).ToList();
            foreach (var (name, gigs) in new[] { ("first 10 gigs", played.Take(10)), ("the rest", played.Skip(10)) })
            {
                var sum = new SortedDictionary<string, double>(StringComparer.Ordinal);
                double w = 0;
                var totals = new List<double>();
                foreach (var g in gigs)
                    foreach (var slot in g.Result.Slots.Where(x => x.Reaction != null))
                        foreach (var seg in slot.Reaction.Segments.Where(x => x.Segment.IsStranger && x.Segment.Count > 0))
                        {
                            double n = seg.Segment.Count;
                            w += n;
                            totals.Add(seg.Total);
                            void Put(string k, double v) => sum[k] = (sum.TryGetValue(k, out var x) ? x : 0) + v * n;
                            Put("TOTAL", seg.Total);
                            var bd = slot.Reaction.Breakdown;
                            foreach (var part in bd.Parts.Where(x => x.Label == "resonance" || x.Label == "execution" || x.Label == "atmosphere")) Put(part.Label, part.Value);
                            var mine = bd.Parts.FirstOrDefault(x => x.Label == "segment " + seg.Segment.SceneId + " " + seg.Segment.Group);
                            foreach (var part in mine?.Parts ?? new List<Breakdown>())
                                if (part.Label == "wFit x fit (saturated)" || part.Label == "newMaterial" || part.Label == "familiar" || part.Label == "noise") Put(part.Label, part.Value);
                        }
                if (w <= 0) continue;
                totals.Sort();
                Console.WriteLine("strangers' reaction, {0}: {1}; songs' spread: worst tenth {2:0.00}, median {3:0.00}, best tenth {4:0.00}", name,
                    string.Join(", ", sum.Select(k => k.Key + " " + (k.Value / w).ToString("0.000"))), totals[totals.Count / 10], totals[totals.Count / 2], totals[totals.Count * 9 / 10]);
            }
        }

        static void Table(Player p, Rig rig)
        {
            Console.WriteLine("{0,3} {1,-7} {2,-16} {3,9} {4,6} {5,6} | {6,5} {7,5} {8,7} {9,7} {10,7} | {11,5} {12,5} {13,5} {14,5} {15,6} {16,5}",
                "#", "date", "venue", "att/cap", "demand", "react", "mates", "fans", "friends", "curious", "regular", "new", "+cas", "+est", "+dev", "total", "next");
            int n = 0;
            foreach (var g in p.Log.Where(l => !l.Cancelled))
            {
                n++;
                var fx = g.Result?.Fans ?? new List<SceneFanChange>();
                int fansNow = g.FansTotal;
                int In(Func<CrowdSegment, bool> w) => g.Result?.Crowd?.Segments.Where(w).Sum(x => x.Count) ?? 0;
                Console.WriteLine("{0,3} {1,-7} {2,-16} {3,9} {4,6} {5,6} | {6,5} {7,5} {8,7} {9,7} {10,7} | {11,5:0} {12,5} {13,5} {14,5} {15,6} {16,5}{17}", n,
                    "Y" + g.Date.Year + " d" + g.Date.Day, g.VenueId.Length > 16 ? g.VenueId.Substring(0, 16) : g.VenueId, g.Attendance + "/" + g.Capacity,
                    g.Result?.Crowd?.Demand ?? 0, F.N(g.Reaction), In(x => x.Group == CrowdGroup.Friends), In(x => x.IsFan), In(x => x.Group == CrowdGroup.Brought),
                    In(x => x.Group == CrowdGroup.Curious), In(x => x.Group == CrowdGroup.Local), fx.Sum(f => f.Newcomers), fx.Sum(f => f.NewCasual),
                    fx.Sum(f => f.Promoted), fx.Sum(f => f.Deepened), fansNow, g.NextForecast, g.SoldOut ? "  SOLD OUT" : "");
            }
        }
    }
}
