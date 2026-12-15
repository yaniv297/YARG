using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// FANS T95 (12-16): breaks and comebacks. Each band plays --active years (default 4) with one approach, goes silent for
    /// --away years (2, 5, 10: no gigs, no releases), then announces shows and plays four comeback gigs (balanced booking,
    /// best set). Four band types for the spec's comeback test: one moderate hit (onebig), a small beloved cult discography
    /// (a-underground), several weakly attached hits (frequent), several beloved albums (every18).
    /// </summary>
    static partial class CareerCmd
    {
        public static int Hiatus(Rig rig, Dictionary<string, string> a)
        {
            var scenes = a.Get("scenes", "indie").Split(',');
            var types = a.Get("types", "onebig,a-underground,frequent,every18").Split(',');
            var aways = a.Get("away", "2,5,10").Split(',').Select(int.Parse).ToArray();
            int seeds = a.Int("seeds", 6), active = a.Int("active", 4);
            double pct = a.Dbl("percent", 0.93);
            BookingStyle = "balanced";
            Override(rig.World, a.Get("set", ""));
            Console.WriteLine("Breaks and comebacks: {0} years active, then {1} years silent; announce shows; four comeback gigs. {2} seeds, scenes {3}.",
                active, string.Join("/", aways), seeds, string.Join(",", scenes));
            Console.WriteLine("Before = fans when the band went quiet; at return: still fans (engaged + dormant), of them dormant; devoted kept; lost;");
            Console.WriteLine("woken = dormant fans the announcement woke; pent-up anticipation (0 to 1); first gig = attendance/capacity of the first comeback show (SO = most sold out). Medians.");
            Console.WriteLine();
            Console.WriteLine("{0,-8}{1,-15}{2,6}{3,9}{4,10}{5,9}{6,9}{7,8}{8,8}{9,8}{10,12}", "scene", "type", "away", "before", "still", "dormant", "devoted", "lost", "woken", "pentup", "first gig");
            foreach (var scene in scenes)
            foreach (var type in types)
            foreach (int away in aways)
            {
                var rows = Par.Seeds(seeds, seed => One(rig, scene, type, seed + 1, active, away, pct));
                int M(Func<Row, int> f) { var l = rows.Select(f).OrderBy(x => x).ToList(); return l[l.Count / 2]; }
                double MD(Func<Row, double> f) { var l = rows.Select(f).OrderBy(x => x).ToList(); return l[l.Count / 2]; }
                Console.WriteLine("{0,-8}{1,-15}{2,6}{3,9}{4,10}{5,9}{6,9}{7,8}{8,8}{9,8:0.00}{10,12}", scene, type, away + "y",
                    M(r => r.Before), M(r => r.Still) + " " + (100.0 * MD(r => r.Before == 0 ? 0 : r.Still / (double) r.Before)).ToString("0") + "%",
                    (100.0 * MD(r => r.Still == 0 ? 0 : r.Dormant / (double) r.Still)).ToString("0") + "%",
                    (100.0 * MD(r => r.DevotedBefore == 0 ? 0 : r.DevotedAfter / (double) r.DevotedBefore)).ToString("0") + "%",
                    M(r => r.Lost), M(r => r.Woken), MD(r => r.PentUp), M(r => r.FirstAtt) + "/" + M(r => r.FirstCap) + (rows.Count(r => r.FirstSold) * 2 > rows.Length ? " SO" : ""));
            }

            return 0;
        }

        sealed class Row
        {
            public int Before, DevotedBefore, Still, Dormant, DevotedAfter, Lost, Woken, FirstAtt, FirstCap;
            public double PentUp;
            public bool FirstSold;
        }

        static Row One(Rig rig, string scene, string type, int seed, int active, int away, double pct)
        {
            var run = Play(rig, scene, type, seed, active, pct);
            var p = run.P;
            var c = rig.Career;
            var row = new Row
            {
                Before = p.S.Fans.Values.Sum(f => f.Everywhere), DevotedBefore = p.S.Fans.Values.Sum(f => f.AllDevoted),
            };
            int lostBefore = p.S.Fans.Values.Sum(f => f.Lost + f.ElsewhereLost);
            // Silence: drop anything booked, then let the years pass.
            foreach (var b in p.S.Bookings.Where(b => b.Status == BookingStatus.Booked).ToList()) p.S = c.CancelBooking(p.S, b.Id).State;
            int end = p.S.Today.Day + away * 364;
            for (int i = 0; i < 20000 && p.S.Today.Day < end; i++) p.S = c.Continue(p.S).State;
            row.Still = p.S.Fans.Values.Sum(f => f.Everywhere);
            row.Dormant = p.S.Fans.Values.Sum(f => f.AllDormant);
            row.DevotedAfter = p.S.Fans.Values.Sum(f => f.AllDevoted);
            row.Lost = p.S.Fans.Values.Sum(f => f.Lost + f.ElsewhereLost) - lostBefore;
            // The comeback: announce shows, then four gigs.
            var ann = c.Announce(p.S, AnnouncementKind.Tour);
            p.S = ann.State;
            row.Woken = ann.Value.Woken;
            row.PentUp = ann.Value.Announcement.PentUp;
            int before = p.Log.Count(l => !l.Cancelled);
            p.Run(before + 4, Venues.Style("balanced"), run.A.Set);
            var first = p.Log.Where(l => !l.Cancelled).Skip(before).FirstOrDefault();
            if (first != null)
            {
                row.FirstAtt = first.Attendance;
                row.FirstCap = first.Capacity;
                row.FirstSold = first.SoldOut;
            }

            return row;
        }
    }
}
