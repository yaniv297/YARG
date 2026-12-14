using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    static class MatrixCmd
    {
        // One venue per scene's flavour, mostly small rooms so a new band is let in.
        const string DefaultVenues = "green-note,the-windmill,hope-and-anchor,sebright-arms,the-black-heart,half-moon-putney,the-lexington";

        public static int Run(Rig rig, Dictionary<string, string> a)
        {
            int seeds = a.Int("seeds", 20);
            double pct = a.Dbl("percent", 0.93);
            int size = a.Int("set-size", 0);
            var venues = a.Get("venues", DefaultVenues).Split(',').Select(rig.Venue).ToList();
            var scenes = rig.World.Scenes.Select(s => s.Id).ToList();

            // pools: the top-fit songs of each scene, and a mixed pool that takes one scene after the other.
            var pools = new List<(string name, List<string> pool)>();
            foreach (var s in scenes) pools.Add((s, rig.TopFit(s, 30).Select(x => x.Key).ToList()));
            var mixed = new List<string>();
            var per = scenes.ToDictionary(s => s, s => rig.TopFit(s, 6).Select(x => x.Key).ToList());
            for (int i = 0; i < 6; i++) foreach (var s in scenes) if (!mixed.Contains(per[s][i])) mixed.Add(per[s][i]);
            pools.Add(("mixed", mixed));

            // cell[set, venue] = per seed: gig reaction + segment reactions by scene
            var table = new double[pools.Count, venues.Count];
            var sceneSum = new double[pools.Count, scenes.Count];
            var sceneWeight = new double[pools.Count, scenes.Count];
            var attend = new double[pools.Count, venues.Count];
            var count = new int[pools.Count, venues.Count];
            var sync = new object();

            Parallel(seeds, seed =>
            {
                for (int si = 0; si < pools.Count; si++)
                    for (int vi = 0; vi < venues.Count; vi++)
                    {
                        var v = venues[vi];
                        var songs = pools[si].pool.Select(rig.Song).ToList();
                        var p = new Player(rig, (ulong) seed, songs);
                        Program.ApplyFans(p, a.Get("fans", null));
                        p.Force(v.Id, 28);
                        var script = Sets.Script(p, v, new SetOpts { Pct = pct, KeepOrder = true, Fill = 1.0, Pool = pools[si].pool });
                        if (size > 0) script.Slots = script.Slots.Take(size).ToList();
                        var r = p.PlayToday((pl, vv) => script);
                        lock (sync)
                        {
                            table[si, vi] += r.Reaction;
                            attend[si, vi] += r.Record.Attendance;
                            count[si, vi]++;
                            for (int sc = 0; sc < scenes.Count; sc++)
                            {
                                foreach (var line in r.Slots.Where(l => l.Reaction != null))
                                    foreach (var seg in line.Reaction.Segments.Where(x => x.Segment.SceneId == scenes[sc] && x.Segment.Group == CrowdGroup.Local))
                                    {
                                        double w = seg.Segment.Count * line.Reaction.Minutes;
                                        sceneSum[si, sc] += seg.Total * w;
                                        sceneWeight[si, sc] += w;
                                    }
                            }
                        }
                    }
            });

            Console.WriteLine("Matrix: mean gig reaction, {0} seeds, new band (friends + locals{1}), songs at {2:0%}, set fills the slot.", seeds, a.ContainsKey("fans") ? " + given fans" : "", pct);
            Console.WriteLine("Venue scenes: " + string.Join("  ", venues.Select(v => v.Id + "=" + string.Join("/", v.Scenes.OrderByDescending(k => k.Value).Select(k => k.Key + (int) (k.Value * 100))))));
            Console.WriteLine();
            Console.Write("{0,-8}", "set");
            foreach (var v in venues) Console.Write("{0,17}", Short(v.Id));
            Console.WriteLine("{0,9}", "mean");
            for (int si = 0; si < pools.Count; si++)
            {
                Console.Write("{0,-8}", pools[si].name);
                double mean = 0;
                for (int vi = 0; vi < venues.Count; vi++)
                {
                    double m = table[si, vi] / count[si, vi];
                    mean += m;
                    bool best = Enumerable.Range(0, pools.Count).All(o => table[o, vi] / count[o, vi] <= m + 1e-12);
                    Console.Write("{0,17}", F.N(m, "0.000") + (best ? " *" : "  ") + " " + (int) (attend[si, vi] / count[si, vi]) + "p");
                }

                Console.WriteLine("{0,9}", F.N(mean / venues.Count, "0.000"));
            }

            Console.WriteLine("(* = best set in that venue; 'p' = mean attendance)");
            Console.WriteLine();
            Console.WriteLine("Mean reaction of each scene's LOCAL crowd (all venues where that scene has locals), by set:");
            Console.Write("{0,-8}", "set");
            foreach (var s in scenes) Console.Write("{0,8}", s);
            Console.WriteLine();
            for (int si = 0; si < pools.Count; si++)
            {
                Console.Write("{0,-8}", pools[si].name);
                for (int sc = 0; sc < scenes.Count; sc++)
                {
                    bool has = sceneWeight[si, sc] > 0;
                    double m = has ? sceneSum[si, sc] / sceneWeight[si, sc] : double.NaN;
                    bool best = has && Enumerable.Range(0, pools.Count).All(o => sceneWeight[o, sc] <= 0 || sceneSum[o, sc] / sceneWeight[o, sc] <= m + 1e-12);
                    Console.Write("{0,8}", has ? F.N(m, "0.00") + (best ? "*" : " ") : "-");
                }

                Console.WriteLine();
            }

            Console.WriteLine();
            Console.WriteLine("Fit of each set (mean over its songs, from Fit.Of) against each scene:");
            Console.Write("{0,-8}", "set");
            foreach (var s in scenes) Console.Write("{0,8}", s);
            Console.WriteLine();
            foreach (var (name, pool) in pools)
            {
                Console.Write("{0,-8}", name);
                var set = pool.Take(8).ToList();
                foreach (var s in scenes) Console.Write("{0,8}", F.N(set.Average(k => rig.Fit(k, s)), "0.00"));
                Console.WriteLine("   (first 8 songs)");
            }

            return 0;
        }

        static string Short(string id) => id.Length > 14 ? id.Substring(0, 14) : id;

        static void Parallel(int seeds, Action<int> f) => System.Threading.Tasks.Parallel.For(1, seeds + 1, f);
    }
}
