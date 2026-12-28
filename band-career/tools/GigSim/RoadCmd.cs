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
            // When each plan is next due (RoadSim 12-21: these were exact days, which a Continue that jumps past them missed).
            public int LastWeek = -1, NextUk = 28, NextEurope = 364 + 140, NextUs = 728 + 210, NextAsk = 28, FestYear = -1;
            public string FirstAbroadYear = "-", FirstUsYear = "-";
            // Progression (12-21): the band at the end of each year, and when its first offer abroad and in America came.
            public List<(double fans, double away, double funds)> Years = new List<(double, double, double)>();
            public Offer1 FirstAbroadOffer, FirstUsOffer;
            /// <summary>Fans in all -> the career year the band first had that many (Yaniv's pace targets, 12-21).</summary>
            public Dictionary<int, double> FanMarks = new Dictionary<int, double>();
            public double RecordsCounted;
            /// <summary>New fans each year by source: gigs, festival sets, records.</summary>
            public List<(double gigs, double fests, double records)> Sources = new List<(double, double, double)>();
        }

        /// <summary>The band when an offer first came: the year (fraction), what kind, its fans in all and in that place, its best record so far.</summary>
        sealed class Offer1
        {
            public double Year, Fans, There, BestReview, BestPeak;
            public string Kind;
        }

        /// <summary>The numbers the report needs from one finished career; the career itself is let go at once (memory).</summary>
        sealed class Result
        {
            public string Scene, Policy;
            public int Seed;
            public double Home, Away, Us, Funds, Low, Gigs, GigsAway, GigsAbroad, ToursBooked, ToursTried;
            public double SupUk, SupUkYes, SupUs, SupUsYes, Invites, Fests, Asks, AsksYes, Standing, Proven, NetHome, NetAway, Live, Records, WorstTour;
            public List<double> TourMoney;
            public List<double> TourVsForecast, FirstVsForecast; // own tours (and first tours in a land): crowd / the planner's expected crowd
            public string FirstAbroadYear, FirstUsYear;
            public Dictionary<string, double> ByKind;
            /// <summary>T175: achievement id -> the career year it was earned in.</summary>
            public Dictionary<string, double> Earned;
            public List<(double fans, double away, double funds)> Years;
            public Offer1 FirstAbroadOffer, FirstUsOffer;
            public Dictionary<string, int> Stages;
            public Dictionary<int, double> FanMarks;
            /// <summary>Year 1, own gigs (not festivals): gigs, crowd in all, new fans won.</summary>
            public double Y1Gigs, Y1Crowd, Y1New;
            public List<(double gigs, double fests, double records)> Sources;
            /// <summary>Career year of the first set, main-stage set and headline at any festival and at a major one (40,000+ a day).</summary>
            public double FestAny = double.NaN, FestMain = double.NaN, FestHead = double.NaN, MajorAny = double.NaN, MajorMain = double.NaN, MajorHead = double.NaN;
            public double RecordsAfterPromo;
            /// <summary>T176: songs that caught on (hot in two channels at once), and the career year of the first.</summary>
            public int CaughtOn;
            /// <summary>T174 at the end: share of all fans in the home country (home city + placed at home), and the record fans spread abroad.</summary>
            public double HomeShare, AbroadFans;
            public double FirstCatch = double.NaN;
        }

        static Result Summarize(Rig rig, string sc, string po, int sd, Player p, Track t)
        {
            var w = rig.World;
            var c = rig.Career;
            var s = p.S;
            bool Away(GigRecord g) => w.IsAway(w.City.Find(g.VenueId));
            bool Abroad(GigRecord g) => w.Abroad(w.Where(w.City.Find(g.VenueId)));
            int Offers(bool us, bool accepted) => s.RoadOffers.Count(o => o.Kind == RoadOfferKinds.Support && c.OfferAbroad(o) == us && (!accepted || o.Status == OfferStatus.Accepted));
            var res = new Result
            {
                Scene = sc, Policy = po, Seed = sd,
                Home = s.Fans.Values.Sum(f => f.Total),
                Away = s.FansAway.Values.Sum(d => d.Values.Sum()),
                Us = s.FansAway.Where(kv => w.AllCities.FirstOrDefault(x => x.Id == kv.Key)?.Country == "US").Sum(kv => kv.Value.Values.Sum()),
                Funds = s.Funds,
                Low = t.MinFunds == int.MaxValue ? s.Funds : t.MinFunds,
                Gigs = s.Gigs.Count, GigsAway = s.Gigs.Count(Away), GigsAbroad = s.Gigs.Count(Abroad),
                ToursBooked = t.ToursBooked, ToursTried = t.ToursTried,
                TourMoney = s.Tours.Where(x => x.Summed && !x.Name.StartsWith("Supporting")).Select(x => (double) c.TourSummary(s, x.Id).Money).ToList(),
                TourVsForecast = s.Tours.Where(x => x.Summed && x.Forecast != null && x.Forecast.Values.Sum() > 0).Select(x => c.TourSummary(s, x.Id).Crowd / (double) x.Forecast.Values.Sum()).ToList(),
                FirstVsForecast = s.Tours.Where(x => x.Summed && x.Forecast != null && x.Forecast.Values.Sum() > 0).Where(x =>
                {
                    var b0 = s.Bookings.FirstOrDefault(b => b.Id == x.BookingIds.FirstOrDefault());
                    var land = b0 == null ? null : w.LandOf(w.Where(w.City.Find(b0.VenueId)));
                    return land != null && land != w.LandOf(w.City) && !s.Gigs.Any(g => g.Date < x.First && w.LandOf(w.Where(w.City.Find(g.VenueId))) == land);
                }).Select(x => c.TourSummary(s, x.Id).Crowd / (double) x.Forecast.Values.Sum()).ToList(),
                SupUk = Offers(false, false), SupUkYes = Offers(false, true), SupUs = Offers(true, false), SupUsYes = Offers(true, true),
                Invites = s.RoadOffers.Count(o => o.Kind == RoadOfferKinds.Invite),
                Fests = s.FestivalHistory.Count,
                Asks = s.ActAsks.Count, AsksYes = s.ActAsks.Count(x => x.Yes),
                Standing = s.LiveStanding.Where(kv => kv.Key != w.City.Id).Select(kv => kv.Value * 100).DefaultIfEmpty(0).Max(),
                Proven = s.LiveStanding.Count(kv => kv.Key != w.City.Id && kv.Value >= 0.6),
                FirstAbroadYear = t.FirstAbroadYear, FirstUsYear = t.FirstUsYear,
                // Yaniv's questions (12-21): is home or away the better night late on, records against the road, the worst tour.
                NetHome = s.Gigs.Where(g => g.Date.Day > s.Today.Day - 728 && !Away(g)).Select(g => (double) (g.Fee + g.Merch - g.Costs)).DefaultIfEmpty(0).Average(),
                NetAway = s.Gigs.Where(g => g.Date.Day > s.Today.Day - 728 && Away(g)).Select(g => (double) (g.Fee + g.Merch - g.Costs)).DefaultIfEmpty(double.NaN).Average(),
                Live = s.Ledger.Where(e => e.Kind == LedgerKinds.GigFee || e.Kind == LedgerKinds.Merch || e.Kind == LedgerKinds.GigCosts).Sum(e => (double) e.Amount),
                Records = s.Ledger.Where(e => e.Kind == LedgerKinds.Streaming || e.Kind == LedgerKinds.DirectSales || e.Kind == LedgerKinds.Recording).Sum(e => (double) e.Amount),
                WorstTour = s.Tours.Where(x => x.Summed && !x.Name.StartsWith("Supporting")).Select(x => (double) c.TourSummary(s, x.Id).Money).DefaultIfEmpty(double.NaN).Min(),
                ByKind = s.Ledger.GroupBy(e => e.Kind).ToDictionary(g => g.Key, g => (double) g.Sum(e => (long) e.Amount)),
                Earned = (s.Achievements?.Earned ?? new List<EarnedAchievement>()).ToDictionary(e => e.Id, e => e.Date.DaysSince(s.StartedOn) / 365.25),
                Years = t.Years, FirstAbroadOffer = t.FirstAbroadOffer, FirstUsOffer = t.FirstUsOffer, FanMarks = t.FanMarks, Sources = t.Sources,
                Stages = s.FestivalHistory.GroupBy(h => w.Festival(h.FestivalId)?.Stage(h.StageId)?.Kind ?? "?").ToDictionary(g => g.Key, g => g.Count()),
                RecordsAfterPromo = s.Ledger.Where(e => e.Kind == LedgerKinds.Streaming || e.Kind == LedgerKinds.DirectSales || e.Kind == LedgerKinds.Recording || e.Kind == LedgerKinds.Promotion).Sum(e => (double) e.Amount),
            };
            double Yr(GameDate d) => d.DaysSince(s.StartedOn) / 365.25;
            var fg = new HashSet<int>(s.FestivalHistory.Select(h => h.GigId));
            var y1 = s.Gigs.Where(g => Yr(g.Date) < 1 && !fg.Contains(g.Id)).ToList();
            res.Y1Gigs = y1.Count;
            res.Y1Crowd = y1.Sum(g => (double) g.Attendance);
            res.Y1New = y1.Sum(g => (double) g.NewFans);
            var catches = s.Recordings.SelectMany(r => r.Moments.Where(m => m.Kind == RecordingMomentKind.CatchingOn)).Select(m => Yr(m.Date)).OrderBy(x => x).ToList();
            res.CaughtOn = catches.Count;
            double every = s.Fans.Values.Sum(f => (double) f.Everywhere);
            res.HomeShare = every <= 0 ? 0 : s.Fans.Values.Sum(f => f.Total + f.ElsewhereTotal * f.HomeShare) / every;
            res.AbroadFans = s.Fans.Values.Sum(f => f.ElsewhereTotal * (1 - f.HomeShare)) + s.FansAway.Where(kv => rig.World.Abroad(rig.World.AllCities.First(c => c.Id == kv.Key))).Sum(kv => kv.Value.Values.Sum());
            if (catches.Count > 0) res.FirstCatch = catches[0];
            foreach (var h in s.FestivalHistory.OrderBy(h => h.Date.Day))
            {
                var f = w.Festival(h.FestivalId);
                bool major = f != null && f.DailyAttendance >= MajorFestival;
                bool main = f?.Stage(h.StageId)?.Kind == "main";
                bool head = s.Gigs.FirstOrDefault(g => g.Id == h.GigId) is GigRecord gr && s.Bookings.FirstOrDefault(b => b.Id == gr.BookingId)?.Headline == true;
                double y = Yr(h.Date);
                if (double.IsNaN(res.FestAny)) res.FestAny = y;
                if (main && double.IsNaN(res.FestMain)) res.FestMain = y;
                if (head && double.IsNaN(res.FestHead)) res.FestHead = y;
                if (major && double.IsNaN(res.MajorAny)) res.MajorAny = y;
                if (major && main && double.IsNaN(res.MajorMain)) res.MajorMain = y;
                if (major && head && double.IsNaN(res.MajorHead)) res.MajorHead = y;
            }

            return res;
        }

        /// <summary>
        /// T169 (Yaniv 12-21): sim bands with personalities, so the game is balanced across ways of being a musician, not one
        /// optimal strategy. Each is a release pattern, a road policy and how the band spends: studio budget (ProShare: the most of
        /// its money a professional session may take), record promotion (share of its money behind each record), show promotion,
        /// how often it gigs at home and how it books. Use their names as --policies (or --policies people for all seven).
        /// </summary>
        sealed class Persona
        {
            public string Releases, Road;
            public Action<Player> Setup;
        }

        static readonly Dictionary<string, Persona> Personas = new Dictionary<string, Persona>
        {
            ["touring"] = new Persona { Releases = "c-24m", Road = "all", Setup = p => { p.GapDays = 4; p.BookingStyle = "ambitious"; p.ProShare = 0; p.PromoPerFan = 0.3; p.RecordPromo = 0.03; p.ShowPromo = 0.05; } },
            ["studio"] = new Persona { Releases = "every18", Road = "offers", Setup = p => { p.GapDays = 14; p.BookingStyle = "conservative"; p.ProShare = 0.8; p.PromoPerFan = 1.0; p.RecordPromo = 0.15; p.ShowPromo = 0; } },
            ["commercial"] = new Persona { Releases = "q7-catchy", Road = "festivals", Setup = p => { p.GapDays = 7; p.BookingStyle = "ambitious"; p.ProShare = 0.5; p.PromoPerFan = 2.0; p.RecordPromo = 0.25; p.Smart = true; p.ShowPromo = 0.1; } },
            ["adventurous"] = new Persona { Releases = "a-reinvention", Road = "europe", Setup = p => { p.GapDays = 10; p.BookingStyle = "balanced"; p.ProShare = 0.4; p.PromoPerFan = 0.7; p.RecordPromo = 0.08; p.ShowPromo = 0.02; } },
            ["cautious"] = new Persona { Releases = "every18", Road = "offers", Setup = p => { p.GapDays = 10; p.BookingStyle = "conservative"; p.PromoterMode = "always"; p.ProShare = 0.1; p.PromoPerFan = 0.3; p.RecordPromo = 0.02; p.ShowPromo = 0; } },
            ["parttime"] = new Persona { Releases = "a-inconsistent", Road = "home", Setup = p => { p.GigPattern = "monthly"; p.BookingStyle = "conservative"; p.ProShare = 0.1; p.PromoPerFan = 0.3; p.RecordPromo = 0.03; p.ShowPromo = 0; } },
            // 12-21: paced like a person playing (Daytrip's first year: a gig every twelve days or so, mostly at home, a single a
            // quarter, little promotion, offers taken as they come). The pace targets are tuned against this one.
            ["player"] = new Persona { Releases = "every18", Road = "offers", Setup = p => { p.GapDays = 12; p.BookingStyle = "balanced"; p.ProShare = 0.2; p.PromoPerFan = 0.3; p.RecordPromo = 0.03; p.ShowPromo = 0; } },
            ["balanced"] = new Persona { Releases = "every18", Road = "all", Setup = p => { p.GapDays = 7; p.BookingStyle = "balanced"; p.ProShare = 0.3; p.PromoPerFan = 1.0; p.RecordPromo = 0.1; p.Smart = true; p.ShowPromo = 0.05; } },
        };

        /// <summary>A persona, or "persona*N" (T174 value tests): the same band with N times its promotion (0 = none at all).</summary>
        static (string releases, string road, Action<Player> setup) Who(string policy, string releases)
        {
            // T174: "@long" buys campaigns for 13 weeks, "@abroad" sends big press and national pushes multinational.
            int at = policy.IndexOf('@');
            if (at > 0)
            {
                var flags = policy.Substring(at + 1).Split('@');
                var inner = Who(policy.Substring(0, at), releases);
                return (inner.releases, inner.road, p =>
                {
                    inner.setup?.Invoke(p);
                    if (flags.Contains("long")) p.CampaignWeeks = 13;
                    if (flags.Contains("abroad")) p.AbroadFrom = 3000;
                });
            }

            int star = policy.IndexOf('*');
            if (star > 0 && Personas.TryGetValue(policy.Substring(0, star), out var b))
            {
                double k = double.Parse(policy.Substring(star + 1), System.Globalization.CultureInfo.InvariantCulture);
                return (b.Releases, b.Road, p => { b.Setup(p); p.RecordPromo *= k; p.PromoPerFan *= k; p.ShowPromo *= k; if (k == 0) p.RecordPromo = 0; });
            }

            return Personas.TryGetValue(policy, out var x) ? (x.Releases, x.Road, x.Setup) : (releases, policy, null);
        }

        static readonly string[] Europe = { "paris", "brussels", "amsterdam", "cologne", "berlin", "hamburg", "copenhagen" };
        static readonly string[] America = { "new-york", "philadelphia", "washington-dc", "boston", "chicago", "detroit", "cleveland" };

        public static int Run(Rig rig, Dictionary<string, string> a)
        {
            CareerCmd.Override(rig.World, a.Get("set", "")); // a tuning run without rebuilding
            var scenes = a.Get("scenes", "indie,punk,metal").Split(',');
            var policies = a.Get("policies", "home,offers,uk,europe,america,festivals,all").Replace("people", string.Join(",", Personas.Keys)).Split(',');
            string releases = a.Get("releases", "frequent");
            int years = a.Int("years", 8), seeds = a.Int("seeds", 8);
            string outPath = a.Get("out", null);

            // --why: one career only; the crowd breakdown of its last few home gigs at the biggest tier it reached (tuning).
            if (a.Get("why", null) != null)
            {
                var t1 = new Track();
                int sd1 = seeds;
                var who1 = Who(policies[0], releases);
                var sources = new Dictionary<string, double>();
                Listening.FanSources = (k, v) => sources[k] = (sources.TryGetValue(k, out var x) ? x : 0) + v;
                var (p1, _) = CareerCmd.PlayWith(rig, scenes[0], who1.releases, sd1, years, 0.93, pl => { who1.setup?.Invoke(pl); pl.AfterStep = (q, s) => Policy(rig, who1.road, t1, s); });
                Listening.FanSources = null;
                var w1 = rig.World;
                Console.WriteLine("record fans by source: " + string.Join(", ", sources.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + " " + (int) kv.Value))
                                  + "; gigs " + p1.S.Gigs.Sum(g => g.NewFans));
                var home = p1.S.Gigs.Where(g => !w1.IsAway(w1.City.Find(g.VenueId))).ToList();
                int top = home.Max(g => w1.City.Find(g.VenueId)?.Tier ?? 0);
                var fansNow = p1.S.Fans.Values.Sum(f => f.Total);
                // Every release's reviews: publication, verdict (0..1) and the band a player reads (12-21 review check).
                foreach (var rel in p1.S.Releases.OrderBy(r => r.Date.Day))
                {
                    var revs = p1.S.Press.SelectMany(kv => kv.Value.Reviews.Where(r => r.ReleaseId == rel.Id).Select(r => (pub: kv.Key, r))).ToList();
                    Console.WriteLine("release " + rel.Kind + " '" + rel.Title + "' day " + rel.Date.Day + ": " + revs.Count + " reviews  "
                        + string.Join(", ", revs.OrderByDescending(x => x.r.Verdict).Select(x => x.pub + " " + x.r.Verdict.ToString("0.00", CultureInfo.InvariantCulture) + " " + PressWeek.Band(w1.Tuning.Album.Press, x.r.Verdict))));
                }
                // Each publication's chance on the first album now, in parts (12-21 press coverage check).
                var first = p1.S.Releases.Where(r => r.Kind == ReleaseKind.Album).OrderBy(r => r.Date.Day).FirstOrDefault();
                if (first != null)
                {
                    Console.WriteLine("buzz " + p1.S.Buzz.ToString("0.00", CultureInfo.InvariantCulture) + ", fans by scene " + string.Join(", ", p1.S.Fans.Where(kv => kv.Value.Everywhere > 0).Select(kv => kv.Key + " " + kv.Value.Everywhere)));
                    foreach (var pub in w1.Publications)
                    {
                        var ch = rig.Career.ReviewChance(p1.S, first.Id, pub.Id);
                        Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "  {0,-18} chance {1:0.00} rel {2:0.00} interest {3:0.00} taste {4:0.00} threshold {5:0.00} share {6:0.00}",
                            pub.Id, ch.Chance, ch.Relevance, ch.Interest, ch.Taste, ch.Threshold, PressWeek.SceneShare(p1.S, pub)));
                    }
                }
                // T176: each released song's pull per channel and where it was first picked up.
                foreach (var r in p1.S.Recordings.Where(r => r.ReleasedOn.HasValue && r.Moments.Count > 0))
                {
                    var firstPick = r.Moments.FirstOrDefault(m => m.Kind == RecordingMomentKind.Spark || m.Kind == RecordingMomentKind.RadioAdded || m.Kind == RecordingMomentKind.SungBack);
                    Console.WriteLine("  song " + r.SongKey + ": radio " + Heat.Affinity(w1, p1.S, r, Heat.Radio).ToString("0.00", CultureInfo.InvariantCulture)
                                      + " playlists " + Heat.Affinity(w1, p1.S, r, Heat.Playlists).ToString("0.00", CultureInfo.InvariantCulture)
                                      + " press " + Heat.Affinity(w1, p1.S, r, Heat.Press).ToString("0.00", CultureInfo.InvariantCulture)
                                      + " live " + Heat.Affinity(w1, p1.S, r, Heat.Live).ToString("0.00", CultureInfo.InvariantCulture)
                                      + "; first pickup " + (firstPick?.Kind.ToString() ?? "-") + (r.Moments.Any(m => m.Kind == RecordingMomentKind.CatchingOn) ? ", caught on" : ""));
                }
                foreach (var g in p1.S.Gigs.Take(16))
                {
                    var v = w1.City.Find(g.VenueId);
                    Console.WriteLine("  gig day " + g.Date.Day + " " + g.VenueId + " tier " + (v?.Tier ?? 0) + " cap " + g.Capacity + ": crowd " + g.Attendance + ", new fans " + g.NewFans + ", reaction " + g.Reaction.ToString("0.00", CultureInfo.InvariantCulture));
                }
                Console.WriteLine("fans " + fansNow + ", home gigs " + home.Count + ", in the last year " + home.Count(g => g.Date.Day > p1.S.Today.Day - 365) + ", top tier " + top);
                foreach (var g in home.Where(g => g.Date.Day > p1.S.Today.Day - 365).GroupBy(g => w1.City.Find(g.VenueId)?.Tier ?? 0).OrderBy(x => x.Key))
                    Console.WriteLine("  last year, tier " + g.Key + ": " + g.Count() + " gigs, avg crowd " + (int) g.Average(x => x.Attendance) + ", avg fee " + (int) g.Average(x => x.Fee) + ", costs " + (int) g.Average(x => x.Costs) + ", merch " + (int) g.Average(x => x.Merch));
                // T170: every own tour, night by night: forecast against the crowd, and where the money went.
                foreach (var tour in p1.S.Tours.Where(x => x.Summed && !x.Name.StartsWith("Supporting")))
                {
                    var sum = rig.Career.TourSummary(p1.S, tour.Id);
                    Console.WriteLine("tour '" + tour.Name + "': " + sum.Nights.Count + " nights, crowd " + sum.Crowd + " of " + sum.Capacity + ", money " + sum.Money + (sum.Expected.HasValue ? ", expected " + sum.Expected : ""));
                    foreach (var n in sum.Nights)
                        Console.WriteLine("    " + n.Gig.Date.Calendar.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " " + n.City?.Id + " " + n.Venue?.Id + " cap " + n.Venue?.Capacity + ": forecast " + (n.Forecast?.ToString() ?? "-") + ", crowd " + n.Gig.Attendance
                                          + ", fee " + n.Gig.Fee + ", costs " + n.Gig.Costs + ", merch " + n.Gig.Merch + " = " + n.Money);
                }

                var venue = w1.City.Find(home.Last(g => (w1.City.Find(g.VenueId)?.Tier ?? 0) == top).VenueId);
                var crowd = Attendance.Compute(w1, p1.S, venue, p1.S.Today.AddDays(7), true);
                Console.WriteLine("next week at " + venue.Id + " (cap " + venue.Capacity + "):");
                Console.WriteLine(crowd.Breakdown);
                return 0;
            }

            var jobs = (from po in policies from sc in scenes from sd in Enumerable.Range(1, seeds) select (po, sc, sd)).ToList();
            var results = new Result[jobs.Count];
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int done = 0;
            string Report()
            {
                var sb = new StringBuilder();
                sb.AppendLine("# RoadSim " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                sb.AppendLine();
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} years, seeds 1..{1}, releases '{2}', {3} careers in {4:0}s. Medians over seeds unless marked; money in pounds.",
                    years, seeds, releases, results.Count(r => r != null) + "/" + results.Length, clock.Elapsed.TotalSeconds));
                sb.AppendLine();
                sb.AppendLine("Columns: home/away/US fans at the end; funds at the end and the lowest point; gigs (away, abroad); own tours booked/tried and the median a tour made;");
                sb.AppendLine("support offers UK and US (accepted), promoter invites, festival sets, acts asked (yes), first year abroad and in America (median), best live standing away from home (cities at 60%+, \"a proven live act\").");
                foreach (var sc in scenes)
                {
                    sb.AppendLine();
                    sb.AppendLine("## " + sc);
                    sb.AppendLine();
                    sb.AppendLine("| policy | home | away | US | funds | low | gigs | away | abroad | tours | tour money | sup UK | sup US | invites | fests | asks | 1st abroad | 1st US | standing away (proven cities) |");
                    sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
                    foreach (var po in policies)
                    {
                        var rs = results.Where(r => r != null && r.Scene == sc && r.Policy == po).ToList();
                        sb.AppendLine("| " + po + " | " + string.Join(" | ", Row(rs)) + " |");
                    }
                }

                // Where the money came from and went: the whole career, median per kind over scenes and seeds, by policy.
                var kinds = results.Where(r => r != null).SelectMany(r => r.ByKind.Keys).Distinct().OrderBy(k => k, StringComparer.Ordinal).ToList();
                sb.AppendLine();
                sb.AppendLine("## Yaniv's questions (12-21)");
                sb.AppendLine();
                sb.AppendLine("Per policy over scenes and seeds: median net a night (fee + merch - costs) at home and away in the last two years; median live and record money");
                sb.AppendLine("over the career (records = streaming + direct sales - recording); careers where records made more than the road; the worst own tour and how many lost money.");
                sb.AppendLine();
                sb.AppendLine("| policy | night home | night away | live | records | records > live | records after promotion | still > live | worst tour | tours that lost | tours 20%+ under forecast | 20%+ over | first tour in a land: 20%+ under | over |");
                sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
                foreach (var po in policies)
                {
                    var rs = results.Where(r => r != null && r.Policy == po).ToList();
                    if (rs.Count == 0) { sb.AppendLine("| " + po + " | - | - | - | - | - | - | - | - | - | - | - | - | - |"); continue; }
                    var away = rs.Where(r => !double.IsNaN(r.NetAway)).ToList();
                    var worst = rs.Where(r => !double.IsNaN(r.WorstTour)).ToList();
                    sb.AppendLine("| " + po + " | " + Med(rs.Select(r => r.NetHome)) + " | " + (away.Count == 0 ? "-" : Med(away.Select(r => r.NetAway))) + " | " + Med(rs.Select(r => r.Live)) + " | " + Med(rs.Select(r => r.Records))
                                  + " | " + rs.Count(r => r.Records > r.Live) + "/" + rs.Count + " | " + Med(rs.Select(r => r.RecordsAfterPromo)) + " | " + rs.Count(r => r.RecordsAfterPromo > r.Live) + "/" + rs.Count + " | " + (worst.Count == 0 ? "-" : Med(new[] { worst.Min(r => r.WorstTour) })) + " | "
                                  + rs.Sum(r => r.TourMoney.Count(m => m < 0)) + "/" + rs.Sum(r => r.TourMoney.Count) + " | "
                                  + rs.Sum(r => r.TourVsForecast.Count(v => v < 0.8)) + "/" + rs.Sum(r => r.TourVsForecast.Count) + " | " + rs.Sum(r => r.TourVsForecast.Count(v => v > 1.2))
                                  + " | " + rs.Sum(r => r.FirstVsForecast.Count(v => v < 0.8)) + "/" + rs.Sum(r => r.FirstVsForecast.Count) + " | " + rs.Sum(r => r.FirstVsForecast.Count(v => v > 1.2)) + " |");
                }

                sb.AppendLine();
                sb.AppendLine("## Money by kind (whole career, median over scenes and seeds)");
                sb.AppendLine();
                sb.AppendLine("| policy | " + string.Join(" | ", kinds) + " |");
                sb.AppendLine("|---|" + string.Concat(kinds.Select(_ => "---|")));
                foreach (var po in policies)
                {
                    var rs = results.Where(r => r != null && r.Policy == po).ToList();
                    sb.AppendLine("| " + po + " | " + string.Join(" | ", kinds.Select(k => rs.Count == 0 ? "-" : Med(rs.Select(r => r.ByKind.TryGetValue(k, out var v) ? v : 0)))) + " |");
                }

                Progression(sb, results.Where(r => r != null).ToList(), policies);

                // T175: who earns what. Share of careers per policy, and the median career year it came in.
                var defs = rig.World.Achievements;
                if (defs.Count > 0)
                {
                    var all = results.Where(r => r != null).ToList();
                    string Pct(IEnumerable<Result> rs, string id) { var l = rs.ToList(); return l.Count == 0 ? "-" : (100.0 * l.Count(r => r.Earned.ContainsKey(id)) / l.Count).ToString("0", CultureInfo.InvariantCulture); }
                    sb.AppendLine();
                    sb.AppendLine("## Achievements (% of careers that earned each, median year earned)");
                    sb.AppendLine();
                    var never = defs.Where(d => all.All(r => !r.Earned.ContainsKey(d.Id))).ToList();
                    sb.AppendLine("Never earned (" + never.Count + "/" + defs.Count + "; * = needs a fact the game doesn't keep yet): "
                                  + string.Join(", ", never.Select(d => d.Id + (d.Trigger.Facts().Any(AchievementFacts.Missing.Contains) ? "*" : ""))));
                    sb.AppendLine();
                    sb.AppendLine("| achievement | all | year | " + string.Join(" | ", policies) + " |");
                    sb.AppendLine("|---|---|---|" + string.Concat(policies.Select(_ => "---|")));
                    foreach (var d in defs.Where(d => !never.Contains(d)))
                    {
                        var years_ = all.Where(r => r.Earned.ContainsKey(d.Id)).Select(r => (double) r.Earned[d.Id]);
                        sb.AppendLine("| " + d.Id + (d.Hidden ? " (h)" : "") + " | " + Pct(all, d.Id) + " | " + Med(years_) + " | "
                                      + string.Join(" | ", policies.Select(po => Pct(all.Where(r => r.Policy == po), d.Id))) + " |");
                    }
                }
                return sb.ToString();
            }
            void Write(string text)
            {
                if (outPath == null) return;
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)) ?? ".");
                File.WriteAllText(outPath, text);
            }

            // A few careers at a time, so the laptop stays usable; one progress line per career, with the time left.
            int threads = a.Int("threads", 6);
            var opts = new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, threads) };
            System.Threading.Tasks.Parallel.For(0, jobs.Count, opts, i =>
            {
                var (po, sc, sd) = jobs[i];
                var t = new Track();
                var who = Who(po, releases);
                var (p, gigs) = CareerCmd.PlayWith(rig, sc, who.releases, sd, years, 0.93, pl => { who.setup?.Invoke(pl); pl.AfterStep = (q, s) => Policy(rig, who.road, t, s); });
                results[i] = Summarize(rig, sc, po, sd, p, t);
                int n = System.Threading.Interlocked.Increment(ref done);
                double el = clock.Elapsed.TotalSeconds;
                Console.Error.WriteLine("  {0}/{1} careers ({2} {3} seed {4}), {5:0}s, about {6:0} min left, {7:0} MB",
                    n, jobs.Count, sc, po, sd, el, el / n * (jobs.Count - n) / 60, GC.GetTotalMemory(false) / 1048576.0);
                // The report so far, every tenth of the run, so it can be read before the end.
                if (n < jobs.Count && n % Math.Max(1, jobs.Count / 10) == 0) lock (results) Write(Report());
            });

            string text = Report();
            Console.WriteLine(text);
            Write(text);
            if (outPath != null) Console.Error.WriteLine("written to " + outPath);

            return 0;
        }

        static IEnumerable<string> Row(List<Result> rs)
        {
            string M(Func<Result, double> f) => Med(rs.Select(f));
            var tourMoney = rs.SelectMany(r => r.TourMoney).ToList();
            yield return M(r => r.Home);
            yield return M(r => r.Away);
            yield return M(r => r.Us);
            yield return M(r => r.Funds);
            yield return M(r => r.Low);
            yield return M(r => r.Gigs);
            yield return M(r => r.GigsAway);
            yield return M(r => r.GigsAbroad);
            yield return M(r => r.ToursBooked) + "/" + M(r => r.ToursTried);
            yield return tourMoney.Count == 0 ? "-" : Med(tourMoney);
            yield return M(r => r.SupUk) + " (" + M(r => r.SupUkYes) + ")";
            yield return M(r => r.SupUs) + " (" + M(r => r.SupUsYes) + ")";
            yield return M(r => r.Invites);
            yield return M(r => r.Fests);
            yield return M(r => r.Asks) + " (" + M(r => r.AsksYes) + ")";
            yield return Med(rs.Select(r => r.FirstAbroadYear).Where(x => x != "-").Select(x => double.Parse(x, CultureInfo.InvariantCulture))) + " " + rs.Count(r => r.FirstAbroadYear != "-") + "/" + rs.Count;
            yield return Med(rs.Select(r => r.FirstUsYear).Where(x => x != "-").Select(x => double.Parse(x, CultureInfo.InvariantCulture))) + " " + rs.Count(r => r.FirstUsYear != "-") + "/" + rs.Count;
            yield return rs.Count == 0 ? "-" : M(r => r.Standing) + "% (" + M(r => r.Proven) + ")";
        }

        /// <summary>Mondays: what the band does on the road, by policy.</summary>
        /// <summary>A major festival: this many a day or more.</summary>
        const int MajorFestival = 40000;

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

            if (s.Today.Day / 7 == t.LastWeek) return s; // once a week, whichever day the week's first step lands on
            t.LastWeek = s.Today.Day / 7;
            int yearsDone = s.Today.DaysSince(s.StartedOn) / 364;
            int fansNow = BandStatus.Fans(s);
            foreach (var mark in new[] { 100, 1000, 10000, 100000 })
                if (fansNow >= mark && !t.FanMarks.ContainsKey(mark)) t.FanMarks[mark] = s.Today.DaysSince(s.StartedOn) / 365.25;
            while (t.Years.Count < yearsDone)
            {
                t.Years.Add((fansNow, s.FansAway.Values.Sum(d => d.Values.Sum()), s.Funds));
                // New fans that year by source (gig fans: NewFans on non-festival gigs; festival: NewFans of its sets; records: FansWon so far less last year's).
                int y0 = s.StartedOn.Day + 364 * (t.Years.Count - 1), y1 = y0 + 364;
                var festGigs = new HashSet<int>(s.FestivalHistory.Select(h => h.GigId));
                double gigs = s.Gigs.Where(g => g.Date.Day >= y0 && g.Date.Day < y1 && !festGigs.Contains(g.Id)).Sum(g => (double) g.NewFans);
                double fests = s.FestivalHistory.Where(h => h.Date.Day >= y0 && h.Date.Day < y1).Sum(h => (double) h.NewFans);
                double recsSoFar = s.Recordings.Sum(r => (double) r.FansWon);
                double recs = recsSoFar - t.RecordsCounted;
                t.RecordsCounted = recsSoFar;
                t.Sources.Add((gigs, fests, recs));
            }
            foreach (var o in s.RoadOffers.Where(o => o.Dates.Count > 0))
            {
                var city = w.Where(w.City.Find(o.Dates[0].VenueId));
                bool us = city?.Country == "US";
                if (!w.Abroad(city) || (t.FirstAbroadOffer != null && (!us || t.FirstUsOffer != null))) continue;
                var first = new Offer1
                {
                    Year = o.Offered.DaysSince(s.StartedOn) / 365.25, Kind = o.Kind, Fans = BandStatus.Fans(s),
                    There = w.AllCities.Where(cc => w.Abroad(cc) && w.LandOf(cc) == w.LandOf(city)).Sum(cc => c.FansKnownIn(s, cc)),
                    BestReview = s.Press.Values.SelectMany(p => p.Reviews).Any() ? s.Press.Values.SelectMany(p => p.Reviews).Max(r => r.Verdict) : 0,
                    BestPeak = s.Recordings.Select(r => r.PeakPopularity).DefaultIfEmpty(0).Max(),
                };
                if (t.FirstAbroadOffer == null) t.FirstAbroadOffer = first;
                if (us && t.FirstUsOffer == null) t.FirstUsOffer = first;
            }
            bool all = policy == "all";

            // Offers: the home and solo policies turn every one down; everything else says yes. solo-europe and solo-america
            // tour as europe and america do, but go abroad on their own (T170: a first tour in a land really is a first visit).
            bool solo = policy.StartsWith("solo-");
            if (solo) policy = policy.Substring(5);
            foreach (var o in c.OpenRoadOffers(s).ToList())
                s = policy == "home" || solo ? c.DeclineRoadOffer(s, o.Id).State : c.AcceptRoadOffer(s, o.Id).State;
            if (policy == "home" || policy == "offers") return s;

            int day = s.Today.Day;
            // Own tours: the UK every four months; Europe and America once a year, America only with money in the bank.
            if ((policy == "uk" || policy == "europe" || policy == "america" || all) && day >= t.NextUk && s.Gigs.Count >= 8)
            {
                t.NextUk = day + 119;
                s = Tour(rig, t, s, UkRoute(rig, s));
            }

            if ((policy == "europe" || all) && day >= t.NextEurope)
            {
                t.NextEurope = day + 364;
                s = Tour(rig, t, s, Route(rig, s, Europe, c2 => c2.Country != null && c2.Country != "GB" && c2.Country != "IE" && c2.Country != "US" && c2.Country != "IL"));
            }

            if ((policy == "america" || all) && day >= t.NextUs && s.Funds >= 8000)
            {
                t.NextUs = day + 364;
                s = Tour(rig, t, s, Route(rig, s, America, c2 => c2.Country == "US"));
            }

            // Festivals: three applications each January, the home country first.
            if ((policy == "festivals" || all) && s.Today.Calendar.Month == 1 && t.FestYear != s.Today.Calendar.Year)
            {
                t.FestYear = s.Today.Calendar.Year;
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
            if (all && day >= t.NextAsk)
            {
                t.NextAsk = day + 28;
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
                // T170: the production that suits the rooms (full from 1,500 on average, when the band can carry it; a crew from 600).
                var look = rig.Career.PlanTour(s, s.Today.AddDays(lead), route, true);
                double rooms = look.Stops.Where(x => x.Venue != null).Select(x => (double) x.Venue.Capacity).DefaultIfEmpty(0).Average();
                var production = rooms >= 1500 && Money.Available(s) >= 4 * Career.ProductionCost(TourProduction.Full, (int) rooms) * look.Stops.Count ? TourProduction.Full
                    : rooms >= 600 ? TourProduction.Crew : TourProduction.Van;
                var o = rig.Career.BookTour(s, s.Today.AddDays(lead), route, true, null, production);
                if (!o.Value.Booked) continue;
                t.ToursBooked++;
                return o.State;
            }

            return s;
        }

        /// <summary>Progression (12-21): how fast a band gets where it gets, and what it looked like when the world abroad first called.</summary>
        static void Progression(StringBuilder sb, List<Result> all, string[] policies)
        {
            string F(double v) => double.IsNaN(v) ? "-" : v.ToString("0.0", CultureInfo.InvariantCulture);
            double MedD(IEnumerable<double> xs) { var l = xs.OrderBy(x => x).ToList(); return l.Count == 0 ? double.NaN : l[l.Count / 2]; }
            int years = all.Count == 0 ? 0 : all.Max(r => r.Years.Count);

            // Yaniv's pace targets (DECISIONS 12-21): median career year each was reached, and how many careers did.
            // Percentiles over all the careers of the policy; one that never got there counts as never (so p90 can be "never").
            string When(IEnumerable<double> ys, int n)
            {
                var l = ys.Where(y => !double.IsNaN(y)).OrderBy(y => y).ToList();
                if (l.Count == 0) return "never";
                string P(double q) { int i = (int) Math.Floor(q * (n - 1)); return i < l.Count ? F(l[i]) : "never"; }
                return P(0.1) + " / " + P(0.5) + " / " + P(0.9);
            }
            var cols = new (string name, string target, Func<Result, double> get)[]
            {
                ("100 fans", "0.25-0.5", r => r.FanMarks.TryGetValue(100, out var v) ? v : double.NaN),
                ("1,000 fans", "1", r => r.FanMarks.TryGetValue(1000, out var v) ? v : double.NaN),
                ("gig abroad", "1-2", r => r.Earned.TryGetValue("first_gig_abroad", out var v) ? v : double.NaN),
                ("US gig", "2-4", r => r.Earned.TryGetValue("first_american_gig", out var v) ? v : double.NaN),
                ("10,000 fans", "2-3", r => r.FanMarks.TryGetValue(10000, out var v) ? v : double.NaN),
                ("100,000 fans", "-", r => r.FanMarks.TryGetValue(100000, out var v) ? v : double.NaN),
                ("any festival", "-", r => r.FestAny), ("any main stage", "-", r => r.FestMain), ("any headline", "-", r => r.FestHead),
                ("major festival", "2-4", r => r.MajorAny), ("major main stage", "3-5", r => r.MajorMain), ("major headline", "5-8+", r => r.MajorHead),
            };
            sb.AppendLine();
            sb.AppendLine("## Pace against the targets (career year it came: 10th / 50th / 90th percentile of careers; major festival = " + MajorFestival + "+ a day)");
            sb.AppendLine();
            sb.AppendLine("| policy | " + string.Join(" | ", cols.Select(x => x.name)) + " |");
            sb.AppendLine("|---|" + string.Concat(cols.Select(_ => "---|")));
            sb.AppendLine("| target | " + string.Join(" | ", cols.Select(x => x.target)) + " |");
            foreach (var po in policies)
            {
                var rs = all.Where(r => r.Policy == po).ToList();
                sb.AppendLine("| " + po + " | " + string.Join(" | ", cols.Select(x => When(rs.Select(x.get), rs.Count))) + " |");
            }

            sb.AppendLine();
            sb.AppendLine("## Where new fans came from (median per year: gigs / festival sets / records)");
            sb.AppendLine();
            sb.AppendLine("| policy | " + string.Join(" | ", Enumerable.Range(1, years).Select(y => "y" + y)) + " |");
            sb.AppendLine("|---|" + string.Concat(Enumerable.Range(1, years).Select(_ => "---|")));
            foreach (var po in policies)
            {
                var rs = all.Where(r => r.Policy == po).ToList();
                sb.AppendLine("| " + po + " | " + string.Join(" | ", Enumerable.Range(0, years).Select(y =>
                {
                    var l = rs.Where(r => r.Sources.Count > y).Select(r => r.Sources[y]).ToList();
                    return Med(l.Select(x => x.gigs)) + " / " + Med(l.Select(x => x.fests)) + " / " + Med(l.Select(x => x.records));
                })) + " |");
            }

            sb.AppendLine();
            sb.AppendLine("Year 1 gigs (not festivals), median: gigs, average crowd, new fans a gig, share of the crowd won: "
                          + string.Join("; ", policies.Select(po =>
                          {
                              var rs = all.Where(r => r.Policy == po && r.Y1Gigs > 0).ToList();
                              return po + " " + Med(rs.Select(r => r.Y1Gigs)) + ", " + Med(rs.Select(r => r.Y1Crowd / r.Y1Gigs)) + ", " + Med(rs.Select(r => r.Y1New / r.Y1Gigs))
                                     + ", " + (rs.Count == 0 ? "-" : (100 * MedD(rs.Select(r => r.Y1New / Math.Max(1, r.Y1Crowd)))).ToString("0", CultureInfo.InvariantCulture) + "%");
                          })));
            sb.AppendLine();
            sb.AppendLine("## Progression: fans at the end of each year (median)");
            sb.AppendLine();
            sb.AppendLine("| policy | " + string.Join(" | ", Enumerable.Range(1, years).Select(y => "y" + y)) + " |");
            sb.AppendLine("|---|" + string.Concat(Enumerable.Range(1, years).Select(_ => "---|")));
            foreach (var po in policies)
            {
                var rs = all.Where(r => r.Policy == po).ToList();
                sb.AppendLine("| " + po + " | " + string.Join(" | ", Enumerable.Range(0, years).Select(y => Med(rs.Where(r => r.Years.Count > y).Select(r => r.Years[y].fans)))) + " |");
            }

            sb.AppendLine();
            sb.AppendLine("## Progression: money at the end of each year (median)");
            sb.AppendLine();
            sb.AppendLine("| policy | " + string.Join(" | ", Enumerable.Range(1, years).Select(y => "y" + y)) + " |");
            sb.AppendLine("|---|" + string.Concat(Enumerable.Range(1, years).Select(_ => "---|")));
            foreach (var po in policies)
            {
                var rs = all.Where(r => r.Policy == po).ToList();
                sb.AppendLine("| " + po + " | " + string.Join(" | ", Enumerable.Range(0, years).Select(y => Med(rs.Where(r => r.Years.Count > y).Select(r => r.Years[y].funds)))) + " |");
            }

            sb.AppendLine();
            sb.AppendLine("## The first offer from abroad, and from America");
            sb.AppendLine();
            sb.AppendLine("Median over careers that got one: the year it came, the band's fans then (in all, and in that country), its best review so far (0..1 verdict) and its biggest record's peak popularity.");
            sb.AppendLine("Kinds: invite = a promoter's headline date, support = opening for a real act, festival = a festival slot.");
            sb.AppendLine();
            sb.AppendLine("| policy | abroad: got | year | kinds | fans | there | best review | peak | US: got | year | kinds | fans | there |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var po in policies)
            {
                var rs = all.Where(r => r.Policy == po).ToList();
                var ab = rs.Where(r => r.FirstAbroadOffer != null).Select(r => r.FirstAbroadOffer).ToList();
                var us = rs.Where(r => r.FirstUsOffer != null).Select(r => r.FirstUsOffer).ToList();
                string Kinds(List<Offer1> l) => string.Join(" ", l.GroupBy(x => x.Kind).OrderByDescending(g => g.Count()).Select(g => g.Key + " " + g.Count()));
                sb.AppendLine("| " + po + " | " + ab.Count + "/" + rs.Count + " | " + F(MedD(ab.Select(x => x.Year))) + " | " + Kinds(ab) + " | " + Med(ab.Select(x => x.Fans)) + " | " + Med(ab.Select(x => x.There))
                              + " | " + F(MedD(ab.Select(x => x.BestReview))) + " | " + Med(ab.Select(x => x.BestPeak)) + " | " + us.Count + "/" + rs.Count + " | " + F(MedD(us.Select(x => x.Year))) + " | " + Kinds(us)
                              + " | " + Med(us.Select(x => x.Fans)) + " | " + Med(us.Select(x => x.There)) + " |");
            }

            // Does a strong record bring the world sooner? Careers split by the best review they had when the first offer abroad came.
            var got = all.Where(r => r.FirstAbroadOffer != null).ToList();
            if (got.Count > 0)
            {
                double cut = MedD(got.Select(r => r.FirstAbroadOffer.BestReview));
                var hi = got.Where(r => r.FirstAbroadOffer.BestReview > cut).ToList();
                var lo = got.Where(r => r.FirstAbroadOffer.BestReview <= cut).ToList();
                sb.AppendLine();
                sb.AppendLine("First offer abroad by best review then (above / at or below the median " + F(cut) + "): year " + F(MedD(hi.Select(r => r.FirstAbroadOffer.Year))) + " / " + F(MedD(lo.Select(r => r.FirstAbroadOffer.Year)))
                              + ", fans " + Med(hi.Select(r => r.FirstAbroadOffer.Fans)) + " / " + Med(lo.Select(r => r.FirstAbroadOffer.Fans)) + ".");
            }

            var kinds = new[] { "main", "second", "specialist", "tent", "club", "discovery" };
            sb.AppendLine();
            sb.AppendLine("## Festival sets by stage (all careers of the policy together)");
            sb.AppendLine();
            sb.AppendLine("| policy | sets a career | " + string.Join(" | ", kinds) + " |");
            sb.AppendLine("|---|---|" + string.Concat(kinds.Select(_ => "---|")));
            foreach (var po in policies)
            {
                var rs = all.Where(r => r.Policy == po).ToList();
                double total = rs.Sum(r => r.Stages.Values.Sum());
                sb.AppendLine("| " + po + " | " + Med(rs.Select(r => (double) r.Stages.Values.Sum())) + " | "
                              + string.Join(" | ", kinds.Select(k => total == 0 ? "-" : (100 * rs.Sum(r => r.Stages.TryGetValue(k, out var n) ? n : 0) / total).ToString("0", CultureInfo.InvariantCulture) + "%")) + " |");
            }

            // T176: how often songs catch on (two channels hot at once), and when the first did.
            sb.AppendLine();
            sb.AppendLine("## Songs catching on (T176: hot in two channels at once)");
            sb.AppendLine();
            sb.AppendLine("| policy | careers with one | catches a career (median, those with one) | first catch: 10th / 50th / 90th percentile year |");
            sb.AppendLine("|---|---|---|---|");
            foreach (var po in policies)
            {
                var rs = all.Where(r => r.Policy == po).ToList();
                var with = rs.Where(r => r.CaughtOn > 0).ToList();
                var first = with.Select(r => r.FirstCatch).OrderBy(x => x).ToList();
                string Pc(double q) => first.Count == 0 ? "-" : F(first[Math.Min(first.Count - 1, (int) (q * first.Count))]);
                sb.AppendLine("| " + po + " | " + with.Count + "/" + rs.Count + " | " + Med(with.Select(r => (double) r.CaughtOn)) + " | " + Pc(0.1) + " / " + Pc(0.5) + " / " + Pc(0.9) + " |");
            }

            // T174: where the following lives.
            sb.AppendLine();
            sb.AppendLine("## Where the fans live at the end (T174: median share in the home country; fans abroad: records spread over the world + met on the road)");
            sb.AppendLine();
            sb.AppendLine("| policy | at home | fans abroad |");
            sb.AppendLine("|---|---|---|");
            foreach (var po in policies)
            {
                var rs = all.Where(r => r.Policy == po).ToList();
                if (rs.Count == 0) continue;
                sb.AppendLine("| " + po + " | " + (100 * rs.Select(r => r.HomeShare).OrderBy(x => x).ElementAt(rs.Count / 2)).ToString("0", CultureInfo.InvariantCulture) + "% | " + Med(rs.Select(r => r.AbroadFans)) + " |");
            }

            var marks = new[] { "first_gig_abroad", "first_american_gig", "first_festival_set", "main_stage", "festival_headliner", "first_tour", "thousand_fans",
                "hundred_thousand_fans", "crowd_one_thousand", "crowd_five_thousand", "chart_top_forty", "chart_top_ten", "first_real_act_support_tour" };
            sb.AppendLine();
            sb.AppendLine("## Milestones: when (median career year, 0.0 = the first day) and how many careers got there");
            sb.AppendLine();
            sb.AppendLine("| policy | " + string.Join(" | ", marks) + " |");
            sb.AppendLine("|---|" + string.Concat(marks.Select(_ => "---|")));
            foreach (var po in policies)
            {
                var rs = all.Where(r => r.Policy == po).ToList();
                sb.AppendLine("| " + po + " | " + string.Join(" | ", marks.Select(m =>
                {
                    var ys = rs.Where(r => r.Earned.ContainsKey(m)).Select(r => r.Earned[m]).ToList();
                    return ys.Count == 0 ? "-" : F(MedD(ys)) + " (" + ys.Count + "/" + rs.Count + ")";
                })) + " |");
            }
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
