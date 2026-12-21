using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// MONEY session 2 (12-16): how money plays out in a few careers, straight from the ledger. Cash at the end of every
    /// quarter, income and spending by kind per year, and the gigs by deal (self-promoted against promoter-backed).
    /// Small on purpose: a check per step, not the full CareerSim money report (T133).
    ///   money [--scenes indie,punk] [--strategies frequent,debut] [--seeds 2] [--years 2] [--gigs weekly] [--promoter auto]
    /// </summary>
    static partial class CareerCmd
    {
        public static int Money_(Rig rig, Dictionary<string, string> a)
        {
            var scenes = a.Get("scenes", "indie,punk").Split(',');
            var strategies = ExpandStrategies(a.Get("strategies", "frequent,debut"));
            int years = a.Int("years", 2);
            int seeds = a.Int("seeds", 2);
            double pct = a.Dbl("percent", 0.93);
            GigPattern = a.Get("gigs", "weekly");
            BookingStyle = a.Get("booking", "balanced");
            Override(rig.World, a.Get("set", ""));
            var jobs = (from st in strategies from sc in scenes from sd in Enumerable.Range(1, seeds) select (st, sc, sd)).ToList();
            var results = new Run[jobs.Count];
            // One career at a time: these are small and the Mac runs other things.
            for (int i = 0; i < jobs.Count; i++) results[i] = Play(rig, jobs[i].sc, jobs[i].st, jobs[i].sd, years, pct);

            Console.WriteLine("Money: {0} years, gigs {1}, booking {2}, promoter {3}, seeds 1..{4}", years, GigPattern, BookingStyle, Player.DefPromoterMode, seeds);
            Console.WriteLine();
            Console.WriteLine("Funds at the end of each quarter (reservations not taken off), pounds; home/basic = songs recorded at each level:");
            Console.Write("{0,-28}", "career");
            for (int q = 1; q <= years * 4; q++) Console.Write("{0,8}", "Q" + q);
            Console.WriteLine("{0,8}{1,6}{2,6}", "fans", "rec", "rel");
            foreach (var r in results)
            {
                var s = r.P.S;
                Console.Write("{0,-28}", r.Strategy + " " + r.Scene + " s" + r.Seed);
                for (int q = 1; q <= years * 4; q++)
                {
                    var end = s.StartedOn.AddDays(q * 91);
                    Console.Write("{0,8}", s.Ledger.Where(e => e.Date <= end).Sum(e => e.Amount));
                }

                Console.WriteLine("{0,8}{1,6}{2,6}  home {3} basic {4}", r.P.Fans, s.Recordings.Count, s.Releases.Count,
                    s.Recordings.Count(x => x.Studio == StudioLevel.Home), s.Recordings.Count(x => x.Studio == StudioLevel.Basic));
            }

            Console.WriteLine();
            Console.WriteLine("Per year, all careers together (average per career), pounds:");
            var kinds = results.SelectMany(r => r.P.S.Ledger).Select(e => e.Kind).Where(k => k != LedgerKinds.Start && k != "test").Distinct().OrderBy(k => k).ToList();
            Console.Write("{0,-16}", "kind");
            for (int y = 1; y <= years; y++) Console.Write("{0,10}", "year " + y);
            Console.WriteLine();
            foreach (var k in kinds)
            {
                Console.Write("{0,-16}", k);
                for (int y = 1; y <= years; y++)
                {
                    double sum = results.Average(r => r.P.S.Ledger.Where(e => e.Kind == k && YearOf(r.P.S, e.Date) == y).Sum(e => e.Amount));
                    Console.Write("{0,10:0}", sum);
                }

                Console.WriteLine();
            }

            Console.WriteLine();
            Console.WriteLine("Gigs by deal (rooms of 400+ only show a choice): count, average and worst night (fee + merch - costs).");
            Console.WriteLine("{0,-12}{1,5}{2,7}{3,10}{4,10}{5,10}{6,10}", "deal", "tier", "gigs", "avg net", "worst", "best", "avg crowd");
            var nights = results.SelectMany(r => r.P.S.Bookings.Where(b => b.Status == BookingStatus.Played && b.Deal != null).Select(b => (r, b))).ToList();
            foreach (var g in nights.GroupBy(x => (x.b.Deal.Kind, rig.World.City.Venue(x.b.VenueId).Tier)).OrderBy(g => g.Key.Tier).ThenBy(g => g.Key.Kind))
            {
                var nets = g.Select(x => x.r.P.S.Ledger.Where(e => e.BookingId == x.b.Id).Sum(e => e.Amount)).ToList();
                var crowd = g.Select(x => x.r.P.S.Gigs.FirstOrDefault(gr => gr.BookingId == x.b.Id)?.Attendance ?? 0).ToList();
                Console.WriteLine("{0,-12}{1,5}{2,7}{3,10:0}{4,10}{5,10}{6,10:0}", g.Key.Kind, g.Key.Tier, nets.Count, nets.Average(), nets.Min(), nets.Max(), crowd.Average());
            }

            return 0;
        }

        static int YearOf(CareerState s, GameDate d) => d.DaysSince(s.StartedOn) / 364 + 1;
    }
}
