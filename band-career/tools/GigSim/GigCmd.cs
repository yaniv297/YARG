using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    static class GigCmd
    {
        public static int Run(Rig rig, Dictionary<string, string> a)
        {
            var venue = rig.Venue(a.Get("venue", "the-windmill"));
            var songs = new List<LibrarySong>();
            if (a.ContainsKey("top"))
            {
                var t = a["top"].Split(':');
                songs.AddRange(rig.TopFit(t[0], int.Parse(t[1])));
            }

            if (a.ContainsKey("songs")) foreach (var tok in a["songs"].Split(',')) songs.AddRange(rig.Resolve(tok.Trim()));
            if (songs.Count == 0) throw new ArgumentException("give --songs or --top scene:n");
            songs = songs.GroupBy(s => s.Key).Select(g => g.First()).ToList();

            double pct = a.Dbl("percent", 0.93);
            var p = new Player(rig, (ulong) a.Int("seed", 1), songs);
            Program.ApplyFans(p, a.Get("fans", null));
            p.Force(venue.Id, 28);
            var script = new GigScript { Slots = songs.Select(s => new Slot { Key = s.Key, Pct = pct }).ToList() };
            var r = p.PlayToday((pl, v) => script);

            Console.WriteLine("{0} @ {1} (tier {2}, cap {3}), seed {4}, {5} songs at {6:0%}", p.S.BandName, venue.Name, venue.Tier, venue.Capacity, p.Seed, songs.Count, pct);
            Console.WriteLine("attendance {0}/{1}  reaction {2}  fee {3}  costs {4}  buzz {5}  fans {6}", r.Record.Attendance, venue.Capacity,
                F.N(r.Reaction, "0.000"), r.Fee, r.Costs, F.N(r.BuzzAfter), p.Fans);
            if (!a.ContainsKey("summary")) Console.WriteLine(r.Breakdown.ToString());
            return 0;
        }
    }
}
