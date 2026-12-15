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
            bool quiet = a.ContainsKey("quiet");
            double pct = a.Dbl("percent", 0.93);

            foreach (var scene in scenes)
            {
                var s = Play(rig, scene, seed, gigs, policy, pct);
                Console.WriteLine();
                Console.WriteLine("=== {0}, seed {1}, policy {2}: {3} songs adopted, rehearsed to mastery, all played manually at ~{4:0}% ===", scene, seed, policy, 40, pct * 100);
                if (!quiet) Table(s.P, rig);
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
            }

            return 0;
        }

        /// <summary>The standard pacing band: top-fit songs of one scene, rehearsed, then gigs.</summary>
        /// <summary>12-16 studio-first diagnostic: London fans in the band's scene before its first gig (70% casual, 25% established, 5% devoted).</summary>
        static int StartFans;
        /// <summary>12-16: a CareerSim booking style (conservative, balanced, ambitious) instead of the policy.</summary>
        static string Booking = "";

        public static Summary Play(Rig rig, string scene, int seed, int gigs, string policy, double pct = 0.93)
        {
            var songs = rig.TopFit(scene, 40);
            var p = new Player(rig, (ulong) seed, songs);
            p.RehearseToMastery(songs.Select(x => x.Key), pct);
            if (StartFans > 0)
            {
                int dev = StartFans / 20, est = StartFans / 4;
                p.S.Fans[scene] = new SceneFans { Devoted = dev, Established = est, Casual = StartFans - dev - est };
            }

            p.Run(gigs, Booking != "" ? Venues.Style(Booking) : Venues.Climb(policy == "climb"), Sets.Best(new SetOpts { Pct = pct }));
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

        static void Table(Player p, Rig rig)
        {
            Console.WriteLine("{0,3} {1,-10} {2,-16} {3,9} {4,6} {5,6} {6,6} {7,6} {8,6} {9,6} {10,6} {11,6} {12,6}",
                "#", "date", "venue", "att/cap", "demand", "react", "locals", "new", "+cas", "+est", "+dev", "fans", "next");
            int n = 0;
            foreach (var g in p.Log.Where(l => !l.Cancelled))
            {
                n++;
                var fx = g.Result?.Fans ?? new List<SceneFanChange>();
                int fansNow = g.FansTotal;
                Console.WriteLine("{0,3} {1,-10} {2,-16} {3,9} {4,6} {5,6} {6,6} {7,6:0} {8,6} {9,6} {10,6} {11,6} {12,6}{13}", n,
                    "Y" + g.Date.Year + " " + g.Date.Calendar.ToString("dd-MMM", System.Globalization.CultureInfo.InvariantCulture),
                    g.VenueId.Length > 16 ? g.VenueId.Substring(0, 16) : g.VenueId, g.Attendance + "/" + g.Capacity, g.Result?.Crowd?.Demand ?? 0,
                    F.N(g.Reaction), fx.Sum(f => f.Locals), fx.Sum(f => f.Newcomers), fx.Sum(f => f.NewCasual), fx.Sum(f => f.Promoted), fx.Sum(f => f.Deepened),
                    fansNow, g.NextForecast, g.SoldOut ? "  SOLD OUT" : "");
            }
        }
    }
}
