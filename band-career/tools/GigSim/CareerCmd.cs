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
    static partial class CareerCmd
    {
        public static readonly string[] Strategies =
        {
            "live", "quarterly", "onebig", "frequent", "livefav", "untested", "niche", "crossover",
            "underground", "inconsistent", "reinvention", "followup", "yearlybig",
        };

        public static readonly string[] Shapes = { "flop", "instant", "grower", "breakthrough", "cult", "rediscovered" };

        /// <summary>Career outcome buckets, lowest first (see Bucket()).</summary>
        public static readonly string[] Buckets = { "obscure", "modest", "niche", "major", "exceptional" };

        internal sealed class Single
        {
            public Recording Rec;
            public string Title;
            public List<int> Listens;
            public string Promo = "";
            /// <summary>Word of mouth's reproduction in the record's best scene: like x Wom x attach (above 1 it spreads on its own).</summary>
            public double R;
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
            /// <summary>
            /// 12-16 (Yaniv: "what's a sellout? the size of the venue matters"): months from the career's start to the first sold-out
            /// gig in a room of at least each tier (index 1..5: up to 150, 400, 1,000, 2,500, 5,000); -1 = never. Time, not gig count,
            /// so a band that gets there through a big single shows it.
            /// </summary>
            public int[] SoldTierMonths = { -1, -1, -1, -1, -1, -1 };
            /// <summary>12-16: months to the first gig played to at least 50, 100, 250, 500, 1,000, 5,000 people (-1 never), whatever the room.</summary>
            public int[] CrowdMonths = { -1, -1, -1, -1, -1, -1 };
            /// <summary>Effort: gigs played and records released (singles, EPs and albums).</summary>
            public int GigsPlayed, SinglesOut, LongOut;
            /// <summary>Every listen of every released recording over the career.</summary>
            public long TotalListens;
            public string Bucket = "obscure";
            public List<string> Stories = new List<string>(), LiveFavFlops = new List<string>(), StoriesOld = new List<string>();
            /// <summary>Debut reactions of every song that met the rest of the story (hit, sung back later), whatever its debut.</summary>
            public List<double> StoryDebuts = new List<double>();
            // Live and audience diagnostics (scene tendencies, step 4 of the 12-16 pass).
            public double AvgAttendance, AvgFill, DevotedShare;
            public int GigFansWon, Drifted;
            // Release diagnostics (frequent singles): band listens per week by year, records on air at once, super-critical records.
            public double[] BandListensByYear;
            public double OnAirAvg;
            public int SuperCritical;
            public double SuperCriticalFanShare;
            public Player P;
            /// <summary>Album strategies' plan and records (CareerAlbums.cs).</summary>
            public AlbumExtras A = new AlbumExtras();
            public int London => Years.Last().london;
            public int Elsewhere => Years.Last().elsewhere;
            public int Best => Singles.Count == 0 ? 0 : Singles.Max(x => x.Rec.PeakListens);
        }

        public static int Run_(Rig rig, Dictionary<string, string> a)
        {
            var scenes = a.Get("scenes", "indie,rock,pop,punk,metal,folk,prog").Split(',');
            var strategies = ExpandStrategies(a.Get("strategies", string.Join(",", Strategies)));
            int years = a.Int("years", 5);
            int seeds = a.Int("seeds", 6);
            double pct = a.Dbl("percent", 0.93);
            bool detail = a.ContainsKey("detail");
            DiagOn = a.ContainsKey("diag");
            GigPattern = a.Get("gigs", "weekly");
            Promo = a.Get("promo", "");
            if (Promo != "") Console.WriteLine("Promotion for every single: " + Promo + " (none; small = small campaign + radio pitch; big = big campaign + video + radio pitch)");
            BookingStyle = a.Get("booking", "balanced"); // 12-16: benchmarks use balanced booking (ChatGPT); ambitious was the old default
            Console.WriteLine("Booking style: " + BookingStyle + " (conservative = rooms it expects to sell out; balanced = rooms it expects three-quarters full; ambitious = the biggest that accepts)");
            if (GigPattern != "weekly") Console.WriteLine("Gig pattern: " + GigPattern + " (weekly = book whenever possible; monthly = at most one gig every four weeks; studiofirst = no gigs in year one, then weekly)");
            FlopPlays = a.Dbl("flopplays", FlopPlays);
            Override(rig.World, a.Get("set", ""));

            if (detail)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var r = Play(rig, scenes[0], strategies[0], a.Int("seed", 1), years, pct);
                Console.WriteLine("({0:0.0}s, final state {1:0} KB)", sw.Elapsed.TotalSeconds, r.P.S.ToJson().Length / 1024.0);
                Detail(r);
                return 0;
            }

            // Every career is independent: run strategies x scenes x seeds all at once.
            // A Q7 approach picks its own home scene: the scenes then only vary the seed.
            var jobs = (from st in strategies from sc in scenes from sd in Enumerable.Range(1, seeds)
                select (st, sc, sd: IsQ7(st) && st != "q7-reinvent" ? sd + 100 * Array.IndexOf(scenes, sc) : sd)).ToList();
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
            Console.WriteLine("Sell-outs by room size (12-16): share of careers that sold out a room of at least that size, and the median months from the start");
            Console.WriteLine("to the first one (among those that did). Rooms: tier 1 up to 150, 2 up to 400, 3 up to 1,000, 4 up to 2,500, 5 up to 5,000.");
            Console.WriteLine("Record side: every listen over the career, listens a week in the last year, the best single's best week (medians).");
            Console.WriteLine("{0,-13}{1,12}{2,12}{3,12}{4,12}{5,12}{6,14}{7,12}{8,12}", "strategy", "<=150", "<=400", "<=1,000", "<=2,500", "<=5,000", "all listens", "wk last yr", "best wk");
            foreach (var st in strategies)
            {
                var runs = all.Where(r => r.Strategy == st).ToList();
                string Cell(int k)
                {
                    var got = runs.Where(r => r.SoldTierMonths[k] >= 0).Select(r => r.SoldTierMonths[k]).ToList();
                    return got.Count == 0 ? "0%" : (100.0 * got.Count / runs.Count).ToString("0") + "% " + Med(got) + "mo";
                }

                Console.WriteLine("{0,-13}{1,12}{2,12}{3,12}{4,12}{5,12}{6,14}{7,12}{8,12}", st, Cell(1), Cell(2), Cell(3), Cell(4), Cell(5),
                    MedL(runs.Select(r => r.TotalListens)), runs.Count == 0 || runs[0].BandListensByYear == null ? "-" : MedD(runs.Select(r => r.BandListensByYear.Last())).ToString("0"),
                    Med(runs.Select(r => r.Best)));
            }

            Console.WriteLine();
            Console.WriteLine("Crowds and effort (12-16): months to the first gig played to at least that many people (share of careers that got there),");
            Console.WriteLine("whatever the room; then effort over the career: gigs played, singles, EPs and albums released (medians).");
            Console.WriteLine("{0,-13}{1,11}{2,11}{3,11}{4,11}{5,11}{6,11}{7,7}{8,7}{9,7}", "strategy", "50", "100", "250", "500", "1,000", "5,000", "gigs", "sngls", "EP/LP");
            foreach (var st in strategies)
            {
                var runs = all.Where(r => r.Strategy == st).ToList();
                string Cell(int k)
                {
                    var got = runs.Where(r => r.CrowdMonths[k] >= 0).Select(r => r.CrowdMonths[k]).ToList();
                    return got.Count == 0 ? "-" : Med(got) + "mo " + (100.0 * got.Count / runs.Count).ToString("0") + "%";
                }

                Console.WriteLine("{0,-13}{1,11}{2,11}{3,11}{4,11}{5,11}{6,11}{7,7}{8,7}{9,7}", st, Cell(0), Cell(1), Cell(2), Cell(3), Cell(4), Cell(5),
                    Med(runs.Select(r => r.GigsPlayed)), Med(runs.Select(r => r.SinglesOut)), Med(runs.Select(r => r.LongOut)));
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

            Measures(all, strategies, scenes, years);
            AlbumReport(rig, all, strategies, years);
            if (DiagOn) DiagReport(rig, all, strategies);
            if (a.ContainsKey("scene-table")) SceneTable(rig, all, scenes, years);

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
            BSides(all);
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
            Console.WriteLine("Stories. 'Doubted then sung back': a song's live debut went down badly (below words.reactionFlat, the 'Poor' words or worse), it was released anyway, became one of the band's hits");
            Console.WriteLine("(2x the band's usual peak, and a top 3 single, a grower or a breakthrough), and 8+ weeks after release a crowd sang it back (or half the crowd knew it, Warm).");
            Console.WriteLine("'Live favourite, record flop': played live 2+ times before release at Warm or better on average, then the single flopped.");
            foreach (var st in strategies.Where(x => x != "live"))
            {
                var runs = all.Where(r => r.Strategy == st).ToList();
                Console.WriteLine("  {0,-13} doubted then sung back: {1,3} songs in {2,3} of {3} careers (old rule, debut below Warm: {6,3} careers)   live favourite, record flop: {4,3} songs in {5,3} careers",
                    st, runs.Sum(r => r.Stories.Count), runs.Count(r => r.Stories.Count > 0), runs.Count, runs.Sum(r => r.LiveFavFlops.Count), runs.Count(r => r.LiveFavFlops.Count > 0),
                    runs.Count(r => r.StoriesOld.Count > 0));
            }

            {
                var rel = all.Where(r => r.Strategy != "live").ToList();
                Console.WriteLine("  all release careers: {0} of {1} ({2:0.0}%) have the story; old rule {3} ({4:0.0}%); first sung back at all (any song): {5} ({6:0.0}%)",
                    rel.Count(r => r.Stories.Count > 0), rel.Count, 100.0 * rel.Count(r => r.Stories.Count > 0) / rel.Count,
                    rel.Count(r => r.StoriesOld.Count > 0), 100.0 * rel.Count(r => r.StoriesOld.Count > 0) / rel.Count,
                    rel.Count(r => r.P.S.FirstSungBackDone), 100.0 * rel.Count(r => r.P.S.FirstSungBackDone) / rel.Count);
                Console.WriteLine("  the same story by debut threshold (% of release careers): debut below -0.2: {0:0.0}%, below -0.1 (Poor or worse, the rule): {1:0.0}%, below 0: {2:0.0}%, below 0.1 (Flat or worse): {3:0.0}%, below 0.3 (old): {4:0.0}%",
                    100.0 * rel.Count(r => r.StoryDebuts.Any(x => x < -0.2)) / rel.Count, 100.0 * rel.Count(r => r.StoryDebuts.Any(x => x < -0.1)) / rel.Count,
                    100.0 * rel.Count(r => r.StoryDebuts.Any(x => x < 0)) / rel.Count, 100.0 * rel.Count(r => r.StoryDebuts.Any(x => x < 0.1)) / rel.Count,
                    100.0 * rel.Count(r => r.StoryDebuts.Any(x => x < 0.3)) / rel.Count);
                var debuts = rel.SelectMany(r => r.P.Log.Where(l => !l.Cancelled && l.Result != null).SelectMany(l => l.Result.Slots.Where(x => x.Debuted && x.Reaction != null).Select(x => x.Reaction.Reaction))).ToList();
                if (debuts.Count > 0)
                    Console.WriteLine("  all live debuts ({0}): below -0.1 {1:0.0}%, -0.1 to 0.1 {2:0.0}%, 0.1 to 0.3 {3:0.0}%, 0.3+ {4:0.0}%", debuts.Count,
                        100.0 * debuts.Count(x => x < -0.1) / debuts.Count, 100.0 * debuts.Count(x => x >= -0.1 && x < 0.1) / debuts.Count,
                        100.0 * debuts.Count(x => x >= 0.1 && x < 0.3) / debuts.Count, 100.0 * debuts.Count(x => x >= 0.3) / debuts.Count);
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

        /// <summary>
        /// --set Name=value,Name=value for a tuning run without rebuilding. A bare name is a ReleaseTuning field
        /// (Wom=1.6); WorldSize.pop=... sets one scene's world size; a dotted path walks the Tuning
        /// (Reception.FitKnee=0.45, Reception.Resonance.Large=0.3, Resolution.ConvLocal=1.2, Events.Enabled=true); Scene.punk.Devotion=1.3 sets scene data.
        /// </summary>
        public static void Override(World world, string spec)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var part in spec.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split('=');
                if (kv.Length != 2) throw new ArgumentException("--set wants Name=value, got " + part);
                var t = world.Tuning.Release;
                if (kv[0].StartsWith("WorldSize.")) { t.WorldSize[kv[0].Substring(10)] = int.Parse(kv[1]); continue; }
                object target = t;
                var path = kv[0].Split('.');
                if (path[0] == "Scene" && path.Length == 3) { target = world.Scene(path[1]); path = new[] { path[2] }; }
                else if (path.Length > 1)
                {
                    target = world.Tuning;
                    for (int i = 0; i < path.Length - 1; i++)
                        target = (target.GetType().GetField(path[i]) ?? throw new ArgumentException("no tuning field " + path[i])).GetValue(target);
                    path = new[] { path[path.Length - 1] };
                }

                var f = target.GetType().GetField(path[0]) ?? throw new ArgumentException("no tuning field " + kv[0]);
                if (f.FieldType == typeof(bool)) f.SetValue(target, bool.Parse(kv[1]));
                else f.SetValue(target, Convert.ChangeType(double.Parse(kv[1], inv), f.FieldType, inv));
            }
        }

        // ---- the three measures, scene tendencies, B-sides, release diagnostics ----

        static string Pc(int n, int of) => of == 0 ? "-" : (100.0 * n / of).ToString("0");

        static void Measures(List<Run> all, string[] strategies, string[] scenes, int years)
        {
            Console.WriteLine();
            Console.WriteLine("Three measures, kept apart (the buckets mix them). Live stature: biggest tier sold out (% of careers at tier <=2 / 3 / 4 / 5, median).");
            Console.WriteLine("Recording success: best single's peak week and the catalogue's total listens over the career (medians). Audience: London and elsewhere fans (medians).");
            Console.WriteLine("  {0,-13}{1,24}{2,14}{3,16}{4,10}{5,10}", "", "live: <=2/3/4/5 (med)", "best single", "total listens", "London", "else");
            foreach (var st in strategies)
            {
                var rs = all.Where(r => r.Strategy == st).ToList();
                if (rs.Count == 0) continue;
                string live = string.Join("/", new[] { rs.Count(r => r.MaxSoldTier <= 2), rs.Count(r => r.MaxSoldTier == 3), rs.Count(r => r.MaxSoldTier == 4), rs.Count(r => r.MaxSoldTier == 5) }.Select(n => Pc(n, rs.Count)))
                              + " (" + Med(rs.Select(r => r.MaxSoldTier)) + ")";
                Console.WriteLine("  {0,-13}{1,24}{2,14}{3,16}{4,10}{5,10}", st, live, Med(rs.Select(r => r.Best)),
                    Med(rs.Select(r => (int) Math.Min(int.MaxValue, r.P.S.Recordings.Sum(x => x.TotalListens)))), Med(rs.Select(r => r.London)), Med(rs.Select(r => r.Elsewhere)));
            }

            Console.WriteLine();
            Console.WriteLine("Scene audiences (all strategies but live; live-only in brackets): London fans, mean gig attendance and fill, devoted share of London fans,");
            Console.WriteLine("fans won at gigs, fans lost to bad nights (drifted) and retained share (1 - drifted / won at gigs), first sell-out gig, median medians.");
            foreach (var sc in scenes)
            {
                var rs = all.Where(r => r.Scene == sc && r.Strategy != "live").ToList();
                var lv = all.Where(r => r.Scene == sc && r.Strategy == "live").ToList();
                if (rs.Count == 0) continue;
                string Line(List<Run> x) => x.Count == 0 ? "-" : string.Format("London {0}, attendance {1:0} (fill {2:0}%), devoted {3:0}%, gig fans {4}, drifted {5}, retained {6:0.0}%, first sell-out gig {7}",
                    Med(x.Select(r => r.London)), MedD(x.Select(r => r.AvgAttendance)), 100 * MedD(x.Select(r => r.AvgFill)), 100 * MedD(x.Select(r => r.DevotedShare)),
                    Med(x.Select(r => r.GigFansWon)), Med(x.Select(r => r.Drifted)), 100 * MedD(x.Select(r => 1 - r.Drifted / Math.Max(1.0, r.GigFansWon))), Med(x.Where(r => r.FirstSellOut > 0).Select(r => r.FirstSellOut)));
                Console.WriteLine("  {0,-6} {1}", sc, Line(rs));
                Console.WriteLine("  {0,-6} [live only: {1}]", "", Line(lv));
            }

            Console.WriteLine();
            Console.WriteLine("Matched quarterly vs live-only (same scene and seed): London fans at year {0}, quarterly / live ratio, and how often quarterly has more.", years);
            foreach (var sc in scenes)
            {
                var pairs = all.Where(r => r.Scene == sc && r.Strategy == "quarterly")
                    .Select(q => (q, l: all.FirstOrDefault(r => r.Scene == sc && r.Strategy == "live" && r.Seed == q.Seed))).Where(x => x.l != null).OrderBy(x => x.q.Seed).ToList();
                if (pairs.Count == 0) continue;
                Console.WriteLine("  {0,-6} median ratio {1:0.00}, quarterly ahead in {2} of {3} seeds; quarterly {4} vs live {5} (medians){6}", sc,
                    MedD(pairs.Select(x => x.q.London / Math.Max(1.0, x.l.London))), pairs.Count(x => x.q.London > x.l.London), pairs.Count,
                    Med(pairs.Select(x => x.q.London)), Med(pairs.Select(x => x.l.London)),
                    sc == "indie" ? "\n         seed: quarterly/live " + string.Join("  ", pairs.Select(x => x.q.Seed + ": " + x.q.London + "/" + x.l.London)) : "");
            }

            var rel = strategies.Where(x => x != "live").ToList();
            Console.WriteLine();
            Console.WriteLine("Release diagnostics: the band's weekly listens (all its records) by year, records on a station playlist at once (mean over weeks),");
            Console.WriteLine("super-critical records (best-scene R = like x Wom x attach above 1, so word of mouth grows on its own) per career, share of release fans from them.");
            foreach (var st in rel)
            {
                var rs = all.Where(r => r.Strategy == st && r.BandListensByYear != null).ToList();
                if (rs.Count == 0) continue;
                Console.WriteLine("  {0,-13} listens/wk {1}   on air {2:0.00}   super-critical per career {3:0.00} (any: {4}%), fans from them {5:0}% (mean over careers)", st,
                    string.Join(" / ", Enumerable.Range(0, years).Select(y => MedD(rs.Select(r => r.BandListensByYear[y])).ToString("0"))),
                    rs.Average(r => r.OnAirAvg), rs.Average(r => (double) r.SuperCritical), Pc(rs.Count(r => r.SuperCritical > 0), rs.Count),
                    100 * rs.Average(r => r.SuperCriticalFanShare));
            }
        }

        /// <summary>B-sides as the career's biggest record, split by how many B-sides the band released (chance level = B-sides / all records).</summary>
        static void BSides(List<Run> all)
        {
            var rs = all.Where(r => r.Singles.Count > 0).ToList();
            var bins = new[] { (1, 3), (4, 8), (9, 14), (15, 20), (21, 40), (41, 999) };
            Console.WriteLine("B-side is the career's biggest record, by B-sides released: careers, % biggest is a B-side, chance level (B-sides' share of records), and B-sides super-critical / A-sides super-critical (% of records)");
            foreach (var (lo, hi) in bins)
            {
                var x = rs.Where(r => { int n = r.Singles.Count(s => s.Rec.BSide); return n >= lo && n <= hi; }).ToList();
                if (x.Count == 0) continue;
                var bs = x.SelectMany(r => r.Singles.Where(s => s.Rec.BSide)).ToList();
                var asd = x.SelectMany(r => r.Singles.Where(s => !s.Rec.BSide)).ToList();
                Console.WriteLine("  {0,3}-{1,-3} B-sides: {2,4} careers, biggest is a B-side {3,3}%, chance {4,3:0}%, super-critical B {5:0} / A {6:0}%", lo, hi, x.Count,
                    Pc(x.Count(r => r.Singles.OrderByDescending(s => s.Rec.PeakListens).First().Rec.BSide), x.Count),
                    100 * x.Average(r => r.Singles.Count(s => s.Rec.BSide) / (double) r.Singles.Count),
                    bs.Count == 0 ? 0 : 100.0 * bs.Count(s => s.R > 1) / bs.Count, asd.Count == 0 ? 0 : 100.0 * asd.Count(s => s.R > 1) / asd.Count);
            }

            var rel = rs.Where(r => r.Singles.Any(s => s.Rec.BSide)).ToList();
            var big = rel.Where(r => r.Singles.OrderByDescending(s => s.Rec.PeakListens).First().Rec.BSide).ToList();
            Console.WriteLine("  all: {0} of {1} release careers ({2}%) have a B-side as the biggest record; of those B-sides, {3}% are super-critical (R > 1)", big.Count, rel.Count, Pc(big.Count, rel.Count),
                Pc(big.Count(r => r.Singles.OrderByDescending(s => s.Rec.PeakListens).First().R > 1), big.Count));
            var ex = big.OrderBy(r => r.Seed).ThenBy(r => r.Scene).Take(2).ToList();
            foreach (var r in ex)
            {
                var s = r.Singles.OrderByDescending(q => q.Rec.PeakListens).First();
                Console.WriteLine("  example: {0}/{1}/seed {2}: {3}, released {4}, R {5:0.00}, weeks 1-8 {6}, peak {7} in week {8}, {9} fans, sparks {10}", r.Scene, r.Strategy, r.Seed, s.Title,
                    s.Rec.ReleasedOn, s.R, string.Join(" ", s.Listens.Take(8)), s.Rec.PeakListens, s.Rec.PeakWeek, s.Rec.FansWon, s.Rec.Sparks);
            }
        }

        static string Med(IEnumerable<int> xs) => Pct(xs, 0.5);
        static string MedL(IEnumerable<long> xs)
        {
            var l = xs.OrderBy(x => x).ToList();
            return l.Count == 0 ? "0" : l[l.Count / 2].ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        }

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

        /// <summary>A career as Play runs it, with something set on the band first (RoadCmd: what it does on the road).</summary>
        internal static (Player p, int gigs) PlayWith(Rig rig, string scene, string strategy, int seed, int years, double pct, Action<Player> setup)
        {
            var r = Play(rig, scene, strategy, seed, years, pct, setup);
            return (r.P, r.GigsPlayed);
        }

        static Run Play(Rig rig, string scene, string strategy, int seed, int years, double pct, Action<Player> setup = null)
        {
            var ranked = IsQ7(strategy) ? ApproachLibrary(rig, strategy, scene, out scene) : rig.TopFit(scene, rig.Library.Count);
            var songs = rig.Career.StartingSongs(ranked.Skip(SongSkip).ToList(), FewHands ? 12 : 40).ToList(); // T53: one song per artist
            var p = new Player(rig, (ulong) seed, songs);
            setup?.Invoke(p);
            p.RehearseToMastery(songs.Select(x => x.Key), pct);
            var run = new Run { Scene = scene, Home = scene, Strategy = strategy, Seed = seed, P = p };
            var opts = new SetOpts { Pct = pct, Sim = FewHands };
            var set = Sets.Best(opts);
            var climb = Venues.Style(p.BookingStyle ?? BookingStyle);
            // Underground: small rooms only (up to 400), never chasing bigger venues.
            VenueFn venues = strategy == "underground" || strategy == "a-underground"
                ? (VenueFn) (pl => climb(pl).Where(id => rig.World.City.Venue(id).Tier <= 2).ToList())
                : climb;
            int end = years * 364;
            int nextRelease = 56; // first single after about two months
            int breakUntil = -1;
            bool reinvented = false;
            run.A.Venues = venues;
            run.A.Set = set;
            run.A.Opts = opts;
            if (DiagOn && IsAlbumStrategy(strategy)) AttachDiag(rig, p, run);

            while (p.S.Today.Day < end)
            {
                EveryMonth?.Invoke(p);
                p.PushWhatGrows();
                int until = Math.Min(end, p.S.Today.Day + 28);
                int before = p.S.Today.Day;

                if ((strategy == "reinvention" || strategy == "a-reinvention") && !reinvented && before >= end / 2)
                {
                    Reinvent(rig, p, run, opts, pct);
                    reinvented = true;
                }

                // Inconsistent: now and then the band stops gigging for two to four months.
                if ((strategy == "inconsistent" || strategy == "a-inconsistent") && before >= breakUntil && Rng.For(p.Seed, "break", before).Chance(0.1))
                {
                    int len = Rng.For(p.Seed, "breaklen", before).Int(56, 120);
                    breakUntil = before + len;
                    run.BreakDays += len;
                }

                bool onBreak = before < breakUntil;
                Func<Player, bool> book = onBreak ? _ => false : PatternBook(venues, p.GigPattern ?? GigPattern);
                p.Run(int.MaxValue, venues, set, until, book);
                // Make sure a month passes even when no venue would have us.
                while (p.S.Today.Day < until && !p.Pending.Any(b => b.Date.Day <= until))
                {
                    p.S = p.Step();
                    if (p.S.Today.Day == before) break;
                }

                if (strategy != "live" && p.S.Today.Day >= nextRelease)
                    nextRelease = p.S.Today.Day + (IsAlbumStrategy(strategy) ? AlbumAct(rig, p, strategy, run, pct) : Act(rig, p, strategy, run, pct));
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
                run.Singles.Add(new Single { Rec = rec, Title = p.S.Repertoire[rec.SongKey].Song.Title + (rec.BSide ? " (B-side)" : ""), Listens = rec.WeeklyListens, Promo = string.Join("+", kinds), R = R0(rig, p.S, rec) });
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
                int elsewhere = y == years ? p.S.Fans.Values.Sum(f => f.ElsewhereTotal) : 0; // elsewhere is only known at the end
                run.Years.Add((y, y == years ? p.Fans : london, elsewhere));
            }

            var played = p.Log.Where(l => !l.Cancelled).ToList();
            int so = played.FindIndex(l => l.SoldOut);
            run.FirstSellOut = so < 0 ? 0 : so + 1;
            run.MaxTier = played.Select(l => l.Tier).DefaultIfEmpty(0).Max();
            run.MaxSoldTier = played.Where(l => l.SoldOut).Select(l => l.Tier).DefaultIfEmpty(0).Max();
            for (int k = 1; k <= 5; k++)
            {
                var first = played.FirstOrDefault(l => l.SoldOut && l.Tier >= k);
                if (first != null) run.SoldTierMonths[k] = (int) Math.Round(first.Date.DaysSince(p.S.StartedOn) / 30.44);
            }
            run.TotalListens = p.S.Recordings.Sum(r => (long) r.TotalListens);
            for (int k = 0; k < CrowdMarks.Length; k++)
            {
                var first = played.FirstOrDefault(l => l.Attendance >= CrowdMarks[k]);
                if (first != null) run.CrowdMonths[k] = (int) Math.Round(first.Date.DaysSince(p.S.StartedOn) / 30.44);
            }
            run.GigsPlayed = played.Count;
            run.SinglesOut = p.S.Releases.Count(r => r.Kind == ReleaseKind.Single);
            run.LongOut = p.S.Releases.Count(r => r.Kind != ReleaseKind.Single);
            run.Funds = p.S.Funds;
            run.Bucket = Bucket(run);
            Diagnose(rig, run, played, years);
            if (IsAlbumStrategy(strategy)) AlbumStats(rig, run);
            return run;
        }

        /// <summary>R0 of a record: in its best scene, the share who like it x Wom x their attachment.</summary>
        internal static double R0(Rig rig, CareerState s, Recording rec)
        {
            var t = rig.World.Tuning.Release;
            return rig.World.Scenes.Max(sc => { double a = Listening.Appeal(rig.World, s, rec, sc.Id); return Listening.Like(t, a) * t.Wom * Listening.Attach(t, a); });
        }

        static void Diagnose(Rig rig, Run run, List<GigLine> played, int years)
        {
            var s = run.P.S;
            if (played.Count > 0)
            {
                run.AvgAttendance = played.Average(l => l.Attendance);
                run.AvgFill = played.Average(l => l.Capacity <= 0 ? 0 : l.Attendance / (double) l.Capacity);
            }

            int dev = s.Fans.Values.Sum(f => f.Devoted), tot = s.Fans.Values.Sum(f => f.Total);
            run.DevotedShare = tot == 0 ? 0 : dev / (double) tot;
            foreach (var l in played.Where(l => l.Result != null))
            {
                run.GigFansWon += l.Result.Fans.Sum(f => f.NewCasual);
                run.Drifted += l.Result.Fans.Sum(f => f.DriftedAway);
            }

            run.BandListensByYear = new double[years];
            var weekly = new Dictionary<int, double>();
            foreach (var r in s.Recordings.Where(r => r.ReleasedOn.HasValue))
                for (int i = 0; i < r.WeeklyListens.Count; i++)
                {
                    int wk = (r.ReleasedOn.Value.Day + 6) / 7 + i;
                    weekly[wk] = (weekly.TryGetValue(wk, out var v) ? v : 0) + r.WeeklyListens[i];
                }

            for (int y = 0; y < years; y++)
            {
                var ws = Enumerable.Range(y * 52, 52).Select(w => weekly.TryGetValue(w, out var v) ? v : 0).ToList();
                run.BandListensByYear[y] = ws.Average();
            }

            int weeks = years * 52;
            run.OnAirAvg = s.Airplay.Sum(a => (double) a.Weeks) / weeks;
            var sc = run.Singles.Where(x => x.R > 1).ToList();
            run.SuperCritical = sc.Count;
            int fansAll = run.Singles.Sum(x => x.Rec.FansWon);
            run.SuperCriticalFanShare = fansAll == 0 ? 0 : sc.Sum(x => x.Rec.FansWon) / (double) fansAll;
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

        /// <summary>12-16: how often the band gigs, crossed with every release strategy (--gigs weekly|monthly|studiofirst).</summary>
        static string GigPattern = "weekly";
        static string BookingStyle = "balanced";
        /// <summary>12-16: --promo none|small|big overrides every strategy's promotion (the investment benchmark); empty = the strategy's own.</summary>
        static string Promo = "";
        static readonly int[] CrowdMarks = { 50, 100, 250, 500, 1000, 5000 };

        static Func<Player, bool> PatternBook(VenueFn venues, string pattern = null)
        {
            switch (pattern ?? GigPattern)
            {
                case "monthly":
                    return pl => !pl.Pending.Any() && (pl.S.LastGigDate == null || pl.S.Today.DaysSince(pl.S.LastGigDate.Value) >= 28)
                                 && pl.BookFirst(venues(pl)) != null;
                case "studiofirst":
                    return pl => pl.S.Today.Day >= 364 && pl.BookFirst(venues(pl)) != null;
                default:
                    return null;
            }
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
                case "yearlybig":
                    every = 364; big = true; video = true; promoteSmall = false; break;
                case "inconsistent":
                    every = rng.Int(45, 270); promoteSmall = rng.Chance(0.5); pitch = rng.Chance(0.5); break;
            }

            // 12-16 investment benchmark (--promo): the same promotion for every single, whatever the strategy.
            if (Promo == "none" || p.RecordPromo >= 0) { promoteSmall = false; pitch = false; big = false; video = false; }
            else if (Promo == "small") { promoteSmall = true; pitch = true; big = false; video = false; }
            else if (Promo == "big") { promoteSmall = false; pitch = true; big = true; video = true; }

            EnsureMaterial(rig, p, strategy, run, pct);
            var unreleased = Unreleased(rig, p);
            if (unreleased.Count < 2) return 100000;
            var pick = unreleased.OrderByDescending(e => Score(rig, p, strategy, run, e.Song.Key, true)).ThenBy(e => e.Song.Key, StringComparer.Ordinal).First();
            var bside = unreleased.Where(e => e.Song.Key != pick.Song.Key).OrderBy(e => Rng.For(p.Seed, "bside", p.S.Today.Day, e.Song.Key).NextDouble()).First();

            int promo = (promoteSmall ? t.CampaignSmallCost : 0) + (pitch ? t.RadioPitchCost : 0) + (big ? t.CampaignBigCost : 0) + (video ? t.VideoCost : 0);
            var levels = p.StudioFor(new[] { pick.Song.Key, bside.Song.Key }, promo);
            if (levels == null) return 14; // save up, try again in two weeks

            var takes = new List<RawSlotResult> { p.Raw(pick.Song.Key, pct, "studio"), p.Raw(bside.Song.Key, pct, "studio") };
            var session = c.RecordSingle(p.S, pick.Song.Key, bside.Song.Key, takes, levels: levels);
            p.S = session.State;
            if (session.Value.Recordings.Count == 0) return 14;
            var release = c.ScheduleSingle(p.S, session.Value.Recordings[0].Id, session.Value.Recordings[1].Id, c.EarliestRelease(p.S, session.Value.Recordings[0].Id, session.Value.Recordings[1].Id));
            p.S = release.State;
            int id = release.Value.ASide;
            if (p.RecordPromo >= 0) p.PromoteRecord(id, false);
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
            var ranked = rig.Library.Where(s => !p.S.Repertoire.ContainsKey(s.Key))
                .OrderByDescending(s => Score(rig, p, strategy, run, s.Key, false)).ThenBy(s => s.Key, StringComparer.Ordinal);
            var fresh = rig.Career.NewMaterial(p.S, ranked.Skip(SongSkip), 6).ToList(); // T53: a few per artist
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
        static void Reinvent(Rig rig, Player p, Run run, SetOpts opts, double pct, string to = null, bool ratedOnly = false)
        {
            var others = rig.World.Scenes.Select(s => s.Id).Where(s => s != run.Scene).ToList();
            to ??= others[Rng.For(p.Seed, "reinvent", run.Scene).Int(0, others.Count)];
            var songs = ArtistVariety.Spread(ratedOnly ? Rated(rig, rig.TopFit(to, rig.Library.Count)) : rig.TopFit(to, rig.Library.Count), s => s.Artist, rig.World.Tuning.Variety.SuggestionsPerArtist, 30); // T53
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
            // The redemption story needs an actively bad debut: below words.reactionFlat, i.e. the "Poor" words ("fell flat",
            // "left them cold") or worse. A quiet or polite first hearing of an unfamiliar song is not a rejection.
            double bad = rig.World.Tuning.Words.ReactionFlat;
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
                bool badDebut = debut.x.Reaction.Reaction < bad;
                bool hit = s.Rec.PeakListens >= 2 * typical && (top3.Contains(s) || s.Shapes.Contains("grower") || s.Shapes.Contains("breakthrough"));
                if (!hit) continue;
                foreach (var (g, x) in plays.Where(x => x.g.Date.Day >= released.Day + 56))
                {
                    double share = FindPart(g.Result.Breakdown, "Released songs")?.Find(key)?.Value ?? 0;
                    if (g.Result.SungBackSong == key || (share >= 0.5 && x.Reaction.Reaction >= warm))
                    {
                        run.StoryDebuts.Add(debut.x.Reaction.Reaction);
                        (badDebut ? run.Stories : run.StoriesOld).Add(string.Format("'{0}' debuted at {1:0.00} at {2} on {3}; released {4}, peaked at {5}/week in week {6}; sung back at {7} on {8} ({9:0}% knew it, reaction {10:0.00})",
                            s.Title, debut.x.Reaction.Reaction, debut.g.VenueId, debut.g.Date, released, s.Rec.PeakListens, s.Rec.PeakWeek, g.VenueId, g.Date, share * 100, x.Reaction.Reaction));
                        if (badDebut) run.StoriesOld.Add(run.Stories.Last());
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

        internal static void Classify(Single s, double typical)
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
                p.Fans, p.S.Fans.Values.Sum(f => f.ElsewhereTotal), p.S.Funds, r.FirstSellOut, r.MaxTier, r.MaxSoldTier, r.RadioAdds, r.Sparks, r.Adopted);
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
