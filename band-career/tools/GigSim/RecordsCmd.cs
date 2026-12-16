using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// 12-16 records experiment: the same band, seed and gigs, only the release differs (none, single, four singles, EP, album,
    /// album with two advance singles) crossed with song quality (strong / typical / weak / one great + filler) and promotion
    /// (none / small / big). Money is unlimited. Writes one tab-separated line per run to --out; keeps no state after a run.
    /// records --scenes indie,pop --seeds 10 --out out/records-indie.tsv [--plans all|smoke|weakbig|hits] [--par 4] [--set Name=value]
    /// </summary>
    static class RecordsCmd
    {
        const int StopBooking = 168, StudioDay = 182, End = 728, Year = 364;

        sealed class Plan
        {
            public string Name, Format, Quality, Promo;
        }

        static List<Plan> Plans(string which)
        {
            var l = new List<Plan> { new Plan { Name = "none", Format = "none", Quality = "-", Promo = "-" } };
            if (which == "weakbig")
            {
                foreach (var q in new[] { "weak", "typical" }) foreach (var pr in new[] { "none", "big" }) l.Add(new Plan { Name = "single1/" + q + "/" + pr, Format = "single1", Quality = q, Promo = pr });
                return l;
            }

            if (which == "hits")
            {
                // 12-16 hit frequency: every kind of song, the cheap and the promoted single, and the strong unpromoted album.
                foreach (var q in new[] { "strong", "typical", "weak" }) l.Add(new Plan { Name = "single1/" + q + "/none", Format = "single1", Quality = q, Promo = "none" });
                l.Add(new Plan { Name = "single1/typical/small", Format = "single1", Quality = "typical", Promo = "small" });
                l.Add(new Plan { Name = "single1/weak/big", Format = "single1", Quality = "weak", Promo = "big" });
                foreach (var q in new[] { "strong", "typical" }) l.Add(new Plan { Name = "album/" + q + "/none", Format = "album", Quality = q, Promo = "none" });
                l.Add(new Plan { Name = "albsing/strong/none", Format = "albsing", Quality = "strong", Promo = "none" });
                l.Add(new Plan { Name = "albsing/typical/small", Format = "albsing", Quality = "typical", Promo = "small" });
                return l;
            }

            if (which == "smoke")
            {
                foreach (var f in new[] { "single1", "ep", "album" })
                    foreach (var pr in new[] { "none", "small" })
                        l.Add(new Plan { Name = f + "/typical/" + pr, Format = f, Quality = "typical", Promo = pr });
                return l;
            }

            foreach (var f in new[] { "single1", "singles4", "ep", "album", "albsing" })
            {
                var quals = new List<string> { "strong", "typical", "weak" };
                if (f == "ep" || f == "album" || f == "albsing") quals.Add("onegreat");
                foreach (var q in quals)
                    foreach (var pr in new[] { "none", "small", "big" })
                        l.Add(new Plan { Name = f + "/" + q + "/" + pr, Format = f, Quality = q, Promo = pr });
            }

            return l;
        }

        public static int Run(Rig rig, Dictionary<string, string> a)
        {
            var scenes = a.Get("scenes", "indie").Split(',');
            int seeds = a.Int("seeds", 10), par = a.Int("par", 4);
            var plans = Plans(a.Get("plans", "all"));
            CareerCmd.Override(rig.World, a.Get("set", ""));
            string outPath = a.Get("out", "records.tsv");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            var lockObj = new object();
            bool header = !File.Exists(outPath);
            foreach (var scene in scenes)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                Parallel.For(1, seeds + 1, new ParallelOptions { MaxDegreeOfParallelism = par }, seed =>
                {
                    foreach (var plan in plans)
                    {
                        string line = Header_or_line(rig, scene, seed, plan, out string head);
                        lock (lockObj)
                        {
                            if (header) { File.AppendAllText(outPath, head + "\n"); header = false; }
                            File.AppendAllText(outPath, line + "\n");
                        }
                    }

                    GC.Collect();
                    lock (lockObj) Console.WriteLine("{0} seed {1} done ({2:0}s)", scene, seed, sw.Elapsed.TotalSeconds);
                });
                Console.WriteLine("{0}: {1} seeds x {2} plans in {3:0}s", scene, seeds, plans.Count, sw.Elapsed.TotalSeconds);
            }

            return 0;
        }

        static string Header_or_line(Rig rig, string scene, int seed, Plan plan, out string head)
        {
            var m = Play(rig, scene, seed, plan);
            head = string.Join("\t", m.Keys);
            return string.Join("\t", m.Values);
        }

        static string Tab(string s) => (s ?? "").Replace('\t', ' ').Replace('\n', ' ');

        // ---- the run ----
        static Dictionary<string, string> Play(Rig rig, string scene, int seed, Plan plan)
        {
            var c = rig.Career;
            var songs = c.StartingSongs(rig.TopFit(scene, rig.Library.Count), 40).ToList();
            var p = new Player(rig, (ulong) seed, songs);
            p.S.Funds += 500_000_000; // money is not a limit here
            p.RehearseToMastery(songs.Select(x => x.Key), 0.93);
            var set = Sets.Best(new SetOpts { Pct = 0.93, Learn = true });
            var venues = Venues.Style("balanced");

            var ranked = TrueRanking(rig, p, scene);
            var m = new Dictionary<string, string>
            {
                ["scene"] = scene, ["seed"] = seed.ToString(), ["plan"] = plan.Name, ["format"] = plan.Format, ["quality"] = plan.Quality, ["promo"] = plan.Promo,
            };

            var rec = new Notes { Ranked = ranked };
            List<string> picks = plan.Format == "none" ? new List<string>() : Choose(rig, ranked, plan);
            rec.Picks = picks;
            rec.QualityMean = picks.Count == 0 ? 0 : picks.Average(k => ranked.First(r => r.Key == k).Q);
            rec.Tracks = picks.Count;
            rec.Minutes = picks.Sum(k => Minutes(rig, k));

            // phase 1: gigs until StopBooking (every plan, the control too), pending gigs play out.
            Gigs(p, venues, set, StopBooking, StudioDay);
            if (plan.Format != "none") DoRelease(rig, p, plan, picks, venues, set, rec, ranked);
            Gigs(p, venues, set, int.MaxValue, End);
            Measure(rig, p, scene, m, rec);
            return m;
        }

        sealed class Notes
        {
            public List<string> Picks;
            public double QualityMean, Minutes;
            public int Tracks;
            public string Lead = "", Fail = "";
            public int StudioTries, ReleaseDay = -1, AlbumId = -1;
            public List<int> SingleIds = new List<int>();
            public List<Ranked> Ranked = new List<Ranked>();
        }

        static void Gigs(Player p, VenueFn venues, SetFn set, int stopBooking, int until)
        {
            Func<Player, bool> book = pl =>
            {
                int last = pl.Pending.Select(b => b.Date.Day).Concat(new[] { pl.S.LastGigDate?.Day ?? pl.S.Today.Day + 7 - pl.GapDays }).Max();
                int target = Math.Max(pl.S.Today.Day + 1, last + pl.GapDays);
                return target <= stopBooking && pl.BookFirst(venues(pl)) != null;
            };
            p.Run(int.MaxValue, venues, set, until, book);
        }

        // ---- songs ----
        sealed class Ranked { public string Key; public double Q; }

        /// <summary>Every song by its true record appeal in the home scene: Listening.Appeal without the per-recording take and noise.</summary>
        static List<Ranked> TrueRanking(Rig rig, Player p, string scene)
        {
            var t = rig.World.Tuning;
            var sc = rig.World.Scenes.First(x => x.Id == scene);
            var l = new List<Ranked>();
            foreach (var kv in p.S.Repertoire)
            {
                double fit = Fit.Of(rig.World.Songs.Profile(kv.Value.Song), sc);
                double fitTerm = t.Reception.WFit * (fit <= 0 || t.Release.FitKnee <= 0 ? fit : t.Release.FitKnee * Math.Tanh(fit / t.Release.FitKnee));
                double res = t.Release.ResonanceSpread * Resonance.Recorded(p.S.Seed, kv.Key, t.Reception.Resonance, t.Release.ResonanceCorrelation);
                l.Add(new Ranked { Key = kv.Key, Q = fitTerm + res });
            }

            return l.OrderByDescending(x => x.Q).ThenBy(x => x.Key, StringComparer.Ordinal).ToList();
        }

        static double Minutes(Rig rig, string key) { var s = rig.Song(key); return s.LengthSeconds > 0 ? s.Minutes : 4.0; }

        /// <summary>The songs for the plan, in ranking order (best first), the count adjusted to the format's minutes.</summary>
        static List<string> Choose(Rig rig, List<Ranked> ranked, Plan plan)
        {
            int n0, min, max; double lo, hi;
            switch (plan.Format)
            {
                case "single1": n0 = 2; min = 2; max = 2; lo = 0; hi = 1e9; break;
                case "singles4": n0 = 8; min = 8; max = 8; lo = 0; hi = 1e9; break;
                case "ep": n0 = 5; min = 3; max = 6; lo = 12; hi = 30; break;
                default: n0 = 10; min = 8; max = 14; lo = 30; hi = 65; break;
            }

            int total = ranked.Count;
            List<Ranked> Slice(int n)
            {
                switch (plan.Quality)
                {
                    case "strong": return ranked.Take(n).ToList();
                    case "weak": return ranked.Skip(total - n).ToList();
                    case "onegreat": return new[] { ranked[0] }.Concat(ranked.Skip(total - (n - 1))).ToList();
                    default: return ranked.Skip((total - n0) / 2).Take(n).ToList(); // typical: the middle, grown downward
                }
            }

            int n = n0;
            var s = Slice(n);
            for (int guard = 0; guard < 20; guard++)
            {
                double mins = s.Sum(x => Minutes(rig, x.Key));
                if (mins < lo && n < max) n++;
                else if (mins > hi && n > min) n--;
                else break;
                s = Slice(n);
            }

            return s.Select(x => x.Key).ToList();
        }

        // ---- the release ----
        static void DoRelease(Rig rig, Player p, Plan plan, List<string> picks, VenueFn venues, SetFn set, Notes n, List<Ranked> ranked)
        {
            var c = rig.Career;
            var t = rig.World.Tuning.Release;
            double Q(string k) => ranked.First(r => r.Key == k).Q;
            var cfg = plan.Format;
            bool small = plan.Promo == "small", big = plan.Promo == "big";
            n.Lead = rig.Song(picks[0]).Artist + " - " + rig.Song(picks[0]).Title;
            n.Fail = "";

            if (cfg == "single1" || cfg == "singles4")
            {
                int count = cfg == "single1" ? 1 : 4;
                var asides = picks.Take(picks.Count / 2).ToList();
                var bsides = picks.Skip(picks.Count / 2).ToList();
                if (cfg == "single1") { asides = picks.Take(1).ToList(); bsides = picks.Skip(1).ToList(); }
                int day = StudioDay;
                for (int i = 0; i < count; i++)
                {
                    if (i > 0)
                    {
                        day = StudioDay + i * 91;
                        Gigs(p, venues, set, day - 14, day);
                    }

                    bool ok = false;
                    for (int tries = 0; tries < 8 && !ok; tries++)
                    {
                        n.StudioTries++;
                        var takes = new List<RawSlotResult> { p.Raw(asides[i], 0.93, "studio"), p.Raw(bsides[i], 0.93, "studio") };
                        var ses = c.RecordSingle(p.S, asides[i], bsides[i], takes);
                        p.S = ses.State;
                        if (ses.Value.Recordings.Count == 0 || ses.Value.Refusal != null)
                        {
                            for (int d = 0; d < 1 && p.S.Today.Day < End; d++) p.S = p.Step();
                            continue;
                        }

                        var a0 = ses.Value.Recordings[0].Id; var b0 = ses.Value.Recordings[1].Id;
                        var rel = c.ScheduleSingle(p.S, a0, b0, c.EarliestRelease(p.S, a0, b0));
                        p.S = rel.State;
                        int id = rel.Value.ASide;
                        if (small) p.S = c.Promote(p.S, id, PromotionKind.CampaignSmall).State;
                        if (big) { p.S = c.Promote(p.S, id, PromotionKind.CampaignBig).State; p.S = c.Promote(p.S, id, PromotionKind.Video).State; }
                        if (small || big) p.S = c.Promote(p.S, id, PromotionKind.RadioPitch).State;
                        n.SingleIds.Add(id);
                        if (n.ReleaseDay < 0) n.ReleaseDay = rel.Value.Date.Day;
                        ok = true;
                    }

                    if (!ok) { n.Fail += "single" + i + " refused;"; break; }
                    if (i + 1 < count) { /* gigs resume in the next loop turn */ }
                }

                return;
            }

            // EP / album / album with two advance singles
            var o = c.StartProject(p.S, "Record", cfg == "ep" ? ReleaseKind.EP : ReleaseKind.Album);
            p.S = o.State;
            int proj = o.Value.Id;
            bool rec = false;
            for (int tries = 0; tries < 8 && !rec; tries++)
            {
                n.StudioTries++;
                var takes = picks.Select(k => p.Raw(k, 0.93, "studio")).ToList();
                var ses = c.RecordForProject(p.S, proj, picks, takes);
                p.S = ses.State;
                if (ses.Value.Refusal != null) { p.S = p.Step(); continue; }
                rec = ses.Value.Recordings.Count > 0;
                if (!rec) { n.Fail += "nothing recorded;"; break; }
            }

            if (!rec) { n.Fail += "studio refused;"; return; }
            var pr = p.S.Projects.First(q => q.Id == proj);
            var ids = pr.Recordings.Distinct().ToList();
            var keyOf = ids.ToDictionary(id => id, id => p.S.Recordings.First(r => r.Id == id).SongKey);
            var rk = ids.OrderByDescending(id => Q(keyOf[id])).ThenBy(id => id).ToList();
            var order = new List<int>();
            order.Add(rk[0]);
            order.AddRange(rk.Skip(2));
            if (rk.Count > 1) order.Add(rk[1]);

            GameDate Later(GameDate x, GameDate y) => x > y ? x : y;
            var albumDate = pr.Recordings.Select(id => c.EarliestRelease(p.S, id)).Aggregate(p.S.Today.OnOrAfter(DayOfWeek.Friday), Later);
            GameDate? last = null;
            if (cfg == "albsing")
            {
                foreach (var id in rk.Take(2))
                {
                    var date = c.EarliestRelease(p.S, id);
                    if (last.HasValue) date = Later(date, last.Value.AddDays(21));
                    p.S = c.ScheduleSingle(p.S, id, null, date).State;
                    if (small) p.S = c.Promote(p.S, id, PromotionKind.CampaignSmall).State;
                    if (small) p.S = c.Promote(p.S, id, PromotionKind.RadioPitch).State;
                    if (big)
                    {
                        p.S = c.Promote(p.S, id, PromotionKind.CampaignBig).State;
                        p.S = c.Promote(p.S, id, PromotionKind.Video).State;
                        p.S = c.Promote(p.S, id, PromotionKind.RadioPitch).State;
                    }

                    n.SingleIds.Add(id);
                    if (n.ReleaseDay < 0) n.ReleaseDay = date.Day;
                    last = date;
                }

                albumDate = Later(albumDate, last.Value.AddDays(21));
            }

            foreach (var id in order) p.S = c.AddTrack(p.S, proj, id).State;
            try
            {
                var rel = c.FinalizeProject(p.S, proj, albumDate);
                p.S = rel.State;
                n.AlbumId = rel.Value.Id;
                if (n.ReleaseDay < 0) n.ReleaseDay = albumDate.Day;
                if (small) p.S = c.PromoteAlbum(p.S, rel.Value.Id, PromotionKind.CampaignSmall).State;
                if (big) p.S = c.PromoteAlbum(p.S, rel.Value.Id, PromotionKind.CampaignBig).State;
            }
            catch (Exception e) when (e is InvalidOperationException || e is ArgumentException)
            {
                n.Fail += "finalize: " + e.Message;
            }
        }

        // ---- measuring ----
        static string D(double v, string f = "0.##") => v.ToString(f, CultureInfo.InvariantCulture);

        static void Measure(Rig rig, Player p, string scene, Dictionary<string, string> m, Notes n)
        {
            var s = p.S;
            var c = rig.Career;
            var played = p.Log.Where(l => !l.Cancelled).ToList();
            var y1 = played.Where(l => l.Date.Day < Year).LastOrDefault();
            m["fans_y1"] = (y1?.FansTotal ?? 0).ToString();
            m["fans_y2"] = p.Fans.ToString();
            m["fans_else_y2"] = s.Fans.Values.Sum(f => f.ElsewhereTotal).ToString();
            m["gigs"] = played.Count.ToString();
            m["crowd_last8"] = D(played.Skip(Math.Max(0, played.Count - 8)).Select(l => (double) l.Attendance).DefaultIfEmpty(0).Average());
            m["sold_cap"] = played.Where(l => l.SoldOut).Select(l => l.Capacity).DefaultIfEmpty(0).Max().ToString();
            var f500 = played.FirstOrDefault(l => l.Attendance >= 500);
            m["month_500"] = f500 == null ? "-1" : D(f500.Date.DaysSince(s.StartedOn) / 30.44, "0.0");

            // listens: weekly series (absolute weeks) of every released recording + the whole-record plays of EPs/albums
            var rel = s.Recordings.Where(r => r.ReleasedOn.HasValue).ToList();
            var weekRec = new Dictionary<int, double>();
            foreach (var r in rel)
                for (int i = 0; i < r.WeeklyListens.Count; i++)
                {
                    int wk = (r.ReleasedOn.Value.Day + 6) / 7 + i;
                    weekRec[wk] = (weekRec.TryGetValue(wk, out var v) ? v : 0) + r.WeeklyListens[i];
                }

            var weekAlb = new Dictionary<int, double>();
            var albums = s.Releases.Where(r => r.Kind != ReleaseKind.Single && r.Album != null && r.Date <= s.Today).ToList();
            foreach (var r in albums)
                for (int i = 0; i < r.Album.WeeklyListens.Count; i++)
                {
                    int wk = (r.Date.Day + 6) / 7 + i;
                    weekAlb[wk] = (weekAlb.TryGetValue(wk, out var v) ? v : 0) + r.Album.WeeklyListens[i];
                }

            int endWk = s.Today.Day / 7;
            double both(int w) => (weekRec.TryGetValue(w, out var a) ? a : 0) + (weekAlb.TryGetValue(w, out var b) ? b : 0);
            var allWeeks = weekRec.Keys.Concat(weekAlb.Keys).Distinct().ToList();
            m["peak_tracks"] = D(allWeeks.Select(w => weekRec.TryGetValue(w, out var a) ? a : 0).DefaultIfEmpty(0).Max(), "0");
            m["peak_both"] = D(allWeeks.Select(both).DefaultIfEmpty(0).Max(), "0");
            m["total_tracks"] = rel.Sum(r => r.TotalListens).ToString();
            m["total_record"] = albums.Sum(r => r.Album.TotalListens).ToString();
            m["end_week_tracks"] = D(weekRec.TryGetValue(endWk - 1, out var ea) ? ea : 0, "0");
            m["end_week_both"] = D(both(endWk - 1), "0");
            m["fans_won_rec"] = (rel.Sum(r => r.FansWon) + albums.Sum(r => r.Album.FansWon)).ToString();

            // press for the EP/album
            int reviews = 0; double acclaim = -1;
            var alb = albums.FirstOrDefault();
            if (alb != null)
            {
                reviews = s.Press.Values.SelectMany(x => x.Reviews).Count(r => r.ReleaseId == alb.Id);
                var sum = c.Reviews(s, alb.Id);
                if (sum.Acclaim.HasValue) acclaim = sum.Acclaim.Value;
            }

            m["reviews"] = reviews.ToString();
            m["acclaim"] = D(acclaim, "0.000");

            // crowd recognition of the released songs: share of the fans (all scenes) whose memory of the song is known
            double fansAll = s.Fans.Values.Sum(f => f.Total);
            var recog = new List<double>();
            foreach (var r in rel.Where(r => !r.BSide || true))
            {
                if (fansAll <= 0 || !s.Reputation.TryGetValue(r.SongKey, out var rep)) { recog.Add(0); continue; }
                double known = 0;
                foreach (var kv in s.Fans) if (kv.Value.Total > 0 && rep.Scenes.TryGetValue(kv.Key, out var mem)) known += Math.Min(kv.Value.Total, mem.Known);
                recog.Add(known / fansAll);
            }

            m["recog"] = D(recog.Count == 0 ? 0 : recog.Average(), "0.000");
            m["sung_back"] = rel.Count(r => s.Reputation.TryGetValue(r.SongKey, out var rp) && rp.TimesSungBack > 0).ToString();

            m["rel_day"] = n.ReleaseDay.ToString();
            m["n_tracks"] = n.Tracks.ToString();
            m["minutes"] = D(n.Minutes, "0.0");
            m["quality_mean"] = D(n.QualityMean, "0.000");
            m["studio_tries"] = n.StudioTries.ToString();
            m["fail"] = Tab(n.Fail);
            m["lead"] = Tab(n.Lead);
            m["tracks"] = Tab(string.Join(" | ", (n.Picks ?? new List<string>()).Take(3).Select(k => rig.Song(k).Title)));
            // 12-16 hits: every released recording's best week and true home-scene quality (peak:quality, space-separated).
            m["song_peaks"] = string.Join(" ", rel.Select(r => r.PeakListens + ":" + D(n.Ranked.FirstOrDefault(x => x.Key == r.SongKey)?.Q ?? 0, "0.000")));
            // 12-16 T141: unique people, not plays: who has heard the EP/album, who committed to it, and the released tracks' reach
            // (fans + public who heard each, summed over tracks).
            m["album_heard"] = D(albums.Sum(r => r.Album.Scenes.Values.Sum(x => x.FansHeard + x.PublicHeard)), "0");
            m["album_committed_ever"] = D(albums.Sum(r => r.Album.Scenes.Values.Sum(x => x.CommittedEver)), "0");
            m["tracks_heard"] = D(rel.Sum(r => r.Scenes.Values.Sum(x => x.FansHeard + x.PublicAware)), "0");
        }
    }
}
