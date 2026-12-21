using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// CareerSim albums (specs/S3-albums.md "CareerSim", T48): album strategies and the seven Q7 approaches on top of the S2
    /// single strategies, the story shapes of EPs and albums, outcome distributions, the resonance check and the artist cap.
    /// The shapes are measured here for reporting only; the game never labels a record.
    /// </summary>
    static partial class CareerCmd
    {
        /// <summary>Album strategies: debut album after singles, every 18 months with two advance singles, EP route, albums only, and the less optimised ones.</summary>
        public static readonly string[] AlbumStrategies =
        {
            "c-1m", "c-6m", "c-12m", "c-24m", "c-12m-singles", "s-none", "s-two", "s-extra", // T133: pacing, and the same album with and without singles
            "debut", "every18", "eproute", "albumsonly", "a-underground", "a-inconsistent", "a-reinvention", "a-followup",
        };

        /// <summary>The seven approaches (Q7), each built from rated library songs by attributes and length.</summary>
        public static readonly string[] Approaches =
        {
            "q7-punk", "q7-prog", "q7-eclectic", "q7-shoegaze", "q7-commercial", "q7-intimate", "q7-reinvent", "q7-catchy",
        };

        public static readonly string[] RecordShapes =
        {
            "two singles", "cult classic", "breakthrough", "difficult follow-up", "late favourite", "unreviewed debut",
            "early champion", "reassessed up", "reassessed down", "overlooked masterpiece", "one-off", "fans won back",
        };

        static bool IsAlbumStrategy(string st) => Array.IndexOf(AlbumStrategies, st) >= 0 || Array.IndexOf(Approaches, st) >= 0;
        /// <summary>--diag: collect and print the album diagnostics (slower).</summary>
        static bool DiagOn;

        static bool IsQ7(string st) => Array.IndexOf(Approaches, st) >= 0;

        /// <summary>"albums" and "q7" stand for their groups, "s2" for the single strategies.</summary>
        static string[] ExpandStrategies(string spec) =>
            spec.Split(',').SelectMany(x => x == "albums" ? AlbumStrategies : x == "q7" ? Approaches : x == "s2" ? Strategies : new[] { x }).Distinct().ToArray();

        // Thresholds for the shapes and the Q7 success checks (CareerSim's own, for reporting).
        const double CultStanding = 0.6, CultPeakMax = 25000, CultTail = 0.3;
        const double HighAcclaim = 0.7, MasterpieceMin = 0.55;
        const double CoreFollowing = 0.05;
        const int BreakthroughMinFans = 1000, DevotedFollowing = 1000, BigRecordPeak = 25000, LateTrack = 6;
        // T49's proposed measure: a devoted following is 40%+ of the band's fans devoted (and still 1000+ devoted)
        const double DevotedShareBar = 0.4;

        sealed class RecordSpec
        {
            public ReleaseKind Format = ReleaseKind.Album;
            public int Tracks = 10, Advance = 2, Every = 546;
            public bool Promote = true, Pitch = true, Big, IncludeSingles, Interleave;
            public Func<string, double> Score;
        }

        sealed class AlbumPlan
        {
            public int Records, StartDay = int.MinValue / 2;
            public int? Project;
            public bool Chased;
            public List<string> ToRecord = new List<string>();
            public List<int> Existing = new List<int>();
            public RecordSpec Spec;
        }

        internal sealed class AlbumLine
        {
            public Release Rel;
            public int Index, Reviews, Minutes, FansWon;
            public double? Reception, Retro;
            public double Loved, Tracks, Resonance, SwapDrop, Committed;
            public int? Surprise;
            public bool CapOver, TwoSinglesLoose;
            public HashSet<string> Shapes = new HashSet<string>();
            public string Scene;
            public double? Standing => Retro ?? Reception;
        }

        sealed class AlbumExtras
        {
            public AlbumPlan Plan;
            public VenueFn Venues;
            public SetFn Set;
            public SetOpts Opts;
            public List<AlbumLine> Records = new List<AlbumLine>();
            public int CapOver, CapForced, FormatFails, NewsMessages, NewsWeekMax, Eras, FansReturned, FansLapsed;
            public HashSet<int> CapOverRecords = new HashSet<int>();
            public AlbumDiag Diag;
        }

        // ---- songs for the approaches ----

        static readonly ConcurrentDictionary<string, SongProfile> Profiles = new ConcurrentDictionary<string, SongProfile>();

        static SongProfile Prof(Rig rig, string key) => Profiles.GetOrAdd(key, k => rig.World.Songs.Profile(k));

        static double Minutes(Rig rig, string key)
        {
            var s = rig.World.Songs.Song(key);
            return s != null && s.LengthSeconds > 0 ? s.Minutes : rig.World.Tuning.Album.DefaultTrackMinutes;
        }

        /// <summary>How well a song suits the approach: attributes (0..10) and, for punk and prog, length (off-length songs rank last).</summary>
        static double ApproachScore(Rig rig, string approach, string key)
        {
            var p = Prof(rig, key);
            double m = Minutes(rig, key);
            switch (approach)
            {
                case "q7-punk":
                    return p["energy"] + p["rawness"] + p["aggression"] + 0.5 * p["catchiness"] - p["complexity"] - (m > 3.3 ? 50 + m : 0);
                case "q7-prog":
                    return p["complexity"] + p["technical_musicianship"] + p["experimentalism"] + p["dynamics"] - (m < 6 ? 50 + (6 - m) * 5 : 0);
                case "q7-shoegaze":
                    return 2 * p["atmosphere"] + p["melancholy"] + 0.5 * p["dynamics"] + 0.5 * p["intimacy"] - 0.5 * p["aggression"] - 0.5 * p["playfulness"];
                case "q7-commercial":
                case "q7-catchy":
                    return p["catchiness"] + p["accessibility"] + p["sing_along"] + p["danceability"] + 0.5 * p["euphoria"];
                case "q7-intimate":
                    return 2 * p["intimacy"] + p["lyrical_depth"] + p["melancholy"] - p["energy"] - p["heaviness"] - 0.5 * p["danceability"];
                default:
                    return 0;
            }
        }

        /// <summary>Round robin over the scenes, each scene's best-fitting item first: a very eclectic pick.</summary>
        static List<T> Interleave<T>(Rig rig, IEnumerable<T> items, Func<T, string> key)
        {
            var list = items.ToList();
            var queues = rig.World.Scenes.Select(sc => new Queue<T>(list.OrderByDescending(x => rig.Fit(key(x), sc.Id)).ThenBy(x => key(x), StringComparer.Ordinal))).ToList();
            var seen = new HashSet<string>();
            var outp = new List<T>();
            while (outp.Count < list.Count)
            {
                bool any = false;
                foreach (var q in queues)
                {
                    while (q.Count > 0 && seen.Contains(key(q.Peek()))) q.Dequeue();
                    if (q.Count == 0) continue;
                    var x = q.Dequeue();
                    seen.Add(key(x));
                    outp.Add(x);
                    any = true;
                }

                if (!any) break;
            }

            return outp;
        }

        /// <summary>The approach's library songs, best first, and its home: the scene its best 30 songs fit on average.</summary>
        static List<LibrarySong> ApproachLibrary(Rig rig, string approach, string home0, out string home)
        {
            var rated = Rated(rig, rig.Library);
            // q7-catchy: the commercial pick inside the band's own scene (the commercially ambitious persona), not a scene of its own.
            if (approach == "q7-catchy")
            {
                home = home0;
                return rated.OrderByDescending(s => ApproachScore(rig, approach, s.Key) + 40 * rig.Fit(s.Key, home0)).ThenBy(s => s.Key, StringComparer.Ordinal).ToList();
            }

            var ranked = approach == "q7-reinvent"
                ? rated.OrderByDescending(s => rig.Fit(s.Key, home0)).ThenBy(s => s.Key, StringComparer.Ordinal).ToList()
                : approach == "q7-eclectic"
                ? Interleave(rig, rated, s => s.Key)
                : rated.OrderByDescending(s => ApproachScore(rig, approach, s.Key)).ThenBy(s => s.Key, StringComparer.Ordinal).ToList();
            var top = rig.Career.StartingSongs(ranked, 30);
            if (approach == "q7-reinvent")
            {
                home = home0;
                return ranked;
            }

            home = rig.World.Scenes.OrderByDescending(sc => top.Average(s => rig.Fit(s.Key, sc.Id))).ThenBy(sc => sc.Id, StringComparer.Ordinal).First().Id;
            return ranked;
        }

        /// <summary>Q7 bands use rated songs only (unrated ones only have their genre's average attributes).</summary>
        static IEnumerable<LibrarySong> Rated(Rig rig, IEnumerable<LibrarySong> songs) => songs.Where(s => !Prof(rig, s.Key).Untagged);

        /// <summary>The scene whose taste is furthest from this one's (by how its best songs fit there).</summary>
        static string Farthest(Rig rig, string scene)
        {
            var top = rig.TopFit(scene, 30);
            return rig.World.Scenes.Where(s => s.Id != scene).OrderBy(s => top.Average(x => rig.Fit(x.Key, s.Id))).ThenBy(s => s.Id, StringComparer.Ordinal).First().Id;
        }

        // ---- the strategy's move ----

        static RecordSpec Spec(Rig rig, Player p, string st, Run run)
        {
            var plan = run.A.Plan;
            string home = run.Home;
            var spec = new RecordSpec { Score = k => rig.Fit(k, home) };
            var rng = Rng.For(p.Seed, "album-spec", p.S.Today.Day);
            switch (st)
            {
                case "debut":
                    if (plan.Records == 0) { spec.IncludeSingles = true; spec.Advance = 0; }
                    else spec.Advance = 1;
                    break;
                case "eproute":
                    if (plan.Records < 3) { spec.Format = ReleaseKind.EP; spec.Tracks = 5; spec.Advance = 1; spec.Every = 182; }
                    break;
                case "c-1m": spec.Advance = 0; spec.Every = 28; break;
                case "c-6m": spec.Advance = 0; spec.Every = 182; break;
                case "c-12m": spec.Advance = 0; spec.Every = 364; break;
                case "c-24m": spec.Advance = 0; spec.Every = 728; break;
                case "c-12m-singles": spec.Advance = 2; spec.Every = 364; break;
                case "albumsonly":
                    spec.Advance = 0; spec.Pitch = false; spec.Every = 364; break;
                case "a-underground":
                    spec.Advance = 0; spec.Promote = false; spec.Pitch = false; break;
                case "a-inconsistent":
                    spec.Tracks = rng.Int(8, 13); spec.Advance = rng.Int(0, 3); spec.Promote = rng.Chance(0.5); spec.Pitch = rng.Chance(0.5); spec.Every = rng.Int(270, 900); break;
                case "a-followup":
                    var hit = Hit(p);
                    if (hit != null && plan.Records >= 1 && !plan.Chased)
                    {
                        // Chase the hit: the songs that sound most like it.
                        spec.Score = k => -rig.World.Scenes.Sum(s => Math.Pow(rig.Fit(k, s.Id) - rig.Fit(hit, s.Id), 2));
                        plan.Chased = true;
                    }

                    break;
                case "q7-punk":
                    spec.Tracks = 12; spec.Advance = 1; break;
                case "q7-prog":
                    spec.Tracks = 7; spec.Advance = 0; spec.Pitch = false; break;
                case "q7-eclectic":
                    spec.Tracks = 20; spec.Advance = 1; spec.Interleave = true; break;
                case "q7-shoegaze":
                    spec.Tracks = 10; spec.Advance = 1; break;
                case "q7-commercial":
                    spec.Tracks = 11; spec.Advance = 3; spec.Big = true; break;
                case "q7-intimate":
                    spec.Tracks = 10; spec.Advance = 0; spec.Pitch = false; break;
            }

            if (IsQ7(st) && st != "q7-reinvent" && st != "q7-eclectic") spec.Score = k => ApproachScore(rig, st, k);
            return spec;
        }

        /// <summary>Starts, records (in the days between booked gigs), releases and promotes the strategy's next EP or album. Returns days until the next move.</summary>
        static int AlbumAct(Rig rig, Player p, string st, Run run, double pct)
        {
            var c = rig.Career;
            var x = run.A;
            var plan = x.Plan ??= new AlbumPlan();
            int today = p.S.Today.Day;
            if (st.StartsWith("s-") && plan.Records > 0) return 100000; // one album, then only gigs
            if (st.StartsWith("s-") && today < 252) return 252 - today;
            if (plan.Project == null)
            {
                if (st == "debut" && plan.Records == 0 && p.S.Releases.Count(r => r.Kind == ReleaseKind.Single) < 3)
                    return Math.Min(91, Act(rig, p, "quarterly", run, pct));
                if (st == "a-followup" && plan.Records >= 1 && today - plan.StartDay < 546 && (plan.Chased || Hit(p) == null)) return 28;
                if (st == "q7-reinvent" && plan.Records == 1) Reinvent(rig, p, run, x.Opts, pct, Farthest(rig, run.Home), true);
                var spec = Spec(rig, p, st, run);
                var keys = Choose(rig, p, run, spec, pct, out var existing);
                if (keys == null) return 28;
                var o = c.StartProject(p.S, "Record " + (plan.Records + 1), spec.Format);
                p.S = o.State;
                plan.Project = o.Value.Id;
                plan.ToRecord = keys;
                plan.Existing = existing;
                plan.Spec = spec;
                plan.StartDay = today;
            }

            // Record in the days before the next booked gig; play it (booking nothing new) and carry on.
            for (int guard = 0; plan.ToRecord.Count > 0 && guard < 40; guard++)
            {
                var next = p.Pending.FirstOrDefault();
                int free = next == null ? plan.ToRecord.Count : next.Date.Day - p.S.Today.Day;
                int chunk = Math.Min(plan.ToRecord.Count, free);
                if (chunk > 0)
                {
                    var keys = plan.ToRecord.Take(chunk).ToList();
                    var levels = p.StudioFor(keys);
                    if (levels == null) return 14; // save up
                    var takes = keys.Select(k => p.Raw(k, pct, "studio")).ToList();
                    var o = c.RecordForProject(p.S, plan.Project.Value, keys, takes, levels: levels);
                    if (o.Value.Refusal != null) return 7;
                    p.S = o.State;
                    foreach (var k in keys) plan.ToRecord.Remove(k);
                }

                if (plan.ToRecord.Count == 0 || next == null) continue;
                p.Run(p.Log.Count(l => !l.Cancelled) + 1, x.Venues, x.Set, next.Date.Day, _ => false);
            }

            if (plan.ToRecord.Count > 0) return 14;
            return Release(rig, p, st, run);
        }

        /// <summary>The songs for the next record: mastered and unrecorded, by the spec's score, at most album.maxTracksPerArtist per artist.</summary>
        static List<string> Choose(Rig rig, Player p, Run run, RecordSpec spec, double pct, out List<int> existing)
        {
            var c = rig.Career;
            existing = new List<int>();
            if (spec.IncludeSingles)
                existing = p.S.Releases.Where(r => r.Kind == ReleaseKind.Single && r.Date <= p.S.Today).OrderByDescending(r => r.Date.Day).Take(2).Select(r => r.ASide).ToList();
            int need = spec.Tracks - existing.Count;
            Func<string, double> score = spec.Score;
            for (int guard = 0; guard < 6; guard++)
            {
                int have = Unreleased(rig, p).Count;
                if (have >= need + 2) break;
                var pool = rig.Library.Where(s => !p.S.Repertoire.ContainsKey(s.Key));
                if (IsQ7(run.Strategy)) pool = Rated(rig, pool);
                var ranked = spec.Interleave ? Interleave(rig, pool, s => s.Key) : pool.OrderByDescending(s => score(s.Key)).ThenBy(s => s.Key, StringComparer.Ordinal).ToList();
                var fresh = c.NewMaterial(p.S, ranked.Skip(Math.Min(SongSkip, ranked.Count / 2)), need + 4 - have).ToList();
                if (fresh.Count == 0) break;
                foreach (var s in fresh) p.S = c.Adopt(p.S, s).State;
                p.RehearseToMastery(fresh.Select(s => s.Key), pct);
                run.Adopted += fresh.Count;
            }

            var cands = Unreleased(rig, p).Select(e => e.Song).ToList();
            var order = spec.Interleave ? Interleave(rig, cands, s => s.Key) : cands.OrderByDescending(s => score(s.Key)).ThenBy(s => s.Key, StringComparer.Ordinal).ToList();
            var counts = new Dictionary<string, int>();
            foreach (var id in existing)
            {
                string a = ArtistVariety.Key(p.S.Repertoire[p.S.Recordings.First(r => r.Id == id).SongKey].Song.Artist);
                counts[a] = (counts.TryGetValue(a, out var n) ? n : 0) + 1;
            }

            var picks = ArtistVariety.Spread(order, s => s.Artist, rig.World.Tuning.Album.MaxTracksPerArtist, need, counts);
            if (picks.Count < need)
            {
                run.A.CapForced++;
                picks.AddRange(order.Where(s => !picks.Contains(s)).Take(need - picks.Count));
            }

            return picks.Count + existing.Count < Math.Min(3, spec.Tracks) ? null : picks.Select(s => s.Key).ToList();
        }

        /// <summary>Tracklist (strongest first, second strongest last), advance singles three weeks apart, the record three weeks after, promotion.</summary>
        static int Release(Rig rig, Player p, string st, Run run)
        {
            var c = rig.Career;
            var x = run.A;
            var plan = x.Plan;
            var spec = plan.Spec;
            var proj = p.S.Projects.First(q => q.Id == plan.Project.Value);
            var ids = proj.Recordings.Concat(plan.Existing).Distinct().ToList();
            var key = ids.ToDictionary(id => id, id => p.S.Recordings.First(r => r.Id == id).SongKey);
            var ranked = ids.OrderByDescending(id => spec.Score(key[id])).ThenBy(id => id).ToList();
            var order = new List<int>();
            if (ranked.Count > 0) order.Add(ranked[0]);
            order.AddRange(ranked.Skip(2));
            if (ranked.Count > 1) order.Add(ranked[1]);

            var t = rig.World.Tuning.Release;
            GameDate Later(GameDate a, GameDate b) => a > b ? a : b;
            var albumDate = proj.Recordings.Select(id => c.EarliestRelease(p.S, id)).Aggregate(p.S.Today.OnOrAfter(DayOfWeek.Friday), Later);
            if (st.StartsWith("s-"))
            {
                // The same album on the same day for all three: no singles; two singles on the same money (a quarter each, half on
                // the album); two singles with as much again spent on them.
                int money = (int) (0.25 * Money.Available(p.S));
                var day = new GameDate(plan.StartDay + 112).OnOrAfter(DayOfWeek.Friday);
                if (st != "s-none")
                {
                    int i = 0;
                    foreach (var id in ranked.Take(2))
                    {
                        p.S = c.ScheduleSingle(p.S, id, null, Later(c.EarliestRelease(p.S, id), new GameDate(day.Day - 63 + 35 * i++))).State;
                        p.SpendPounds(id, false, st == "s-two" ? money / 4 : money / 2);
                    }
                }

                foreach (var id in order) p.S = c.AddTrack(p.S, proj.Id, id).State;
                var album = c.FinalizeProject(p.S, proj.Id, day);
                p.S = album.State;
                p.SpendPounds(album.Value.Id, true, st == "s-two" ? money / 2 : money);
                plan.Records++;
                plan.Project = null;
                return 100000;
            }

            var singles = ranked.Where(id => !p.S.Recordings.First(r => r.Id == id).ReleasedOn.HasValue).Take(spec.Advance).ToList();
            GameDate? last = null;
            foreach (var id in singles)
            {
                var date = c.EarliestRelease(p.S, id);
                if (last.HasValue) date = Later(date, last.Value.AddDays(21));
                p.S = c.ScheduleSingle(p.S, id, null, date).State;
                if (p.RecordPromo >= 0) p.PromoteRecord(id, false);
                else if (spec.Promote && Money.Available(p.S) >= t.CampaignSmallCost) p.S = c.Promote(p.S, id, PromotionKind.CampaignSmall).State;
                if (p.RecordPromo < 0 && spec.Pitch && Money.Available(p.S) >= t.RadioPitchCost) p.S = c.Promote(p.S, id, PromotionKind.RadioPitch).State;
                if (p.RecordPromo < 0 && spec.Big && !last.HasValue && Money.Available(p.S) >= t.CampaignBigCost + t.VideoCost)
                {
                    p.S = c.Promote(p.S, id, PromotionKind.CampaignBig).State;
                    p.S = c.Promote(p.S, id, PromotionKind.Video).State;
                }

                last = date;
            }

            if (last.HasValue) albumDate = Later(albumDate, last.Value.AddDays(21));
            bool over = false;
            foreach (var id in order)
            {
                var add = c.AddTrack(p.S, proj.Id, id);
                p.S = add.State;
                if (add.Value.Note != null) over = true;
            }

            if (over)
            {
                x.CapOver++;
                x.CapOverRecords.Add(proj.Id);
            }

            try
            {
                var rel = c.FinalizeProject(p.S, proj.Id, albumDate);
                p.S = rel.State;
                var at = rig.World.Tuning.Album;
                if (p.RecordPromo >= 0) p.PromoteRecord(rel.Value.Id, true);
                else if (spec.Promote && Money.Available(p.S) >= at.CampaignSmallCost) p.S = c.PromoteAlbum(p.S, rel.Value.Id, spec.Big && Money.Available(p.S) >= at.CampaignBigCost ? PromotionKind.CampaignBig : PromotionKind.CampaignSmall).State;
            }
            catch (InvalidOperationException)
            {
                x.FormatFails++;
            }

            plan.Records++;
            plan.Project = null;
            return st == "a-followup" ? 28 : Math.Max(28, spec.Every - (p.S.Today.Day - plan.StartDay));
        }

        // ---- after the career: the records, their shapes and checks ----

        static void AlbumStats(Rig rig, Run run)
        {
            var s = run.P.S;
            var c = rig.Career;
            var x = run.A;
            var wt = rig.World.Tuning.Album.Words;
            var records = s.Releases.Where(r => r.Kind != ReleaseKind.Single && r.Date <= s.Today && r.Album != null).OrderBy(r => r.Date.Day).ThenBy(r => r.Id).ToList();
            var reviews = s.Press.Values.SelectMany(m => m.Reviews).GroupBy(r => r.ReleaseId).ToDictionary(g => g.Key, g => g.Count());
            var champions = s.Press.Values.Where(m => m.ChampionSince.HasValue).Select(m => m.ChampionSince.Value).ToList();
            var news = s.Inbox.Where(m => m.ReleaseId.HasValue || (m.Kind ?? "").StartsWith("fans-")).ToList();
            x.NewsMessages = news.Count;
            x.NewsWeekMax = news.GroupBy(m => m.Date.Day / 7).Select(g => g.Count()).DefaultIfEmpty(0).Max();
            x.FansReturned = news.Count(m => m.Kind == "fans-returned");
            x.FansLapsed = news.Count(m => m.Kind == "fans-lapsed");
            x.Eras = s.Identity.Eras.Count;
            var library = rig.Library.Count;

            for (int i = 0; i < records.Count; i++)
            {
                var r = records[i];
                var a = r.Album;
                var line = new AlbumLine
                {
                    Rel = r, Index = i, Reviews = reviews.TryGetValue(r.Id, out var n) ? n : 0, Reception = r.Standing?.Reception, Retro = r.Standing?.Retrospective,
                    Loved = Loved(r), Committed = a.Scenes.Values.Sum(v => v.CommittedEver),
                    Surprise = a.SurpriseFavourite.HasValue ? r.Tracks.IndexOf(a.SurpriseFavourite.Value) : (int?) null,
                    Minutes = (int) Math.Round(r.Tracks.Sum(id => Minutes(rig, s.Recordings.First(q => q.Id == id).SongKey))),
                    CapOver = r.ProjectId.HasValue && x.CapOverRecords.Contains(r.ProjectId.Value),
                };

                // Album appeal in its best scene, and the same record with weaker-fitting songs (the library's middle for that scene).
                string sc = a.Scenes.Count == 0 ? run.Home : a.Scenes.OrderByDescending(kv => kv.Value.CommittedEver + kv.Value.FansHeard).ThenBy(kv => kv.Key, StringComparer.Ordinal).First().Key;
                var parts = c.AlbumAppeal(s, r.Id, sc);
                line.Scene = sc;
                line.Tracks = parts.Tracks;
                line.Resonance = parts.Resonance;
                var clone = s.Clone();
                var ratedFit = Rated(rig, rig.TopFit(sc, library)).ToList();
                var middle = ratedFit.Skip(ratedFit.Count / 2).ToList();
                for (int j = 0; j < r.Tracks.Count; j++) clone.Recordings.First(q => q.Id == r.Tracks[j]).SongKey = middle[j % middle.Count].Key;
                line.SwapDrop = parts.Tracks - c.AlbumAppeal(clone, r.Id, sc).Tracks;

                // ---- shapes ----
                var before = s.Releases.Where(q => q.Date < r.Date).ToList();
                var tracks = r.Tracks.Select(id => s.Recordings.First(q => q.Id == id)).ToList();
                var early = tracks.Where(q => q.AppearsOn.Any(id => s.Releases.Any(y => y.Id == id && y.Kind == ReleaseKind.Single && y.Date < r.Date))).ToList();
                if (i == 0 && early.Count >= 2 && tracks.Count > 2)
                {
                    var top2 = tracks.OrderByDescending(q => q.TotalListens).Take(2).ToList();
                    var rest = tracks.Except(top2).ToList();
                    if (top2.All(early.Contains) && rest.Average(q => (double) q.TotalListens) < 0.25 * top2.Min(q => q.TotalListens)) line.Shapes.Add("two singles");
                    // a looser reading for the report: the rest average under half the smaller single
                    line.TwoSinglesLoose = top2.All(early.Contains) && rest.Average(q => (double) q.TotalListens) < 0.5 * top2.Min(q => q.TotalListens);
                }

                var L = a.WeeklyListens;
                if ((line.Standing ?? 0) >= CultStanding && a.PeakListens < CultPeakMax && L.Count >= 104 && L.Skip(52).Take(52).Average() >= CultTail * a.PeakListens)
                    line.Shapes.Add("cult classic");
                // Breakthrough: the record, its advance singles and its new songs at least doubled the band's following (London fans
                // before it plus everything its earlier records won), and 1,000+ fans.
                int fansBefore = run.P.Log.Where(l => !l.Cancelled && l.Date < r.Date).Select(l => l.FansTotal).LastOrDefault()
                                 + s.Recordings.Where(q => q.ReleasedOn.HasValue && q.ReleasedOn.Value < r.Date && !r.Tracks.Contains(q.Id)).Sum(q => q.FansWon)
                                 + s.Releases.Where(q => q.Album != null && q.Date < r.Date).Sum(q => q.Album.FansWon);
                line.FansWon = a.FansWon + tracks.Where(q => q.FirstReleaseId == r.Id
                    || s.Releases.Any(y => y.Id == q.FirstReleaseId && y.Kind == ReleaseKind.Single && y.ProjectId.HasValue && y.ProjectId == r.ProjectId)).Sum(q => q.FansWon);
                if (line.FansWon >= Math.Max(BreakthroughMinFans, fansBefore)) line.Shapes.Add("breakthrough");
                if (i >= 1)
                {
                    double prev = Loved(records[i - 1]);
                    if (prev >= wt.FollowUpLoved && line.Loved < prev * wt.FollowUpDrop) line.Shapes.Add("difficult follow-up");
                }

                if (line.Surprise.HasValue && line.Surprise.Value >= LateTrack) line.Shapes.Add("late favourite");
                if (i == 0 && line.Reviews == 0) line.Shapes.Add("unreviewed debut");
                var until = i + 1 < records.Count ? records[i + 1].Date : new GameDate(int.MaxValue / 2);
                if (i <= 1 && champions.Any(d => d >= r.Date && d < until)) line.Shapes.Add("early champion");
                var stories = r.Standing?.Reassessments.Select(q => q.Story).ToList() ?? new List<ReassessmentStory>();
                if (stories.Contains(ReassessmentStory.Rose)) line.Shapes.Add("reassessed up");
                if (stories.Contains(ReassessmentStory.Fell)) line.Shapes.Add("reassessed down");
                if (s.Identity.Eras.Any(e => e.Departures.Contains(r.Id))) line.Shapes.Add("one-off");
                if (news.Any(m => m.Kind == "fans-returned" && m.ReleaseId == r.Id)) line.Shapes.Add("fans won back");
                x.Records.Add(line);
            }

            // The overlooked masterpiece: the band's most acclaimed record, which had the least attention (fewest reviews or fewest listeners).
            var rated = x.Records.Where(l => l.Standing.HasValue).ToList();
            if (x.Records.Count >= 2 && rated.Count > 0)
            {
                var best = rated.OrderByDescending(l => l.Standing.Value).First();
                bool leastHeard = best.Rel.Album.PeakListens == x.Records.Min(l => l.Rel.Album.PeakListens) || best.Reviews == x.Records.Min(l => l.Reviews);
                if (best.Standing.Value >= MasterpieceMin && leastHeard) best.Shapes.Add("overlooked masterpiece");
            }
        }

        /// <summary>The share of the people who tried a record who committed to it (the same measure as the difficult follow-up line, T47).</summary>
        static double Loved(Release rel)
        {
            if (rel?.Album == null) return 0;
            double tried = rel.Album.Scenes.Values.Sum(a => a.FansHeard + a.PublicHeard);
            return tried > 0 ? Math.Min(1, rel.Album.Scenes.Values.Sum(a => a.CommittedEver) / tried) : 0;
        }

        static string Dist(IEnumerable<double> xs, string f = "0.00")
        {
            var l = xs.OrderBy(v => v).ToList();
            if (l.Count == 0) return "-";
            string P(double q) => l[Math.Min(l.Count - 1, (int) (l.Count * q))].ToString(f);
            return P(0.1) + " / " + P(0.25) + " / " + P(0.5) + " / " + P(0.75) + " / " + P(0.9);
        }

        static void AlbumReport(Rig rig, List<Run> all, string[] strategies, int years)
        {
            var albumSts = strategies.Where(IsAlbumStrategy).ToList();
            if (albumSts.Count == 0) return;
            Console.WriteLine();
            Console.WriteLine("=== Albums (T48) ===");
            Console.WriteLine("Per strategy: records (EPs+albums) per career, tracks / minutes (median), share reviewed, acclaim (reception 0..1, reviewed records) p10/p25/p50/p75/p90,");
            Console.WriteLine("record peak weekly listens p10/p25/p50/p75/p90, committed listeners ever (median / p90), fans won by a record with its new songs (median), London / elsewhere fans (median)");
            foreach (var st in albumSts)
            {
                var runs = all.Where(r => r.Strategy == st).ToList();
                var recs = runs.SelectMany(r => r.A.Records).ToList();
                if (recs.Count == 0)
                {
                    Console.WriteLine("  {0,-15} no records", st);
                    continue;
                }

                Console.WriteLine("  {0,-15} {1,4:0.0} recs, {2,2} tr / {3,3} min, reviewed {4,3}%, acclaim {5}", st, runs.Average(r => r.A.Records.Count),
                    Med(recs.Select(l => l.Rel.Tracks.Count)), Med(recs.Select(l => l.Minutes)), Pc(recs.Count(l => l.Reviews > 0), recs.Count),
                    Dist(recs.Where(l => l.Reception.HasValue).Select(l => l.Reception.Value)));
                Console.WriteLine("  {0,-15} peak {1}, committed {2} / {3}, fans won {4}, London {5} / else {6}", "",
                    Dist(recs.Select(l => (double) l.Rel.Album.PeakListens), "0"), Med(recs.Select(l => (int) l.Committed)), Pct(recs.Select(l => (int) l.Committed), 0.9),
                    Med(recs.Select(l => l.FansWon)), Med(runs.Select(r => r.London)), Med(runs.Select(r => r.Elsewhere)));
            }

            Console.WriteLine();
            Console.WriteLine("Career outcomes (% of careers, buckets as above):");
            Console.WriteLine("  {0,-15}{1}", "", string.Join("", Buckets.Select(b => b.PadLeft(12))));
            foreach (var st in albumSts) BucketLine(st, all.Where(r => r.Strategy == st).ToList());
            if (strategies.Contains("quarterly")) BucketLine("quarterly", all.Where(r => r.Strategy == "quarterly").ToList());

            Console.WriteLine();
            Console.WriteLine("Story shapes (% of records with the shape; a record can have several). Fans won back = a 'fans returned' message for that record.");
            Console.WriteLine("  {0,-15}{1,6} {2}", "", "recs", string.Join(" ", RecordShapes.Select(sh => Abbrev(sh).PadLeft(6))));
            foreach (var st in albumSts)
            {
                var recs = all.Where(r => r.Strategy == st).SelectMany(r => r.A.Records).ToList();
                Console.WriteLine("  {0,-15}{1,6} {2}", st, recs.Count, string.Join(" ", RecordShapes.Select(sh => Pc(recs.Count(l => l.Shapes.Contains(sh)), recs.Count).PadLeft(6))));
            }

            {
                var recs = all.Where(r => IsAlbumStrategy(r.Strategy)).SelectMany(r => r.A.Records).ToList();
                Console.WriteLine("  {0,-15}{1,6} {2}", "all", recs.Count, string.Join(" ", RecordShapes.Select(sh => Pc(recs.Count(l => l.Shapes.Contains(sh)), recs.Count).PadLeft(6))));
                Console.WriteLine("  counts: " + string.Join(", ", RecordShapes.Select(sh => sh + " " + recs.Count(l => l.Shapes.Contains(sh)))) + ", none " + recs.Count(l => l.Shapes.Count == 0));
                Console.WriteLine("  two singles, looser (the rest under half the smaller single, not a quarter): {0} of {1} debuts",
                    recs.Count(l => l.TwoSinglesLoose), recs.Count(l => l.Index == 0));
                var shaped = recs.Where(l => l.Shapes.Count > 0).ToList();
                var topShape = RecordShapes.OrderByDescending(sh => recs.Count(l => l.Shapes.Contains(sh))).First();
                Console.WriteLine("  most common shape: {0} ({1}% of records, {2}% of shaped records)", topShape, Pc(recs.Count(l => l.Shapes.Contains(topShape)), recs.Count),
                    Pc(shaped.Count(l => l.Shapes.Contains(topShape)), shaped.Count));
                var surprise = recs.Where(l => l.Surprise.HasValue).ToList();
                Console.WriteLine("  surprise favourites: {0} of {1} records; by track position {2}", surprise.Count, recs.Count,
                    string.Join(" ", surprise.GroupBy(l => l.Surprise.Value + 1).OrderBy(g => g.Key).Select(g => "#" + g.Key + ":" + g.Count())));
                var careers = all.Where(r => IsAlbumStrategy(r.Strategy)).ToList();
                Console.WriteLine("  careers with a new era: {0}%, with a one-off: {1}%, with fans lapsed message: {2}%, fans returned message: {3}%", Pc(careers.Count(r => r.A.Eras > 1), careers.Count),
                    Pc(careers.Count(r => r.A.Records.Any(l => l.Shapes.Contains("one-off"))), careers.Count), Pc(careers.Count(r => r.A.FansLapsed > 0), careers.Count),
                    Pc(careers.Count(r => r.A.FansReturned > 0), careers.Count));
                Console.WriteLine("  album news in the inbox: {0:0.0} messages per career-year (median career), busiest week {1} (max over careers)",
                    MedD(careers.Select(r => r.A.NewsMessages / (double) years)), careers.Max(r => r.A.NewsWeekMax));
                Console.WriteLine("  examples:");
                foreach (var sh in RecordShapes)
                {
                    var ex = all.Where(r => IsAlbumStrategy(r.Strategy)).SelectMany(r => r.A.Records.Where(l => l.Shapes.Contains(sh)).Select(l => (r, l))).OrderBy(e => e.r.Seed).ThenBy(e => e.r.Scene).FirstOrDefault();
                    if (ex.l == null) continue;
                    Console.WriteLine("    {0,-22} {1}/{2}/seed {3}: record {4} ({5}, {6} tracks), out {7}, peak {8}, reception {9}, standing {10}, loved {11:0.00}, reviews {12}", sh, ex.r.Scene, ex.r.Strategy, ex.r.Seed,
                        ex.l.Index + 1, ex.l.Rel.Kind, ex.l.Rel.Tracks.Count, ex.l.Rel.Date, ex.l.Rel.Album.PeakListens,
                        ex.l.Reception?.ToString("0.00") ?? "-", ex.l.Standing?.ToString("0.00") ?? "-", ex.l.Loved, ex.l.Reviews);
                }

                Console.WriteLine();
                Console.WriteLine("Resonance vs tracklist (album appeal parts in each record's best scene): |resonance| vs the drop in the tracks part when its songs are");
                Console.WriteLine("swapped for the middle-fitting rated library songs for that scene.");
                Console.WriteLine("  |resonance| median {0:0.000}, p90 {1:0.000}; tracklist swap drop median {2:0.000}, p10 {3:0.000}; resonance bigger than the swap in {4}% of records;",
                    MedD(recs.Select(l => Math.Abs(l.Resonance))), Pq(recs.Select(l => Math.Abs(l.Resonance)), 0.9), MedD(recs.Select(l => l.SwapDrop)), Pq(recs.Select(l => l.SwapDrop), 0.1),
                    Pc(recs.Count(l => Math.Abs(l.Resonance) > l.SwapDrop), recs.Count));
                Console.WriteLine("  spread across records: tracks part sd {0:0.000}, resonance sd {1:0.000}", Sd(recs.Select(l => l.Tracks)), Sd(recs.Select(l => l.Resonance)));
                Console.WriteLine("  format fails {0}, records past the artist cap {1} (Q7: {2}), picks short of the cap {3} (Q7: {4})",
                    careers.Sum(r => r.A.FormatFails), careers.Sum(r => r.A.CapOver), careers.Where(r => IsQ7(r.Strategy)).Sum(r => r.A.CapOver),
                    careers.Sum(r => r.A.CapForced), careers.Where(r => IsQ7(r.Strategy)).Sum(r => r.A.CapForced));
            }

            var q7 = albumSts.Where(IsQ7).ToList();
            if (q7.Count == 0) return;
            Console.WriteLine();
            Console.WriteLine("Q7 approaches. Success: high acclaim (a record at {0:0.00}+ reception or standing), a devoted following ({1}+ devoted fans), a breakthrough (the shape, or a record peaking at {2}+/week).",
                HighAcclaim, DevotedFollowing, BigRecordPeak);
            Console.WriteLine("  {0,-14}{1,-22}{2,32}{3,8}{4,9}{5,9}{6,8}{7,7}{8,7}{9,7}", "", "home scenes", "acclaim p10/p25/p50/p75/p90", "peak", "fans", "devoted", " acclaim", " devot", " break", "  any");
            var iqr = new Dictionary<string, (double lo, double hi)>();
            var q7Extra = new List<string>();
            foreach (var st in q7)
            {
                var runs = all.Where(r => r.Strategy == st).ToList();
                var recs = runs.SelectMany(r => r.A.Records).ToList();
                var acc = recs.Where(l => l.Reception.HasValue).Select(l => l.Reception.Value).OrderBy(v => v).ToList();
                if (acc.Count > 0) iqr[st] = (acc[(int) (acc.Count * 0.25)], acc[Math.Min(acc.Count - 1, (int) (acc.Count * 0.75))]);
                bool Acclaim(Run r) => r.A.Records.Any(l => Math.Max(l.Reception ?? 0, l.Retro ?? 0) >= HighAcclaim);
                bool Devoted(Run r) => r.P.S.Fans.Values.Sum(f => f.Devoted + f.ElsewhereDevoted) >= DevotedFollowing;
                bool Break(Run r) => r.A.Records.Any(l => l.Shapes.Contains("breakthrough") || l.Rel.Album.PeakListens >= BigRecordPeak);
                double Share(Run r) => r.P.S.Fans.Values.Sum(f => f.Devoted + f.ElsewhereDevoted) / Math.Max(1.0, r.P.S.Fans.Values.Sum(f => f.Everywhere));
                double CoreShare(Run r) => r.A.Records.Count == 0 ? 0 : r.A.Records.Max(l => l.Rel.Album.Scenes.Values.Sum(v => v.Core) / Math.Max(1.0, l.Rel.Album.Scenes.Values.Sum(v => v.FansHeard + v.PublicHeard)));
                bool DevotedNew(Run r) => Devoted(r) && Share(r) >= DevotedShareBar;
                q7Extra.Add(string.Format("  {0,-14} new measure ({1:0}%+ of fans devoted, and {2}+): devoted following {3}%, any success {4}%",
                    st, 100 * DevotedShareBar, DevotedFollowing, Pc(runs.Count(DevotedNew), runs.Count),
                    Pc(runs.Count(r => Acclaim(r) || DevotedNew(r) || Break(r)), runs.Count)));
                q7Extra.Add(string.Format("  {0,-14} devoted share of fans p25/p50/p75 {1:0.00} / {2:0.00} / {3:0.00}; best record's core / everyone who tried it p50 {4:0.000}; careers with a record whose core is {5:0}%+ of its listeners {6}%",
                    st, Pq(runs.Select(Share), 0.25), MedD(runs.Select(Share)), Pq(runs.Select(Share), 0.75), MedD(runs.Select(CoreShare)), 100 * CoreFollowing, Pc(runs.Count(r => CoreShare(r) >= CoreFollowing), runs.Count)));
                string homes = string.Join(",", runs.GroupBy(r => r.Scene).OrderByDescending(g => g.Count()).Select(g => g.Key + (g.Count() == runs.Count ? "" : " " + g.Count())));
                Console.WriteLine("  {0,-14}{1,-22}{2,32}{3,8}{4,9}{5,9}{6,7}%{7,6}%{8,6}%{9,6}%", st, homes.Length > 21 ? homes.Substring(0, 21) : homes,
                    Dist(acc), Med(recs.Select(l => l.Rel.Album.PeakListens)), Med(runs.Select(r => r.London + r.Elsewhere)),
                    Med(runs.Select(r => r.P.S.Fans.Values.Sum(f => f.Devoted + f.ElsewhereDevoted))),
                    Pc(runs.Count(Acclaim), runs.Count), Pc(runs.Count(Devoted), runs.Count), Pc(runs.Count(Break), runs.Count),
                    Pc(runs.Count(r => Acclaim(r) || Devoted(r) || Break(r)), runs.Count));
            }

            var apart = new List<string>();
            foreach (var a in iqr)
            foreach (var b in iqr)
                if (string.CompareOrdinal(a.Key, b.Key) < 0 && (a.Value.hi < b.Value.lo || b.Value.hi < a.Value.lo)) apart.Add(a.Key + " / " + b.Key);
            Console.WriteLine("  acclaim middle halves (p25..p75) that don't overlap: {0}", apart.Count == 0 ? "none, every pair overlaps" : string.Join("; ", apart));
            Console.WriteLine("  Q7 records past the artist cap: {0}", all.Where(r => IsQ7(r.Strategy)).Sum(r => r.A.CapOver));
            Console.WriteLine("Devoted followings, other measures:");
            foreach (var l in q7Extra) Console.WriteLine(l);
        }

        static string Abbrev(string shape)
        {
            switch (shape)
            {
                case "two singles": return "2sngl";
                case "cult classic": return "cult";
                case "breakthrough": return "break";
                case "difficult follow-up": return "follow";
                case "late favourite": return "late";
                case "unreviewed debut": return "unrev";
                case "early champion": return "champ";
                case "reassessed up": return "up";
                case "reassessed down": return "down";
                case "overlooked masterpiece": return "overl";
                case "one-off": return "1off";
                case "fans won back": return "back";
                default: return shape;
            }
        }

        static double Pq(IEnumerable<double> xs, double q)
        {
            var l = xs.OrderBy(v => v).ToList();
            return l.Count == 0 ? 0 : l[Math.Min(l.Count - 1, (int) (l.Count * q))];
        }

        static double Sd(IEnumerable<double> xs)
        {
            var l = xs.ToList();
            if (l.Count < 2) return 0;
            double m = l.Average();
            return Math.Sqrt(l.Sum(v => (v - m) * (v - m)) / (l.Count - 1));
        }
    }
}
