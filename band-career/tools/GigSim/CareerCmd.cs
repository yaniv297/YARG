using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// CareerSim (specs/S2-singles.md): years of weekly gigs plus a release strategy, over many seeds and scenes.
    /// Reports fans over time, career outcome buckets, the biggest songs and how often each single shape happened.
    /// The shapes and buckets are measured here for balancing only; the game never labels a song or a career.
    /// </summary>
    static class CareerCmd
    {
        public static readonly string[] Strategies =
        {
            "live", "quarterly", "onebig", "frequent", "livefav", "untested", "niche", "crossover",
            "underground", "inconsistent", "reinvention", "followup",
        };

        public static readonly string[] Shapes = { "flop", "instant", "grower", "breakthrough", "cult", "rediscovered" };

        /// <summary>Career outcome buckets, lowest first (see Bucket()).</summary>
        public static readonly string[] Buckets = { "obscure", "modest", "niche", "major", "exceptional" };

        sealed class Single
        {
            public Recording Rec;
            public string Title;
            public List<int> Listens;
            public string Promo = "";
            public HashSet<string> Shapes = new HashSet<string>();
            public int Wk(int w) => w - 1 < Listens.Count ? Listens[w - 1] : -1;
        }

        sealed class Run
        {
            public string Scene, Home, Strategy;
            public int Seed;
            public List<(int year, int london, int elsewhere)> Years = new List<(int, int, int)>();
            public List<Single> Singles = new List<Single>();
            public int FirstSellOut, MaxTier, MaxSoldTier, RadioAdds, Sparks, Funds, Adopted, Recorded, BreakDays;
            public string Bucket = "obscure";
            public List<string> Stories = new List<string>(), LiveFavFlops = new List<string>();
            public Player P;
            public int London => Years.Last().london;
            public int Elsewhere => Years.Last().elsewhere;
            public int Best => Singles.Count == 0 ? 0 : Singles.Max(x => x.Rec.PeakListens);
        }

        public static int Run_(Rig rig, Dictionary<string, string> a)
        {
            var scenes = a.Get("scenes", "indie,rock,pop,punk,metal,folk,prog").Split(',');
            var strategies = a.Get("strategies", string.Join(",", Strategies)).Split(',');
            int years = a.Int("years", 5);
            int seeds = a.Int("seeds", 6);
            double pct = a.Dbl("percent", 0.93);
            bool detail = a.ContainsKey("detail");
            FlopPlays = a.Dbl("flopplays", FlopPlays);
            Override(rig.World.Tuning.Release, a.Get("set", ""));

            if (detail)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var r = Play(rig, scenes[0], strategies[0], a.Int("seed", 1), years, pct);
                Console.WriteLine("({0:0.0}s, final state {1:0} KB)", sw.Elapsed.TotalSeconds, r.P.S.ToJson().Length / 1024.0);
                Detail(r);
                return 0;
            }

            // Every career is independent: run strategies x scenes x seeds all at once.
            var jobs = (from st in strategies from sc in scenes from sd in Enumerable.Range(1, seeds) select (st, sc, sd)).ToList();
            var results = new Run[jobs.Count];
            var clock = System.Diagnostics.Stopwatch.StartNew();
            System.Threading.Tasks.Parallel.For(0, jobs.Count, i => results[i] = Play(rig, jobs[i].sc, jobs[i].st, jobs[i].sd, years, pct));
            var all = results.ToList();

            Console.WriteLine("CareerSim: {0} years, seeds 1..{1}, scenes {2}, ~{3:0}% played ({4} careers, {5:0}s)", years, seeds, string.Join(",", scenes), pct * 100, all.Count, clock.Elapsed.TotalSeconds);
            Console.WriteLine();
            Console.WriteLine("London fans at year {0}: median/p90; xLive = median of each career's London fans / the live-only band's (same scene and seed).", years);
            Console.WriteLine("Single peak = each released recording's (B-sides included) best week: median over all singles / median of each career's best (max). songs = recorded (adopted new).");
            Console.WriteLine();
            Console.WriteLine("{0,-13}{1,5}{2,9}{3,14}{4,6}{5,8}{6,5}{7,24}{8,6}{9,6}{10,6}  shapes (% of singles)",
                "strategy", "sngl", "songs", "London", "xLive", "else", "tier", "single peak med/best(max)", "wk52", "radio", "spark");
            var liveBy = all.Where(r => r.Strategy == "live").ToDictionary(r => (r.Scene, r.Seed), r => r.London);
            foreach (var st in strategies)
            {
                var runs = all.Where(r => r.Strategy == st).ToList();
                var singles = runs.SelectMany(r => r.Singles).ToList();
                int n = singles.Count;
                string shapes = string.Join(" ", Shapes.Select(sh => sh + " " + (n == 0 ? "-" : (100.0 * singles.Count(x => x.Shapes.Contains(sh)) / n).ToString("0"))));
                var ratios = runs.Where(r => liveBy.ContainsKey((r.Scene, r.Seed))).Select(r => r.London / Math.Max(1.0, liveBy[(r.Scene, r.Seed)])).ToList();
                Console.WriteLine("{0,-13}{1,5:0.0}{2,9}{3,14}{4,6}{5,8}{6,5}{7,24}{8,6}{9,6:0.0}{10,6:0.0}  {11}",
                    st, runs.Average(r => r.Singles.Count(x => !x.Rec.BSide)),
                    runs.Average(r => r.Recorded).ToString("0") + "(" + runs.Average(r => r.Adopted).ToString("0") + ")",
                    Med(runs.Select(r => r.London)) + "/" + Pct(runs.Select(r => r.London), 0.9),
                    ratios.Count == 0 ? "-" : MedD(ratios).ToString("0.0"),
                    Med(runs.Select(r => r.Elsewhere)),
                    Med(runs.Select(r => r.MaxSoldTier)),
                    Med(singles.Select(x => x.Rec.PeakListens)) + "/" + Med(runs.Select(r => r.Best)) + "(" + runs.Select(r => r.Best).DefaultIfEmpty(0).Max() + ")",
                    Med(singles.Select(x => x.Wk(52)).Where(x => x >= 0)),
                    runs.Average(r => r.RadioAdds), runs.Average(r => r.Sparks), shapes);
            }

            Console.WriteLine();
            Console.WriteLine("Where release fans come from (medians): total fans won by records, share from the top recording, from the top 3, A-sides' median fans won");
            foreach (var st in strategies.Where(x => x != "live"))
            {
                var runs = all.Where(r => r.Strategy == st && r.Singles.Count > 0).ToList();
                if (runs.Count == 0) continue;
                var tot = runs.Select(r => r.Singles.Sum(x => x.Rec.FansWon)).ToList();
                var top1 = runs.Select(r => (int) (100.0 * r.Singles.Max(x => x.Rec.FansWon) / Math.Max(1, r.Singles.Sum(x => x.Rec.FansWon)))).ToList();
                var top3 = runs.Select(r => (int) (100.0 * r.Singles.OrderByDescending(x => x.Rec.FansWon).Take(3).Sum(x => x.Rec.FansWon) / Math.Max(1, r.Singles.Sum(x => x.Rec.FansWon)))).ToList();
                Console.WriteLine("  {0,-13} {1,7} fans, top {2}%, top 3 {3}%, A-side median {4}", st, Med(tot), Med(top1), Med(top3), Med(runs.SelectMany(r => r.Singles.Where(x => !x.Rec.BSide)).Select(x => x.Rec.FansWon)));
            }

            Console.WriteLine();
            Console.WriteLine("Radio adds per career by year (pitched + unpitched), and share of pitched A-sides added by at least one station:");
            foreach (var st in strategies.Where(x => x != "live"))
            {
                var runs = all.Where(r => r.Strategy == st).ToList();
                var air = runs.SelectMany(r => r.P.S.Airplay).ToList();
                var pitchedRecs = runs.SelectMany(r => r.P.S.Promotions.Where(x => x.Kind == PromotionKind.RadioPitch).Select(x => (r, x.RecordingId)).Distinct()).ToList();
                int addedPitched = pitchedRecs.Count(x => x.r.P.S.Airplay.Any(a => a.RecordingId == x.RecordingId && a.Pitched));
                Console.WriteLine("  {0,-13} {1}   pitched singles added somewhere: {2}",
                    st, string.Join("  ", Enumerable.Range(0, years).Select(y => "y" + (y + 1) + " " + (1.0 * air.Count(a => a.Pitched && a.AddedOn.Day / 364 == y) / runs.Count).ToString("0.0")
                        + "+" + (1.0 * air.Count(a => !a.Pitched && a.AddedOn.Day / 364 == y) / runs.Count).ToString("0.0"))),
                    pitchedRecs.Count == 0 ? "-" : (100.0 * addedPitched / pitchedRecs.Count).ToString("0") + "%");
            }

            Console.WriteLine();
            Console.WriteLine("London fans by year (median):");
            foreach (var st in strategies)
                Console.WriteLine("  {0,-13}{1}", st, string.Join(" / ", Enumerable.Range(0, years).Select(y => Med(all.Where(r => r.Strategy == st).Select(r => r.Years[y].london)))));

            Console.WriteLine();
            Console.WriteLine("Career outcomes (% of careers). obscure: sold out nothing over 400 and no single over 5k/wk; modest: sold out up to 1,000 or a 5k+ single;");
            Console.WriteLine("niche: sold out a 2,500 room, a 25k+ single or a single still 1k+/wk two years on; major: sold out 5,000, a 150k+ single or 40k+ fans; exceptional: a 500k+ single or 100k+ fans.");
            Console.WriteLine("  {0,-13}{1}", "", string.Join("", Buckets.Select(b => b.PadLeft(12))));
            foreach (var st in strategies) BucketLine(st, all.Where(r => r.Strategy == st).ToList());
            BucketLine("all releases", all.Where(r => r.Strategy != "live").ToList());
            Console.WriteLine("  by scene (all strategies but live):");
            foreach (var sc in scenes) BucketLine(sc, all.Where(r => r.Scene == sc && r.Strategy != "live").ToList());

            Console.WriteLine();
            Console.WriteLine("Per scene (all strategies but live): median London / elsewhere fans at year {0}, median best peak", years);
            foreach (var sc in scenes)
            {
                var rs = all.Where(r => r.Scene == sc && r.Strategy != "live").ToList();
                var live = all.Where(r => r.Scene == sc && r.Strategy == "live").ToList();
                Console.WriteLine("  {0,-7} releases: {1,6} London / {2,7} elsewhere, best peak {3,7}, single peak {4,6}   live only: {5,6} London",
                    sc, Med(rs.Select(r => r.London)), Med(rs.Select(r => r.Elsewhere)), Med(rs.Select(r => r.Best)),
                    Med(rs.SelectMany(r => r.Singles).Select(x => x.Rec.PeakListens)), Med(live.Select(r => r.London)));
            }

            var allSingles = all.SelectMany(r => r.Singles.Select(s => (r, s))).ToList();
            if (allSingles.Count == 0) return 0;

            Console.WriteLine();
            var peaks = allSingles.Select(x => x.s.Rec.PeakListens).ToList();
            Console.WriteLine("All singles ({0}): peak p10 {1}, p25 {2}, median {3}, p75 {4}, p90 {5}, p99 {6}; under 2,500: {7:0}%, over 25,000: {8:0.0}%, over 100,000: {9:0.0}%",
                peaks.Count, Pct(peaks, 0.1), Pct(peaks, 0.25), Pct(peaks, 0.5), Pct(peaks, 0.75), Pct(peaks, 0.9), Pct(peaks, 0.99),
                100.0 * peaks.Count(x => x < 2500) / peaks.Count, 100.0 * peaks.Count(x => x > 25000) / peaks.Count, 100.0 * peaks.Count(x => x > 100000) / peaks.Count);
            var ppl = allSingles.Select(x => (int) (10 * x.s.Rec.TotalListens / Math.Max(1, Aware(x.s.Rec)))).ToList();
            Console.WriteLine("Plays per person who heard it (x10): p10 {0}, p25 {1}, median {2}, p75 {3}, p90 {4}", Pct(ppl, 0.1), Pct(ppl, 0.25), Pct(ppl, 0.5), Pct(ppl, 0.75), Pct(ppl, 0.9));
            var sparked = allSingles.Where(x => x.s.Rec.Sparks > 0).ToList();
            Console.WriteLine("Singles with a spark: {0:0.0}%; their median peak {1} vs {2} without", 100.0 * sparked.Count / allSingles.Count,
                Med(sparked.Select(x => x.s.Rec.PeakListens)), Med(allSingles.Where(x => x.s.Rec.Sparks == 0).Select(x => x.s.Rec.PeakListens)));
            Console.WriteLine("Shape counts: " + string.Join(", ", Shapes.Select(sh => sh + " " + allSingles.Count(x => x.s.Shapes.Contains(sh)))) + ", none " + allSingles.Count(x => x.s.Shapes.Count == 0));
            var aSides = allSingles.Where(x => !x.s.Rec.BSide).ToList();
            var promoted = aSides.Where(x => x.s.Promo.Length > 0).ToList();
            Console.WriteLine("Promoted A-sides (a campaign or video): {0}, flops {1:0}%; with a big campaign: {2}, flops {3:0}%; unpromoted: {4}, flops {5:0}%",
                promoted.Count, Share(promoted, "flop"), promoted.Count(x => x.s.Promo.Contains("big")), Share(promoted.Where(x => x.s.Promo.Contains("big")).ToList(), "flop"),
                aSides.Count - promoted.Count, Share(aSides.Where(x => x.s.Promo.Length == 0).ToList(), "flop"));
            var bs = allSingles.Where(x => x.s.Rec.BSide).ToList();
            Console.WriteLine("B-sides: {0}, flops {1:0}%; B-sides that outdid their A-side: {2}; B-sides that were the career's biggest song: {3}", bs.Count, Share(bs, "flop"),
                bs.Count(b => b.s.Rec.PeakListens > b.r.Singles.Where(x => !x.Rec.BSide && x.Rec.FirstReleaseId == b.s.Rec.FirstReleaseId).Select(x => x.Rec.PeakListens).DefaultIfEmpty(0).Max()),
                all.Count(r => r.Singles.Count > 0 && r.Singles.OrderByDescending(x => x.Rec.PeakListens).First().Rec.BSide));

            int top = a.Int("top", 10);
            Console.WriteLine();
            Console.WriteLine("Biggest singles over all runs:");
            foreach (var x in allSingles.OrderByDescending(x => x.s.Rec.PeakListens).Take(top)) SingleLine(x.r, x.s);

            Console.WriteLine();
            Console.WriteLine("Heavily promoted singles that flopped (big campaign):");
            foreach (var x in allSingles.Where(x => x.s.Promo.Contains("big") && x.s.Shapes.Contains("flop")).OrderBy(x => x.r.Scene).ThenBy(x => x.r.Seed).Take(6)) SingleLine(x.r, x.s);

            Console.WriteLine();
            Console.WriteLine("Long-lived niche songs (cult shape, peak under 25k), most listened two years on:");
            foreach (var x in allSingles.Where(x => x.s.Shapes.Contains("cult") && x.s.Rec.PeakListens < 25000).OrderByDescending(x => x.s.Wk(104)).Take(6)) SingleLine(x.r, x.s);

            Console.WriteLine();
            Console.WriteLine("Stories. 'Doubted then sung back': a song's live debut was below Warm, it was released anyway, became one of the band's hits");
            Console.WriteLine("(2x the band's usual peak, and a top 3 single, a grower or a breakthrough), and 8+ weeks after release a crowd sang it back (or half the crowd knew it, Warm).");
            Console.WriteLine("'Live favourite, record flop': played live 2+ times before release at Warm or better on average, then the single flopped.");
            foreach (var st in strategies.Where(x => x != "live"))
            {
                var runs = all.Where(r => r.Strategy == st).ToList();
                Console.WriteLine("  {0,-13} doubted then sung back: {1,3} songs in {2,3} of {3} careers   live favourite, record flop: {4,3} songs in {5,3} careers",
                    st, runs.Sum(r => r.Stories.Count), runs.Count(r => r.Stories.Count > 0), runs.Count, runs.Sum(r => r.LiveFavFlops.Count), runs.Count(r => r.LiveFavFlops.Count > 0));
            }

            Console.WriteLine("  examples:");
            foreach (var x in all.SelectMany(r => r.Stories.Select(st => (r, st))).OrderBy(x => x.r.Seed).ThenBy(x => x.r.Scene).Take(3))
                Console.WriteLine("    {0}/{1}/seed {2}: {3}", x.r.Scene, x.r.Strategy, x.r.Seed, x.st);
            foreach (var x in all.SelectMany(r => r.LiveFavFlops.Select(st => (r, st))).OrderBy(x => x.r.Seed).ThenBy(x => x.r.Scene).Take(2))
                Console.WriteLine("    {0}/{1}/seed {2}: {3}", x.r.Scene, x.r.Strategy, x.r.Seed, x.st);

            Console.WriteLine();
            Console.WriteLine("Most exceptional careers:");
            foreach (var r in all.OrderByDescending(r => Array.IndexOf(Buckets, r.Bucket)).ThenByDescending(r => r.London + r.Elsewhere).Take(8))
                Console.WriteLine("  {0,-11} {1}/{2}/seed {3}: {4} London + {5} elsewhere fans, sold out tier {6}, best single {7} ({8})", r.Bucket, r.Scene, r.Strategy, r.Seed,
                    r.London, r.Elsewhere, r.MaxSoldTier, r.Best, r.Singles.OrderByDescending(x => x.Rec.PeakListens).FirstOrDefault()?.Title);

            Console.WriteLine();
            Console.WriteLine("Quietest release careers:");
            foreach (var r in all.Where(r => r.Strategy != "live").OrderBy(r => Array.IndexOf(Buckets, r.Bucket)).ThenBy(r => r.London + r.Elsewhere).Take(4))
                Console.WriteLine("  {0,-11} {1}/{2}/seed {3}: {4} London + {5} elsewhere fans, sold out tier {6}, best single {7}", r.Bucket, r.Scene, r.Strategy, r.Seed,
                    r.London, r.Elsewhere, r.MaxSoldTier, r.Best);
            return 0;
        }

        static void SingleLine(Run r, Single s) =>
            Console.WriteLine("  {0,7} peak (week {1,3}), wk12 {2,6}, wk52 {3,6}, wk104 {4,6}, heard by {5,7}, {6,6} fans, sparks {7} {8} {9}/{10}/seed {11}: {12} [{13}]",
                s.Rec.PeakListens, s.Rec.PeakWeek, s.Wk(12), s.Wk(52), s.Wk(104), (int) Aware(s.Rec), s.Rec.FansWon, s.Rec.Sparks,
                s.Promo.Length == 0 ? "" : "(" + s.Promo + ")", r.Scene, r.Strategy, r.Seed, s.Title, string.Join(",", s.Shapes));

        static double Share(List<(Run r, Single s)> xs, string shape) => xs.Count == 0 ? 0 : 100.0 * xs.Count(x => x.s.Shapes.Contains(shape)) / xs.Count;

        static void BucketLine(string label, List<Run> runs)
        {
            if (runs.Count == 0) return;
            Console.WriteLine("  {0,-13}{1}", label, string.Join("", Buckets.Select(b => (100.0 * runs.Count(r => r.Bucket == b) / runs.Count).ToString("0").PadLeft(12))));
        }

        /// <summary>--set Name=value,Name=value: overrides ReleaseTuning fields for a tuning run (WorldSize.pop=... for one scene).</summary>
        static void Override(ReleaseTuning t, string spec)
        {
            foreach (var part in spec.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split('=');
                if (kv.Length != 2) throw new ArgumentException("--set wants Name=value, got " + part);
                if (kv[0].StartsWith("WorldSize.")) { t.WorldSize[kv[0].Substring(10)] = int.Parse(kv[1]); continue; }
                var f = typeof(ReleaseTuning).GetField(kv[0]) ?? throw new ArgumentException("no release tuning field " + kv[0]);
                f.SetValue(t, Convert.ChangeType(double.Parse(kv[1], System.Globalization.CultureInfo.InvariantCulture), f.FieldType, System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        static string Med(IEnumerable<int> xs) => Pct(xs, 0.5);

        static string Pct(IEnumerable<int> xs, double q)
        {
            var l = xs.OrderBy(x => x).ToList();
            return l.Count == 0 ? "-" : l[Math.Min(l.Count - 1, (int) (l.Count * q))].ToString();
        }

        static double MedD(IEnumerable<double> xs)
        {
            var l = xs.OrderBy(x => x).ToList();
            return l[l.Count / 2];
        }

        static double Aware(Recording r) => r.Scenes.Values.Sum(x => x.FansHeard + x.PublicAware);

        // ---- one career ----

        static Run Play(Rig rig, string scene, string strategy, int seed, int years, double pct)
        {
            var songs = rig.TopFit(scene, 40);
            var p = new Player(rig, (ulong) seed, songs);
            p.RehearseToMastery(songs.Select(x => x.Key), pct);
            var run = new Run { Scene = scene, Home = scene, Strategy = strategy, Seed = seed, P = p };
            var opts = new SetOpts { Pct = pct };
            var set = Sets.Best(opts);
            var climb = Venues.Climb(false);
            // Underground: small rooms only (up to 400), never chasing bigger venues.
            VenueFn venues = strategy == "underground"
                ? (VenueFn) (pl => climb(pl).Where(id => rig.World.City.Venue(id).Tier <= 2).ToList())
                : climb;
            int end = years * 364;
            int nextRelease = 56; // first single after about two months
            int breakUntil = -1;
            bool reinvented = false;

            while (p.S.Today.Day < end)
            {
                int until = Math.Min(end, p.S.Today.Day + 28);
                int before = p.S.Today.Day;

                if (strategy == "reinvention" && !reinvented && before >= end / 2)
                {
                    Reinvent(rig, p, run, opts, pct);
                    reinvented = true;
                }

                // Inconsistent: now and then the band stops gigging for two to four months.
                if (strategy == "inconsistent" && before >= breakUntil && Rng.For(p.Seed, "break", before).Chance(0.1))
                {
                    int len = Rng.For(p.Seed, "breaklen", before).Int(56, 120);
                    breakUntil = before + len;
                    run.BreakDays += len;
                }

                bool onBreak = before < breakUntil;
                p.Run(int.MaxValue, venues, set, until, onBreak ? (Func<Player, bool>) (_ => false) : null);
                // Make sure a month passes even when no venue would have us.
                while (p.S.Today.Day < until && !p.Pending.Any(b => b.Date.Day <= until))
                {
                    var o = rig.Career.Continue(p.S);
                    p.S = o.State;
                    if (p.S.Today.Day == before) break;
                }

                if (strategy != "live" && p.S.Today.Day >= nextRelease) nextRelease = p.S.Today.Day + Act(rig, p, strategy, run, pct);
            }

            // Events that passed inside Player.Run's own Continue calls: count sparks/radio from the state instead.
            run.RadioAdds = p.S.Airplay.Count;
            run.Sparks = p.S.Recordings.Sum(r => r.Sparks);
            run.Recorded = p.S.Recordings.Count;
            // Every released recording counts, B-sides included (a B-side can become the song people love); "sngl" counts A-sides.
            foreach (var rec in p.S.Recordings.Where(r => r.ReleasedOn.HasValue))
            {
                var kinds = p.S.Promotions.Where(x => x.RecordingId == rec.Id && x.Kind != PromotionKind.RadioPitch)
                    .Select(x => x.Kind == PromotionKind.CampaignBig ? "big" : x.Kind == PromotionKind.CampaignSmall ? "small" : "video").Distinct();
                run.Singles.Add(new Single { Rec = rec, Title = p.S.Repertoire[rec.SongKey].Song.Title + (rec.BSide ? " (B-side)" : ""), Listens = rec.WeeklyListens, Promo = string.Join("+", kinds) });
            }

            var early = run.Singles.Select(x => x.Listens.Take(26).DefaultIfEmpty(0).Max()).OrderBy(x => x).ToList();
            double typical = early.Count == 0 ? 0 : early[early.Count / 2];
            foreach (var single in run.Singles) Classify(single, typical);
            Stories(rig, run, typical);

            for (int y = 1; y <= years; y++)
            {
                // Fans by year come from the gig log (London) and the state at the end (elsewhere); good enough for medians.
                var last = p.Log.Where(l => !l.Cancelled && l.Date.Day < y * 364).LastOrDefault();
                int london = last?.FansTotal ?? 0;
                int elsewhere = y == years ? p.S.Fans.Values.Sum(f => f.ElsewhereCasual + f.ElsewhereDevoted) : 0; // elsewhere is only known at the end
                run.Years.Add((y, y == years ? p.Fans : london, elsewhere));
            }

            var played = p.Log.Where(l => !l.Cancelled).ToList();
            int so = played.FindIndex(l => l.SoldOut);
            run.FirstSellOut = so < 0 ? 0 : so + 1;
            run.MaxTier = played.Select(l => l.Tier).DefaultIfEmpty(0).Max();
            run.MaxSoldTier = played.Where(l => l.SoldOut).Select(l => l.Tier).DefaultIfEmpty(0).Max();
            run.Funds = p.S.Funds;
            run.Bucket = Bucket(run);
            return run;
        }

        /// <summary>The career's outcome, from milestones: the biggest room it sold out, its best single and how many fans it has.</summary>
        static string Bucket(Run r)
        {
            int fans = r.London + r.Elsewhere;
            int best = r.Best;
            bool lasting = r.Singles.Any(s => s.Listens.Count >= 104 && s.Wk(104) >= 1000);
            if (best >= 500000 || fans >= 100000) return "exceptional";
            if (r.MaxSoldTier >= 5 || best >= 150000 || fans >= 40000) return "major";
            if (r.MaxSoldTier >= 4 || best >= 25000 || lasting) return "niche";
            if (r.MaxSoldTier >= 3 || best >= 5000) return "modest";
            return "obscure";
        }

        /// <summary>The strategy's move: record and release (and promote). Returns days until the next move.</summary>
        static int Act(Rig rig, Player p, string strategy, Run run, double pct)
        {
            var c = rig.Career;
            var t = rig.World.Tuning.Release;
            int every = 91;
            bool promoteSmall = true, pitch = true, big = false, video = false;
            var rng = Rng.For(p.Seed, "act", p.S.Today.Day);
            switch (strategy)
            {
                case "onebig":
                    if (p.S.Releases.Count > 0) return 100000;
                    big = true; video = true; promoteSmall = false; break;
                case "frequent":
                    every = 28; promoteSmall = false; pitch = false; break;
                case "underground":
                    every = 120; promoteSmall = false; pitch = false; break;
                case "inconsistent":
                    every = rng.Int(45, 270); promoteSmall = rng.Chance(0.5); pitch = rng.Chance(0.5); break;
            }

            EnsureMaterial(rig, p, strategy, run, pct);
            var unreleased = Unreleased(rig, p);
            if (unreleased.Count < 2) return 100000;
            var pick = unreleased.OrderByDescending(e => Score(rig, p, strategy, run, e.Song.Key, true)).ThenBy(e => e.Song.Key, StringComparer.Ordinal).First();
            var bside = unreleased.Where(e => e.Song.Key != pick.Song.Key).OrderBy(e => Rng.For(p.Seed, "bside", p.S.Today.Day, e.Song.Key).NextDouble()).First();

            int need = t.RecordingCost + (promoteSmall ? t.CampaignSmallCost : 0) + (pitch ? t.RadioPitchCost : 0) + (big ? t.CampaignBigCost : 0) + (video ? t.VideoCost : 0);
            if (p.S.Funds < need) return 14; // save up, try again in two weeks

            var takes = new List<RawSlotResult> { p.Raw(pick.Song.Key, pct, "studio"), p.Raw(bside.Song.Key, pct, "studio") };
            var session = c.RecordSingle(p.S, pick.Song.Key, bside.Song.Key, takes);
            p.S = session.State;
            if (session.Value.Recordings.Count == 0) return 14;
            var release = c.ScheduleSingle(p.S, session.Value.Recordings[0].Id, session.Value.Recordings[1].Id, p.S.Today.AddDays(t.MinDaysToRelease));
            p.S = release.State;
            int id = release.Value.ASide;
            if (promoteSmall) p.S = c.Promote(p.S, id, PromotionKind.CampaignSmall).State;
            if (big) p.S = c.Promote(p.S, id, PromotionKind.CampaignBig).State;
            if (video) p.S = c.Promote(p.S, id, PromotionKind.Video).State;
            if (pitch) p.S = c.Promote(p.S, id, PromotionKind.RadioPitch).State;
            return every;
        }

        static List<RepertoireEntry> Unreleased(Rig rig, Player p) =>
            p.S.Repertoire.Values.Where(e => RepertoireRules.IsMastered(e, rig.World.Tuning) && !p.S.Recordings.Any(r => r.SongKey == e.Song.Key)).ToList();

        /// <summary>When the band is running low on unrecorded mastered songs, it adopts and masters the next best library songs for its strategy.</summary>
        static void EnsureMaterial(Rig rig, Player p, string strategy, Run run, double pct)
        {
            if (Unreleased(rig, p).Count >= 4) return;
            var fresh = rig.Library.Where(s => !p.S.Repertoire.ContainsKey(s.Key))
                .OrderByDescending(s => Score(rig, p, strategy, run, s.Key, false)).ThenBy(s => s.Key, StringComparer.Ordinal).Take(6).ToList();
            if (fresh.Count == 0) return;
            foreach (var s in fresh) p.S = rig.Career.Adopt(p.S, s).State;
            p.RehearseToMastery(fresh.Select(s => s.Key), pct);
            run.Adopted += fresh.Count;
        }

        /// <summary>How much the strategy wants this song as its next single (also used to choose new material).</summary>
        static double Score(Rig rig, Player p, string strategy, Run run, string key, bool inRepertoire)
        {
            string home = run.Home;
            double Home() => rig.Fit(key, home);
            double Others() => rig.World.Scenes.Where(s => s.Id != home).Average(s => rig.Fit(key, s.Id));
            switch (strategy)
            {
                case "livefav":
                    if (!inRepertoire) return Home();
                    return p.S.Reputation.TryGetValue(key, out var r) && r.TimesPlayedLive + r.TimesSimulated > 0 ? 10 + r.BestReaction : Home();
                case "untested":
                    bool never = !p.S.Reputation.TryGetValue(key, out var u) || u.TimesPlayedLive + u.TimesSimulated == 0;
                    return (never ? 10 : 0) + Home();
                case "niche": return Home() - Others();
                case "crossover": return rig.World.Scenes.Sum(s => Math.Max(0, rig.Fit(key, s.Id)) * Listening.WorldSize(rig.World.Tuning.Release, s.Id)) / 1e5;
                case "followup":
                    var hit = Hit(p);
                    if (hit == null) return Home();
                    // Chase the hit: the song that sounds most like it (closest scene fit profile).
                    return -rig.World.Scenes.Sum(s => Math.Pow(rig.Fit(key, s.Id) - rig.Fit(hit, s.Id), 2));
                default: return Home();
            }
        }

        /// <summary>The band's breakthrough, if it has had one: a single at 3x its other singles' usual peak and at least 20k.</summary>
        static string Hit(Player p)
        {
            var singles = p.S.Recordings.Where(r => r.ReleasedOn.HasValue && r.WeeklyListens.Count > 0).ToList();
            if (singles.Count < 2) return null;
            var peaks = singles.Select(r => r.PeakListens).OrderBy(x => x).ToList();
            int med = peaks[peaks.Count / 2];
            var best = singles.OrderByDescending(r => r.PeakListens).First();
            return best.PeakListens >= 20000 && best.PeakListens >= 3 * med ? best.SongKey : null;
        }

        /// <summary>Reinvention: halfway through, the band turns to another scene's songs (adopted and mastered), plays them and releases them.</summary>
        static void Reinvent(Rig rig, Player p, Run run, SetOpts opts, double pct)
        {
            var others = rig.World.Scenes.Select(s => s.Id).Where(s => s != run.Scene).ToList();
            string to = others[Rng.For(p.Seed, "reinvent", run.Scene).Int(0, others.Count)];
            var songs = rig.TopFit(to, 30);
            foreach (var s in songs.Where(s => !p.S.Repertoire.ContainsKey(s.Key)))
            {
                p.S = rig.Career.Adopt(p.S, s).State;
                run.Adopted++;
            }

            p.RehearseToMastery(songs.Select(s => s.Key), pct);
            opts.Pool = songs.Select(s => s.Key).ToList();
            run.Home = to;
        }

        // ---- stories ----

        static Breakdown FindPart(Breakdown b, string label)
        {
            if (b == null) return null;
            if (b.Label == label) return b;
            foreach (var p in b.Parts)
            {
                var f = FindPart(p, label);
                if (f != null) return f;
            }

            return null;
        }

        /// <summary>
        /// Finds the career's stories from its gig log and its singles: a song whose debut was lukewarm, released anyway,
        /// became a hit and was later sung back; and the reverse, a live favourite that flopped as a record.
        /// </summary>
        static void Stories(Rig rig, Run run, double typical)
        {
            double warm = rig.World.Tuning.Words.ReactionWarm;
            var gigs = run.P.Log.Where(l => !l.Cancelled && l.Result != null).ToList();
            var top3 = run.Singles.OrderByDescending(x => x.Rec.PeakListens).Take(3).ToList();
            foreach (var s in run.Singles)
            {
                string key = s.Rec.SongKey;
                var released = s.Rec.ReleasedOn.Value;
                var plays = gigs.SelectMany(g => g.Result.Slots.Where(x => x.SongKey == key && x.Performance.Outcome != SlotOutcome.Skipped).Select(x => (g, x))).ToList();
                var before = plays.Where(x => x.g.Date < released).ToList();
                if (before.Count >= 2 && before.Average(x => x.x.Reaction.Reaction) >= warm && s.Shapes.Contains("flop"))
                    run.LiveFavFlops.Add(string.Format("'{0}' averaged {1:0.00} over {2} gigs before its release on {3}, then flopped as a record: peak {4}, {5} fans won",
                        s.Title, before.Average(x => x.x.Reaction.Reaction), before.Count, released, s.Rec.PeakListens, s.Rec.FansWon));

                if (before.Count == 0) continue;
                var debut = before[0];
                if (debut.x.Reaction.Reaction >= warm) continue;
                bool hit = s.Rec.PeakListens >= 2 * typical && (top3.Contains(s) || s.Shapes.Contains("grower") || s.Shapes.Contains("breakthrough"));
                if (!hit) continue;
                foreach (var (g, x) in plays.Where(x => x.g.Date.Day >= released.Day + 56))
                {
                    double share = FindPart(g.Result.Breakdown, "Released songs")?.Find(key)?.Value ?? 0;
                    if (g.Result.SungBackSong == key || (share >= 0.5 && x.Reaction.Reaction >= warm))
                    {
                        run.Stories.Add(string.Format("'{0}' debuted lukewarm ({1:0.00}) at {2} on {3}; released {4}, peaked at {5}/week in week {6}; sung back at {7} on {8} ({9:0}% knew it, reaction {10:0.00})",
                            s.Title, debut.x.Reaction.Reaction, debut.g.VenueId, debut.g.Date, released, s.Rec.PeakListens, s.Rec.PeakWeek, g.VenueId, g.Date, share * 100, x.Reaction.Reaction));
                        break;
                    }
                }
            }
        }

        // ---- shapes (CareerSim's own definitions, for balancing only) ----

        /// <summary>
        /// The shapes. Relative to the band's own singles where it matters (a flop for a big band can still be thousands of
        /// listens): <paramref name="typical"/> is the median first-half-year peak of the band's singles.
        /// </summary>
        public static double FlopPlays = 1.6;

        static void Classify(Single s, double typical)
        {
            var L = s.Listens;
            if (L.Count < 8) return;
            int At(int w) => w - 1 < L.Count ? L[w - 1] : L.Last();
            int early = L.Take(26).Max();
            int ew = L.IndexOf(early) + 1;
            double perHead = s.Rec.TotalListens / Math.Max(1, Aware(s.Rec));
            // Flop: the people who heard it rarely came back to it (under FlopPlays plays per head over its life, however
            // many were reached), or it was well below the band's usual and gone fast (a quarter of its peak by week 12).
            if (perHead < FlopPlays || (At(12) < 0.25 * early && early < 0.4 * typical)) s.Shapes.Add("flop");
            // Instant hit: big for the band, peaks in the first three weeks, mostly gone by week 12.
            if (ew <= 3 && early >= 1.5 * typical && At(12) < 0.3 * early) s.Shapes.Add("instant");
            // Slow grower: peaks after week 6 at three times its first week or more.
            if (ew >= 6 && early >= 3 * Math.Max(1, L[0])) s.Shapes.Add("grower");
            // Breakthrough: after the first month, a week of 4x the week before, to twice the band's usual peak.
            for (int i = 4; i < L.Count; i++)
                if (L[i] >= 2 * typical && L[i] >= 4 * Math.Max(1, L[i - 1])) { s.Shapes.Add("breakthrough"); break; }
            // Cult favourite: a modest peak, then a steady following: never below a fifth of its peak in its second year,
            // still 200+ two years on, and not lifted by a later revival.
            if (L.Count >= 104 && early < 1.5 * typical && At(104) >= 200 && L.Skip(51).Take(53).Min() >= 0.2 * early && L.Skip(26).Take(78).Max() <= 1.5 * early)
                s.Shapes.Add("cult");
            // Rediscovered: it went quiet (under 30% of its first run) and later, after its first half year, beat its first run by half.
            int quiet = L.Count > 8 ? L.FindIndex(8, x => x < 0.3 * early) : -1;
            if (quiet >= 0)
                for (int i = Math.Max(quiet + 1, 26); i < L.Count; i++)
                    if (L[i] > 1.5 * early && L[i] >= 500) { s.Shapes.Add("rediscovered"); break; }
        }

        static void Detail(Run r)
        {
            var p = r.P;
            Console.WriteLine("=== {0} band, strategy {1}, seed {2} ({3}) ===", r.Scene, r.Strategy, r.Seed, r.Bucket);
            Console.WriteLine("London fans {0}, elsewhere {1}, funds {2}, first sell-out gig {3}, top tier {4} (sold out {5}), radio adds {6}, sparks {7}, songs adopted {8}",
                p.Fans, p.S.Fans.Values.Sum(f => f.ElsewhereCasual + f.ElsewhereDevoted), p.S.Funds, r.FirstSellOut, r.MaxTier, r.MaxSoldTier, r.RadioAdds, r.Sparks, r.Adopted);
            Console.WriteLine("Fans won by A-sides {0}, by B-sides {1}; biggest B-sides: {2}", p.S.Recordings.Where(x => !x.BSide).Sum(x => x.FansWon), p.S.Recordings.Where(x => x.BSide).Sum(x => x.FansWon),
                string.Join(", ", p.S.Recordings.Where(x => x.BSide).OrderByDescending(x => x.FansWon).Take(3).Select(x => p.S.Repertoire[x.SongKey].Song.Title + " " + x.FansWon + " fans, peak " + x.PeakListens)));
            Console.WriteLine("Fans by scene (London+elsewhere): " + string.Join(", ", p.S.Fans.Where(f => f.Value.Everywhere > 0).OrderByDescending(f => f.Value.Everywhere).Select(f => f.Key + " " + f.Value.Everywhere)));
            foreach (var y in r.Years) Console.WriteLine("  year {0}: London fans {1}", y.year, y.london);
            Console.WriteLine();
            var t = p.R.World.Tuning.Release;
            foreach (var s in r.Singles)
            {
                var L = s.Listens;
                Console.WriteLine("{0} ({1}) pop {2:0} fans won {3}, heard by {4:0}, total {5}, peak {6} @w{7}, sparks {8} {9} [{10}]", s.Title, s.Rec.ReleasedOn, s.Rec.Popularity, s.Rec.FansWon, Aware(s.Rec),
                    s.Rec.TotalListens, s.Rec.PeakListens, s.Rec.PeakWeek, s.Rec.Sparks, s.Promo, string.Join(",", s.Shapes));
                Console.WriteLine("   appeal: " + string.Join("  ", p.R.World.Scenes.Select(sc => (sc.Id, a: Listening.Appeal(p.R.World, p.S, s.Rec, sc.Id))).OrderByDescending(x => x.a).Take(3)
                    .Select(x => string.Format("{0} {1:0.00} (like {2:0.00}, R {3:0.00})", x.Id, x.a, Listening.Like(t, x.a), Listening.Like(t, x.a) * t.Wom * Listening.Attach(t, x.a)))));
                Console.WriteLine("   weeks 1-12: " + string.Join(" ", L.Take(12)));
                if (L.Count > 12) Console.WriteLine("   every 8th week after: " + string.Join(" ", L.Skip(12).Where((x, i) => i % 8 == 0)));
                Console.WriteLine("   by scene: " + string.Join("  ", s.Rec.Scenes.OrderByDescending(kv => kv.Value.FansHeard + kv.Value.PublicAware).Take(4)
                    .Select(kv => kv.Key + " fans heard " + (int) kv.Value.FansHeard + " public " + (int) kv.Value.PublicAware + " eng " + (int) kv.Value.Engaged + " core " + (int) kv.Value.Core)));
            }

            foreach (var a in p.S.Airplay) Console.WriteLine("radio: {0} station played #{1} from {2} for {3} weeks{4}", a.SceneId, a.RecordingId, a.AddedOn, a.Weeks, a.Pitched ? " (pitched)" : "");
        }
    }
}
