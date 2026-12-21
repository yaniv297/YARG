using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// press --state file.json: each publication's chance of reviewing each EP or album in a saved state, as if deciding
    /// afresh (the record's own reviews taken out). Reads a real save's state for tuning press coverage (12-21).
    /// </summary>
    static class PressCmd
    {
        public static int Run(Rig rig, Dictionary<string, string> a)
        {
            CareerCmd.Override(rig.World, a.Get("set", ""));
            var s = CareerState.FromJson(File.ReadAllText(a.Get("state", null)));
            Console.WriteLine("fans by scene " + string.Join(", ", s.Fans.Where(kv => kv.Value.Everywhere > 0).Select(kv => kv.Key + " " + kv.Value.Everywhere))
                              + ", buzz " + s.Buzz.ToString("0.00", CultureInfo.InvariantCulture));
            foreach (var rel in s.Releases.Where(r => r.Kind != ReleaseKind.Single))
            {
                var fresh = CareerState.FromJson(s.ToJson());
                foreach (var m in fresh.Press.Values)
                {
                    m.Reviews.RemoveAll(r => r.ReleaseId == rel.Id);
                    m.Passed.Remove(rel.Id);
                }

                double sum = 0;
                Console.WriteLine(rel.Kind + " '" + rel.Title + "': reviews now " + s.Press.Values.Sum(m => m.Reviews.Count(r => r.ReleaseId == rel.Id)));
                foreach (var pub in rig.World.Publications)
                {
                    var ch = rig.Career.ReviewChance(fresh, rel.Id, pub.Id);
                    sum += ch.Chance;
                    Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "  {0,-18} chance {1:0.00} rel {2:0.00} memory {3:0.00} interest {4:0.00} threshold {5:0.00} share {6:0.00}",
                        pub.Id, ch.Chance, ch.Relevance, ch.Memory, ch.Interest, ch.Threshold, PressWeek.SceneShare(fresh, pub)));
                }

                Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "  expected reviews {0:0.0}", sum));
            }

            return 0;
        }
    }
}
