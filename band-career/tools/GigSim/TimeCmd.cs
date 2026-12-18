using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// Real playing time to each career milestone ("the simulation isn't a punishment"). Drives careers the way a player
    /// would and counts every song actually played in YARG (gig songs, rehearsal plays, studio takes), the real hours
    /// (song lengths plus a menu overhead) and the in-game weeks until each milestone. Measures only; tunes nothing.
    ///
    /// Policies:
    ///   realistic (default): 6 starting songs; one rehearsal session (a few plays of songs still being learned) before
    ///     every gig; new songs adopted two at a time from the band's taste list whenever fewer than two are being learned;
    ///     weekly gigs at the biggest venue that says yes; sets fill the slot, songs that can't be simulated yet are played,
    ///     plus enough eligible ones to reach --manual played songs; first single once a few songs are mastered, then one
    ///     every --every days, each with one studio take per song (--takes), a small campaign and a radio pitch when affordable (--promo none|small|pitch|small+pitch).
    ///   best / climb: the pacing command's band (40 songs rehearsed to mastery up front, counted as rehearsal plays here),
    ///     every set song played for real, no singles. best = biggest venue that says yes, climb = one tier above the best sell-out.
    /// </summary>
    static class TimeCmd
    {
        public static readonly string[] Milestones =
        {
            "full house", "sell-out", "100 fans", "500 fans", "1000 fans", "gig at 200+ cap", "gig at 400+ cap",
            "tier 2", "tier 3", "tier 4", "tier 5", "first single out", "single caught on", "first sung back",
        };

        sealed class Opts
        {
            public string Policy = "realistic";
            public string Venues = "best";
            public int Years = 3, MaxGigs = 400, Pool = 40, Start = 6, Manual = 3, Rehearse = 4, Takes = 1, FirstAfter = 4, Every = 91;
            public double GigOverhead = 8, SessionOverhead = 3, StudioOverhead = 5, PerSong = 0.5, Evening = 120;
            public bool Singles = true;
            public string Promo = "small+pitch";
        }

        /// <summary>The real time spent so far, and when each milestone was first reached.</summary>
        sealed class Clock
        {
            public int Gig, Reh, Studio, Gigs, Sessions, StudioSessions;
            public double Minutes;
            public int Songs => Gig + Reh + Studio;
        }

        sealed class Hit
        {
            public int Gig, Reh, Studio, Gigs, Week;
            public double Hours;
            public int Songs => Gig + Reh + Studio;
        }

        sealed class Run
        {
            public string Scene;
            public int Seed;
            public double Pct;
            public Dictionary<string, Hit> Hits = new Dictionary<string, Hit>();
            public Clock End;
            public int Weeks, Fans, Repertoire;
        }

        public static int Run_(Rig rig, Dictionary<string, string> a)
        {
            var o = new Opts
            {
                Policy = a.Get("policy", "realistic"), Venues = a.Get("venues", "best"), Years = a.Int("years", 3), MaxGigs = a.Int("max-gigs", 400), Pool = a.Int("pool", 40),
                Start = a.Int("start", 6), Manual = a.Int("manual", 3), Rehearse = a.Int("rehearse", 4), Takes = a.Int("takes", 1),
                FirstAfter = a.Int("first-after", 4), Every = a.Int("every", 91), GigOverhead = a.Dbl("gig-overhead", 8),
                SessionOverhead = a.Dbl("session-overhead", 3), StudioOverhead = a.Dbl("studio-overhead", 5), PerSong = a.Dbl("per-song", 0.5),
                Evening = a.Dbl("evening", 120), Singles = !a.ContainsKey("no-singles"), Promo = a.Get("promo", "small+pitch"),
            };
            var scenes = a.Get("scenes", "indie,rock,punk,folk,metal,pop,prog").Split(',');
            var pcts = a.Get("percents", "0.93,0.97,1.0").Split(',').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            int seeds = a.Int("seeds", 10);
            bool perScene = !a.ContainsKey("no-scenes");

            if (a.ContainsKey("detail"))
            {
                var one = Play(rig, scenes[0], a.Int("seed", 1), pcts[0], o, true);
                Console.WriteLine("milestones: " + string.Join(", ", Milestones.Where(m => one.Hits.ContainsKey(m)).Select(m => m + " @gig " + one.Hits[m].Gigs + " " + F.N(one.Hits[m].Hours, "0.0") + "h")));
                return 0;
            }

            var jobs = (from pc in pcts from sc in scenes from sd in Enumerable.Range(1, seeds) select (pc, sc, sd)).ToList();
            var res = new Run[jobs.Count];
            var clock = System.Diagnostics.Stopwatch.StartNew();
            System.Threading.Tasks.Parallel.For(0, jobs.Count, i => res[i] = Play(rig, jobs[i].sc, jobs[i].sd, jobs[i].pc, o));

            Console.WriteLine("# GigSim time: real playing time to each milestone");
            Console.WriteLine();
            Console.WriteLine("policy {0}, venues {1}, {2} in-game years (max {3} gigs), seeds 1..{4}, scenes {5} ({6} careers, {7:0}s)",
                o.Policy, o.Venues, o.Years, o.MaxGigs, seeds, string.Join(",", scenes), res.Length, clock.Elapsed.TotalSeconds);
            Console.WriteLine("time model: song length from the library (4 min if unknown) + {0} min between songs; + {1} min per gig, {2} per rehearsal session, {3} per studio session; evening = {4} min",
                F.N(o.PerSong, "0.#"), F.N(o.GigOverhead, "0.#"), F.N(o.SessionOverhead, "0.#"), F.N(o.StudioOverhead, "0.#"), F.N(o.Evening, "0"));
            if (o.Policy == "realistic")
                Console.WriteLine("realistic: start {0} songs, {1} rehearsal plays per gig, at least {2} songs played per gig, first single after {3} mastered songs, then every {4} days, {5} studio take(s) per song, promotion {7}{6}",
                    o.Start, o.Rehearse, o.Manual, o.FirstAfter, o.Every, o.Takes, o.Singles ? "" : " (no singles)", o.Promo);
            Console.WriteLine("Each cell: median (min-max over careers that got there), reached/careers. Songs = gig + rehearsal + studio; evenings = hours / {0:0.#}.", o.Evening / 60);

            foreach (var pc in pcts)
            {
                var runs = res.Where(r => r.Pct == pc).ToList();
                Console.WriteLine();
                Console.WriteLine("## {0}", Acc(pc));
                Console.WriteLine();
                Console.WriteLine("| milestone | reached | songs | gig / reh / studio | hours | evenings | gigs | weeks |");
                Console.WriteLine("|---|---|---|---|---|---|---|---|");
                foreach (var m in Milestones)
                {
                    var hits = runs.Where(r => r.Hits.ContainsKey(m)).Select(r => r.Hits[m]).ToList();
                    if (hits.Count == 0) { Console.WriteLine("| {0} | 0/{1} | - | - | - | - | - | - |", m, runs.Count); continue; }
                    Console.WriteLine("| {0} | {1}/{2} | {3} | {4} / {5} / {6} | {7} | {8} | {9} | {10} |", m, hits.Count, runs.Count,
                        Rng_(hits.Select(h => (double) h.Songs), "0"), MedS(hits.Select(h => (double) h.Gig)), MedS(hits.Select(h => (double) h.Reh)), MedS(hits.Select(h => (double) h.Studio)),
                        Rng_(hits.Select(h => h.Hours), "0.0"), Rng_(hits.Select(h => h.Hours * 60 / o.Evening), "0.0"),
                        Rng_(hits.Select(h => (double) h.Gigs), "0"), Rng_(hits.Select(h => (double) h.Week), "0"));
                }

                Console.WriteLine();
                Console.WriteLine("whole run: {0} songs ({1} gig / {2} rehearsal / {3} studio), {4} hours, {5} gigs, {6} weeks, {7} London fans, {8} songs in the repertoire (medians)",
                    MedS(runs.Select(r => (double) r.End.Songs)), MedS(runs.Select(r => (double) r.End.Gig)), MedS(runs.Select(r => (double) r.End.Reh)),
                    MedS(runs.Select(r => (double) r.End.Studio)), MedS(runs.Select(r => r.End.Minutes / 60), "0.0"), MedS(runs.Select(r => (double) r.End.Gigs)),
                    MedS(runs.Select(r => (double) r.Weeks)), MedS(runs.Select(r => (double) r.Fans)), MedS(runs.Select(r => (double) r.Repertoire)));

                if (!perScene) continue;
                var key = new[] { "sell-out", "100 fans", "gig at 400+ cap", "first single out", "single caught on", "first sung back" };
                Console.WriteLine();
                Console.WriteLine("Per scene, median hours (songs) [reached/seeds]:");
                Console.WriteLine();
                Console.WriteLine("| scene | " + string.Join(" | ", key) + " |");
                Console.WriteLine("|---|" + string.Concat(key.Select(_ => "---|")));
                foreach (var sc in scenes)
                {
                    var rs = runs.Where(r => r.Scene == sc).ToList();
                    Console.WriteLine("| {0} | {1} |", sc, string.Join(" | ", key.Select(m =>
                    {
                        var h = rs.Where(r => r.Hits.ContainsKey(m)).Select(r => r.Hits[m]).ToList();
                        return h.Count == 0 ? "- [0/" + rs.Count + "]" : MedS(h.Select(x => x.Hours), "0.0") + " (" + MedS(h.Select(x => (double) x.Songs)) + ") [" + h.Count + "/" + rs.Count + "]";
                    })));
                }
            }

            return 0;
        }

        static string Acc(double pc) => pc >= 0.999 ? "FC (every song full-combo'd)" : (pc * 100).ToString("0", CultureInfo.InvariantCulture) + "%";

        static double Median(IEnumerable<double> v)
        {
            var l = v.OrderBy(x => x).ToList();
            if (l.Count == 0) return double.NaN;
            return l.Count % 2 == 1 ? l[l.Count / 2] : (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2;
        }

        static string MedS(IEnumerable<double> v, string f = "0") => F.N(Median(v), f);

        static string Rng_(IEnumerable<double> v, string f)
        {
            var l = v.ToList();
            return F.N(Median(l), f) + " (" + F.N(l.Min(), f) + "-" + F.N(l.Max(), f) + ")";
        }

        // ---- one career ----

        static double Len(RepertoireEntry e) => e.Song.LengthSeconds > 0 ? e.Song.Minutes : 4.0;

        static Run Play(Rig rig, string scene, int seed, double pct, Opts o, bool detail = false)
        {
            var c = rig.Career;
            var pool = rig.TopFit(scene, o.Pool); // the songs the band learns over the career, best-fitting first
            bool realistic = o.Policy == "realistic";
            var p = new Player(rig, (ulong) seed, realistic ? pool.Take(o.Start) : pool);
            int nextAdopt = realistic ? o.Start : pool.Count;
            var run = new Run { Scene = scene, Seed = seed, Pct = pct };
            var t = new Clock();
            int n = 0; // play counter, so repeated plays on one day get their own noise

            void Rehearse(IEnumerable<string> keys)
            {
                var list = keys.ToList();
                if (list.Count == 0) return;
                var raws = list.Select(k => p.Raw(k, pct, "time-reh", n++)).ToList();
                p.S = c.RecordRehearsal(p.S, raws).State;
                t.Reh += list.Count;
                t.Minutes += list.Sum(k => Len(p.S.Repertoire[k]) + o.PerSong);
            }

            bool Mastered(string k) => RepertoireRules.IsMastered(p.S.Repertoire[k], rig.World.Tuning);

            if (!realistic)
            {
                // The pacing band: everything rehearsed to mastery before the first gig (counted), one session per round.
                for (int round = 0; round < 20; round++)
                {
                    var todo = p.S.Repertoire.Keys.Where(k => !Mastered(k)).ToList();
                    if (todo.Count == 0) break;
                    Rehearse(todo);
                    t.Sessions++;
                    t.Minutes += o.SessionOverhead;
                }
            }

            VenueFn venues = Venues.Climb(o.Policy == "climb" || o.Venues == "climb");
            SetFn set = realistic ? (SetFn) RealisticSet(o, pct) : Sets.Best(new SetOpts { Pct = pct });
            int end = o.Years * 364;
            int nextRelease = 0;
            double caughtOn = rig.World.Tuning.LiveRelease.CaughtOnPopularity;

            void Mark(string m)
            {
                if (run.Hits.ContainsKey(m)) return;
                run.Hits[m] = new Hit { Gig = t.Gig, Reh = t.Reh, Studio = t.Studio, Gigs = t.Gigs, Hours = t.Minutes / 60, Week = p.S.Today.Day / 7 };
            }

            void Check()
            {
                int fans = p.Fans;
                if (fans >= 100) Mark("100 fans");
                if (fans >= 500) Mark("500 fans");
                if (fans >= 1000) Mark("1000 fans");
                var outNow = p.S.Recordings.Where(r => r.IsOut(p.S.Today)).ToList();
                if (outNow.Any(r => !r.BSide)) Mark("first single out");
                if (outNow.Any(r => r.Popularity >= caughtOn)) Mark("single caught on");
                if (p.S.FirstSungBackDone) Mark("first sung back");
                var g = p.Log.LastOrDefault(l => !l.Cancelled);
                if (g == null) return;
                if (g.Attendance >= g.Capacity) Mark("full house");
                if (g.SoldOut) Mark("sell-out");
                if (g.Capacity >= 200) Mark("gig at 200+ cap");
                if (g.Capacity >= 400) Mark("gig at 400+ cap");
                for (int tier = 2; tier <= 5; tier++) if (g.Tier >= tier) Mark("tier " + tier);
            }

            int guard = 0;
            while (p.S.Today.Day < end && t.Gigs < o.MaxGigs && guard++ < 5000)
            {
                if (realistic)
                {
                    // New material whenever fewer than two songs are being learned.
                    while (p.S.Repertoire.Keys.Count(k => !Mastered(k)) < 2 && nextAdopt < pool.Count)
                        p.S = c.Adopt(p.S, pool[nextAdopt++]).State;

                    // One rehearsal session: the songs closest to mastery first, round robin until the session's plays are used.
                    var learning = p.S.Repertoire.Values.Where(e => !Mastered(e.Song.Key)).OrderByDescending(e => e.MasteryPoints)
                        .ThenBy(e => pool.FindIndex(s => s.Key == e.Song.Key)).Select(e => e.Song.Key).ToList();
                    if (learning.Count > 0)
                    {
                        t.Sessions++;
                        t.Minutes += o.SessionOverhead;
                        for (int i = 0; i < o.Rehearse; i++)
                        {
                            var left = learning.Where(k => !Mastered(k)).ToList();
                            if (left.Count == 0) break;
                            Rehearse(new[] { left[i % left.Count] });
                        }
                    }

                    if (o.Singles && p.S.Today.Day >= nextRelease) Studio(rig, p, pct, o, t, ref n, ref nextRelease);
                    Check();
                }

                // Book like Player.Run: keep a few gigs ahead; nobody will have us = a week passes.
                int tries = 0;
                while (p.Pending.Count() < p.Ahead && tries++ < 2)
                    if (p.BookFirst(venues(p)) == null) break;
                if (!p.Pending.Any())
                {
                    p.S = c.Continue(p.S).State;
                    continue;
                }

                if (p.Pending.First().Date.Day > end) break;
                p.ContinueToGig();
                Check();
                p.PlayToday(set);
                var line = p.Log.Last();
                int played = line.Result.Slots.Count(s => s.Mode == SlotMode.Play && s.Performance.Outcome != SlotOutcome.NotReached);
                t.Gigs++;
                t.Gig += played;
                t.Minutes += o.GigOverhead + line.Result.Slots.Where(s => s.Mode == SlotMode.Play && s.Performance.Outcome != SlotOutcome.NotReached)
                    .Sum(s => Len(p.S.Repertoire[s.SongKey]) + o.PerSong);
                Check();
                if (detail)
                    Console.WriteLine("#{0,-3} wk{1,-4} {2,-20} {3,4}/{4,-4}{5,-9} played {6,2} sim {7,2}  react {8,5}  fans {9,5}  rep {10,2} (mastered {11,2})  {12,5:0.0}h  songs {13} ({14} gig/{15} reh/{16} studio)  singles {17}",
                        t.Gigs, p.S.Today.Day / 7, line.VenueId, line.Attendance, line.Capacity, line.SoldOut ? " SOLD" : "", played, line.Result.Slots.Count - played,
                        F.N(line.Reaction), p.Fans, p.S.Repertoire.Count, p.S.Repertoire.Keys.Count(Mastered), t.Minutes / 60, t.Songs, t.Gig, t.Reh, t.Studio,
                        string.Join(" ", p.S.Recordings.Where(r => r.IsOut(p.S.Today) && !r.BSide).Select(r => "pop" + F.N(r.Popularity, "0"))));
            }

            run.End = t;
            run.Weeks = p.S.Today.Day / 7;
            run.Fans = p.Fans;
            run.Repertoire = p.S.Repertoire.Count;
            return run;
        }

        /// <summary>
        /// The realistic set: the repertoire by fit for this venue, filling the slot. Songs that can't be simulated yet
        /// (not mastered or not debuted) are played; eligible ones are simulated, except enough of the set's best-fitting
        /// ones to reach the played minimum.
        /// </summary>
        static SetFn RealisticSet(Opts o, double pct) => (p, v) =>
        {
            var tuning = p.R.World.Tuning;
            var pool = p.S.Repertoire.Keys.OrderByDescending(k => p.R.VenueFit(k, v)).ThenBy(k => k, StringComparer.Ordinal).ToList();
            double target = p.R.Career.SlotMinutes(p.S, v, p.S.Today), minutes = 0;
            var script = new GigScript();
            foreach (var key in pool)
            {
                if (minutes >= target) break;
                var e = p.S.Repertoire[key];
                script.Slots.Add(new Slot { Key = key, Mode = RepertoireRules.IsEligible(e, tuning) ? SlotMode.Sim : SlotMode.Play, Pct = pct });
                minutes += Len(e);
            }

            int need = Math.Min(Math.Max(o.Manual, Career.ManualSlotsNeeded(tuning, script.Slots.Count)), script.Slots.Count);
            foreach (var s in script.Slots)
            {
                if (script.Slots.Count(x => x.Mode == SlotMode.Play) >= need) break;
                s.Mode = SlotMode.Play;
            }

            return script;
        };

        /// <summary>A studio day: once enough songs are mastered, record the two best (by live reaction, else fit) and put them out with what promotion the band can afford.</summary>
        static void Studio(Rig rig, Player p, double pct, Opts o, Clock t, ref int n, ref int nextRelease)
        {
            var c = rig.Career;
            var rt = rig.World.Tuning.Release;
            var mastered = p.S.Repertoire.Values.Where(e => RepertoireRules.IsMastered(e, rig.World.Tuning)).ToList();
            var free = mastered.Where(e => !p.S.Recordings.Any(r => r.SongKey == e.Song.Key)).ToList();
            if (mastered.Count < o.FirstAfter || free.Count < 2) return;

            double Score(RepertoireEntry e) => p.S.Reputation.TryGetValue(e.Song.Key, out var r) && r.TimesPlayedLive + r.TimesSimulated > 0 ? 10 + r.BestReaction : 0;
            var pick = free.OrderByDescending(Score).ThenBy(e => e.Song.Key, StringComparer.Ordinal).Take(2).ToList();
            var levels = p.StudioFor(pick.Select(e => e.Song.Key));
            if (levels == null) { nextRelease = p.S.Today.Day + 14; return; }
            var takes = new List<RawSlotResult>();
            foreach (var e in pick)
                for (int i = 0; i < o.Takes; i++) takes.Add(p.Raw(e.Song.Key, pct, "time-studio", n++));
            var session = c.RecordSingle(p.S, pick[0].Song.Key, pick[1].Song.Key, takes, levels: levels);
            p.S = session.State;
            t.StudioSessions++;
            t.Studio += takes.Count;
            t.Minutes += o.StudioOverhead + takes.Sum(x => Len(p.S.Repertoire[x.SongKey]) + o.PerSong);
            if (session.Value.Recordings.Count < 2) { nextRelease = p.S.Today.Day + 14; return; }

            var release = c.ScheduleSingle(p.S, session.Value.Recordings[0].Id, session.Value.Recordings[1].Id, c.EarliestRelease(p.S, session.Value.Recordings[0].Id, session.Value.Recordings[1].Id));
            p.S = release.State;
            if (o.Promo.Contains("small") && Money.Available(p.S) >= rt.CampaignSmallCost) p.S = c.Promote(p.S, release.Value.ASide, PromotionKind.CampaignSmall).State;
            if (o.Promo.Contains("pitch") && Money.Available(p.S) >= rt.RadioPitchCost) p.S = c.Promote(p.S, release.Value.ASide, PromotionKind.RadioPitch).State;
            nextRelease = p.S.Today.Day + o.Every;
        }
    }
}
