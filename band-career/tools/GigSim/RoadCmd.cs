using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// The road (S5, 2026-12-21): CareerSim careers with a road policy on top. Each Monday the band answers its road offers,
    /// books its own tours, applies to festivals and asks acts, as the policy says. One table per scene, medians over seeds.
    /// </summary>
    static class RoadCmd
    {
        sealed class Track
        {
            public int MinFunds = int.MaxValue, ToursTried, ToursBooked, Applied, Asked;
            public string FirstAbroadYear = "-", FirstUsYear = "-";
        }

        sealed class Result
        {
            public string Scene, Policy;
            public int Seed;
            public Player P;
            public Track T;
            public int Gigs;
        }

        static readonly string[] Europe = { "paris", "brussels", "amsterdam", "cologne", "berlin", "hamburg", "copenhagen" };
        static readonly string[] America = { "new-york", "philadelphia", "washington-dc", "boston", "chicago", "detroit", "cleveland" };

        public static int Run(Rig rig, Dictionary<string, string> a)
        {
            var scenes = a.Get("scenes", "indie,punk,metal").Split(',');
            var policies = a.Get("policies", "home,offers,uk,europe,america,festivals,all").Split(',');
            string releases = a.Get("releases", "frequent");
            int years = a.Int("years", 8), seeds = a.Int("seeds", 8);
            string outPath = a.Get("out", null);

            var jobs = (from po in policies from sc in scenes from sd in Enumerable.Range(1, seeds) select (po, sc, sd)).ToList();
            var results = new Result[jobs.Count];
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int done = 0;
            System.Threading.Tasks.Parallel.For(0, jobs.Count, i =>
            {
                var (po, sc, sd) = jobs[i];
                var t = new Track();
                var (p, gigs) = CareerCmd.PlayWith(rig, sc, releases, sd, years, 0.93, pl => pl.AfterStep = (q, s) => Policy(rig, po, t, s));
                results[i] = new Result { Scene = sc, Policy = po, Seed = sd, P = p, T = t, Gigs = gigs };
                int n = System.Threading.Interlocked.Increment(ref done);
                if (n % Math.Max(1, jobs.Count / 10) == 0) Console.Error.WriteLine("  {0}/{1} careers, {2:0}s", n, jobs.Count, clock.Elapsed.TotalSeconds);
            });

            var sb = new StringBuilder();
            sb.AppendLine("# RoadSim " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            sb.AppendLine();
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} years, seeds 1..{1}, releases '{2}', {3} careers in {4:0}s. Medians over seeds unless marked; money in pounds.",
                years, seeds, releases, results.Length, clock.Elapsed.TotalSeconds));
            sb.AppendLine();
            sb.AppendLine("Columns: home/away/US fans at the end; funds at the end and the lowest point; gigs (away, abroad); own tours booked/tried and the median a tour made;");
            sb.AppendLine("support offers UK and US (accepted), promoter invites, festival sets, acts asked (yes), first year abroad and in America (median), best live standing.");
            foreach (var sc in scenes)
            {
                sb.AppendLine();
                sb.AppendLine("## " + sc);
                sb.AppendLine();
                sb.AppendLine("| policy | home | away | US | funds | low | gigs | away | abroad | tours | tour money | sup UK | sup US | invites | fests | asks | 1st abroad | 1st US | standing |");
                sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
                foreach (var po in policies)
                {
                    var rs = results.Where(r => r.Scene == sc && r.Policy == po).ToList();
                    sb.AppendLine("| " + po + " | " + string.Join(" | ", Row(rig, rs)) + " |");
                }
            }

            string text = sb.ToString();
            Console.WriteLine(text);
            if (outPath != null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)) ?? ".");
                File.WriteAllText(outPath, text);
                Console.Error.WriteLine("written to " + outPath);
            }

            return 0;
        }

        static IEnumerable<string> Row(Rig rig, List<Result> rs)
        {
            var w = rig.World;
            var c = rig.Career;
            string M(Func<Result, double> f) => Med(rs.Select(f));
            bool Away(GigRecord g) => w.IsAway(w.City.Find(g.VenueId));
            bool Abroad(GigRecord g) => w.Abroad(w.Where(w.City.Find(g.VenueId)));
            double Us(Result r) => r.P.S.FansAway.Where(kv => w.AllCities.FirstOrDefault(x => x.Id == kv.Key)?.Country == "US").Sum(kv => kv.Value.Values.Sum());
            int Offers(Result r, bool us, bool accepted) => r.P.S.RoadOffers.Count(o => o.Kind == RoadOfferKinds.Support && c.OfferAbroad(o) == us && (!accepted || o.Status == OfferStatus.Accepted));
            var tourMoney = rs.SelectMany(r => r.P.S.Tours.Where(t => t.Summed && !t.Name.StartsWith("Supporting")).Select(t => (double) c.TourSummary(r.P.S, t.Id).Money)).ToList();

            yield return M(r => r.P.S.Fans.Values.Sum(f => f.Total));
            yield return M(r => r.P.S.FansAway.Values.Sum(d => d.Values.Sum()));
            yield return M(Us);
            yield return M(r => r.P.S.Funds);
            yield return M(r => r.T.MinFunds == int.MaxValue ? r.P.S.Funds : r.T.MinFunds);
            yield return M(r => r.P.S.Gigs.Count);
            yield return M(r => r.P.S.Gigs.Count(Away));
            yield return M(r => r.P.S.Gigs.Count(Abroad));
            yield return M(r => r.T.ToursBooked) + "/" + M(r => r.T.ToursTried);
            yield return tourMoney.Count == 0 ? "-" : Med(tourMoney);
            yield return M(r => Offers(r, false, false)) + " (" + M(r => Offers(r, false, true)) + ")";
            yield return M(r => Offers(r, true, false)) + " (" + M(r => Offers(r, true, true)) + ")";
            yield return M(r => r.P.S.RoadOffers.Count(o => o.Kind == RoadOfferKinds.Invite));
            yield return M(r => r.P.S.FestivalHistory.Count);
            yield return M(r => r.P.S.ActAsks.Count) + " (" + M(r => r.P.S.ActAsks.Count(x => x.Yes)) + ")";
            yield return Med(rs.Select(r => r.T.FirstAbroadYear).Where(x => x != "-").Select(x => double.Parse(x, CultureInfo.InvariantCulture))) + " " + rs.Count(r => r.T.FirstAbroadYear != "-") + "/" + rs.Count;
            yield return Med(rs.Select(r => r.T.FirstUsYear).Where(x => x != "-").Select(x => double.Parse(x, CultureInfo.InvariantCulture))) + " " + rs.Count(r => r.T.FirstUsYear != "-") + "/" + rs.Count;
            yield return rs.Count == 0 ? "-" : Med(rs.Select(r => r.P.S.LiveStanding.Count == 0 ? 0 : r.P.S.LiveStanding.Values.Max() * 100)) + "%";
        }

        /// <summary>Mondays: what the band does on the road, by policy.</summary>
        static CareerState Policy(Rig rig, string policy, Track t, CareerState s)
        {
            var c = rig.Career;
            var w = rig.World;
            t.MinFunds = Math.Min(t.MinFunds, s.Funds);
            foreach (var g in s.Gigs.Skip(Math.Max(0, s.Gigs.Count - 3)))
            {
                var city = w.Where(w.City.Find(g.VenueId));
                if (t.FirstAbroadYear == "-" && w.Abroad(city)) t.FirstAbroadYear = (g.Date.Day / 364 + 1).ToString(CultureInfo.InvariantCulture);
                if (t.FirstUsYear == "-" && city?.Country == "US") t.FirstUsYear = (g.Date.Day / 364 + 1).ToString(CultureInfo.InvariantCulture);
            }

            if (s.Today.Day % 7 != 0) return s;
            bool all = policy == "all";

            // Offers: the home policy turns every one down; everything else says yes.
            foreach (var o in c.OpenRoadOffers(s).ToList())
                s = policy == "home" ? c.DeclineRoadOffer(s, o.Id).State : c.AcceptRoadOffer(s, o.Id).State;
            if (policy == "home" || policy == "offers") return s;

            int day = s.Today.Day;
            // Own tours: the UK every four months; Europe and America once a year, America only with money in the bank.
            if ((policy == "uk" || policy == "europe" || policy == "america" || all) && day % 119 == 7 * 4 && s.Gigs.Count >= 8)
                s = Tour(rig, t, s, UkRoute(rig, s));
            if ((policy == "europe" || all) && day % 364 == 7 * 20 && day >= 364)
                s = Tour(rig, t, s, Route(rig, s, Europe, c2 => c2.Country != null && c2.Country != "GB" && c2.Country != "IE" && c2.Country != "US" && c2.Country != "IL"));
            if ((policy == "america" || all) && day % 364 == 7 * 30 && day >= 364 * 2 && s.Funds >= 8000)
                s = Tour(rig, t, s, Route(rig, s, America, c2 => c2.Country == "US"));

            // Festivals: three applications each January, the home country first.
            if ((policy == "festivals" || all) && s.Today.Calendar.Month == 1 && s.Today.Calendar.Day <= 7)
            {
                var home = w.City.Country ?? "GB";
                foreach (var f in w.Festivals.OrderBy(f => f.Country == home ? 0 : 1).ThenBy(f => f.Id, StringComparer.Ordinal))
                {
                    if (t.Applied >= 3 * (day / 364 + 1)) break;
                    if (c.CantApply(s, f.Id) != null) continue;
                    var o = c.ApplyToFestival(s, f.Id);
                    s = o.State;
                    t.Applied++;
                }
            }

            // Acts: one ask a month.
            if (all && day % 28 == 0)
            {
                var act = c.AskableActs(s).FirstOrDefault(x => x.Problem == null);
                if (act != null)
                {
                    s = c.AskAct(s, act.Key).State;
                    t.Asked++;
                }
            }

            return s;
        }

        static List<string> UkRoute(Rig rig, CareerState s) =>
            Route(rig, s, new[] { "manchester", "leeds", "glasgow", "birmingham", "bristol", "nottingham" }, c => (c.Country ?? "GB") == (rig.World.City.Country ?? "GB"));

        /// <summary>Up to six cities: where the band has fans first, then the usual ones, in a sensible order (nearest next).</summary>
        static List<string> Route(Rig rig, CareerState s, string[] usual, Func<CityDef, bool> inLand)
        {
            var w = rig.World;
            var pool = w.City.Elsewhere.Where(inLand).ToList();
            var picks = pool.Select(c => (c, fans: w.Scenes.Sum(x => Career.FansIn(s, c.Id, x.Id))))
                .Where(x => x.fans >= 20).OrderByDescending(x => x.fans).ThenBy(x => x.c.Id, StringComparer.Ordinal).Select(x => x.c).Take(6).ToList();
            foreach (var id in usual)
            {
                if (picks.Count >= 5) break;
                var c = pool.FirstOrDefault(x => x.Id == id);
                if (c != null && !picks.Contains(c)) picks.Add(c);
            }

            if (picks.Count == 0) return new List<string>();
            var ordered = new List<CityDef> { picks.OrderBy(c => w.RoadKm(w.City, c)).First() };
            while (ordered.Count < picks.Count)
                ordered.Add(picks.Where(c => !ordered.Contains(c)).OrderBy(c => w.RoadKm(ordered[ordered.Count - 1], c)).First());
            return ordered.Select(c => c.Id).ToList();
        }

        static CareerState Tour(Rig rig, Track t, CareerState s, List<string> route)
        {
            if (route.Count < Career.TourMinDates) return s;
            t.ToursTried++;
            foreach (int lead in new[] { 45, 60, 90, 120, 160 })
            {
                var o = rig.Career.BookTour(s, s.Today.AddDays(lead), route, true);
                if (!o.Value.Booked) continue;
                t.ToursBooked++;
                return o.State;
            }

            return s;
        }

        static string Med(IEnumerable<double> xs)
        {
            var l = xs.OrderBy(x => x).ToList();
            if (l.Count == 0) return "-";
            double m = l[l.Count / 2];
            return Math.Abs(m) >= 10000 ? (m / 1000).ToString("0", CultureInfo.InvariantCulture) + "k" : m.ToString("0", CultureInfo.InvariantCulture);
        }
    }
}
