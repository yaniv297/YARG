using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// CareerSim per-scene table (--scene-table): the folk check (reports/folk-check-2026-12-16.md). Compares the scenes on
    /// five things that aren't "how big was the biggest hit": fan retention, album reception, catalogue longevity, live
    /// attendance against the band's audience, and the share of sustainable careers. All careers but live-only; the scene
    /// is the band's home scene. Measurement only: reads the finished states, changes nothing.
    /// </summary>
    static partial class CareerCmd
    {
        const double SceneAcclaimBar = 0.7;

        static void SceneTable(Rig rig, List<Run> all, string[] scenes, int years)
        {
            var w = rig.World;
            var t = w.Tuning.Release;
            Console.WriteLine();
            Console.WriteLine("=== Scenes (--scene-table): release careers only (live-only left out), home scene = the band's scene; medians unless said ===");

            string Row(string sc, params string[] cells) => "  " + sc.PadRight(7) + string.Join("", cells.Select(c => c.PadLeft(12)));
            List<Run> Of(string sc) => all.Where(r => r.Scene == sc && r.Strategy != "live").ToList();
            string P0(double v) => (100 * v).ToString("0") + "%";
            string P1(double v) => (100 * v).ToString("0.0") + "%";
            string D2(double v) => v.ToString("0.00");

            // ---- 1. retention ----
            Console.WriteLine();
            Console.WriteLine("1. Fan retention. kept = fans now / (fans now + lapsed now + drifted after bad gigs), everywhere; lapsed = lapsed now / ever won;");
            Console.WriteLine("   devoted = devoted share of all fans; any lapse = careers with lapsed fans; growth = London fans in the last year / two years before (later careers still growing?).");
            Console.WriteLine(Row("scene", "careers", "kept", "lapsed", "any lapse", "devoted", "growth"));
            foreach (var sc in scenes)
            {
                var rs = Of(sc);
                if (rs.Count == 0) continue;
                double Fans(Run r) => r.P.S.Fans.Values.Sum(f => f.Everywhere);
                double Lapsed(Run r) => r.P.S.Fans.Values.Sum(f => f.Lapsed + f.ElsewhereLapsed);
                double Ever(Run r) => Math.Max(1, Fans(r) + Lapsed(r) + r.Drifted);
                var growth = rs.Where(r => years >= 3 && r.Years[years - 3].london > 0).Select(r => r.London / (double) r.Years[years - 3].london).ToList();
                Console.WriteLine(Row(sc, rs.Count.ToString(), P1(MedD(rs.Select(r => Fans(r) / Ever(r)))), P1(MedD(rs.Select(r => Lapsed(r) / Ever(r)))),
                    P0(rs.Count(r => Lapsed(r) > 0) / (double) rs.Count), P0(MedD(rs.Select(r => r.P.S.Fans.Values.Sum(f => f.Devoted + f.ElsewhereDevoted) / Math.Max(1.0, Fans(r))))),
                    growth.Count == 0 ? "-" : D2(MedD(growth))));
            }

            // ---- 2. album reception ----
            Console.WriteLine();
            Console.WriteLine("2. Album reception (EPs and albums of the album strategies). reviewed = records with a review; reviews = per record;");
            Console.WriteLine("   reception p50 / p75 of reviewed records; standing = retrospective if any, else reception; acclaimed = records (careers) with reception or standing " + SceneAcclaimBar.ToString("0.00") + "+.");
            Console.WriteLine(Row("scene", "records", "reviewed", "reviews", "rec p50", "rec p75", "standing", "acclaimed", "acc careers"));
            foreach (var sc in scenes)
            {
                var rs = Of(sc).Where(r => IsAlbumStrategy(r.Strategy)).ToList();
                var recs = rs.SelectMany(r => r.A.Records).ToList();
                if (recs.Count == 0) { Console.WriteLine(Row(sc, "0")); continue; }
                var rec = recs.Where(l => l.Reception.HasValue).Select(l => l.Reception.Value).ToList();
                var st = recs.Where(l => l.Standing.HasValue).Select(l => l.Standing.Value).ToList();
                bool Acc(AlbumLine l) => Math.Max(l.Reception ?? 0, l.Retro ?? 0) >= SceneAcclaimBar;
                Console.WriteLine(Row(sc, recs.Count.ToString(), P0(recs.Count(l => l.Reviews > 0) / (double) recs.Count), Med(recs.Select(l => l.Reviews)),
                    rec.Count == 0 ? "-" : D2(MedD(rec)), rec.Count == 0 ? "-" : D2(Pq(rec, 0.75)), st.Count == 0 ? "-" : D2(MedD(st)),
                    P0(recs.Count(Acc) / (double) recs.Count), P0(rs.Count(r => r.A.Records.Any(Acc)) / (double) Math.Max(1, rs.Count))));
            }

            // ---- 3. catalogue longevity ----
            Console.WriteLine();
            Console.WriteLine("3. Catalogue longevity. wk52 / wk104 = a released recording's listens in that week / its peak week (recordings out that long);");
            Console.WriteLine("   plays/head = lifetime listens per person who heard it; album kept = EP/album listeners still with it (committed + core) / everyone who ever committed");
            Console.WriteLine("   (records out a year+); album yr2 = an album's mean week in its second year / its peak week; old share = last year's listens from recordings out 2+ years before it.");
            Console.WriteLine(Row("scene", "recordings", "wk52/peak", "wk104/peak", "plays/head", "album kept", "album yr2", "old share"));
            foreach (var sc in scenes)
            {
                var rs = Of(sc);
                if (rs.Count == 0) continue;
                var recs = rs.SelectMany(r => r.Singles).ToList();
                var r52 = recs.Where(s => s.Listens.Count >= 52 && s.Rec.PeakListens > 0).Select(s => s.Wk(52) / (double) s.Rec.PeakListens).ToList();
                var r104 = recs.Where(s => s.Listens.Count >= 104 && s.Rec.PeakListens > 0).Select(s => s.Wk(104) / (double) s.Rec.PeakListens).ToList();
                var ppl = recs.Select(s => s.Rec.TotalListens / Math.Max(1, Aware(s.Rec))).ToList();
                var albums = rs.SelectMany(r => r.A.Records).Where(l => l.Rel.Album.WeeklyListens.Count >= 52).ToList();
                var kept = albums.Select(l => l.Rel.Album.Scenes.Values.Sum(a => a.Committed + a.Core) / Math.Max(1e-9, l.Rel.Album.Scenes.Values.Sum(a => a.CommittedEver)))
                    .Where(x => !double.IsNaN(x) && x < 1e6).ToList();
                var yr2 = rs.SelectMany(r => r.A.Records).Where(l => l.Rel.Album.WeeklyListens.Count >= 104 && l.Rel.Album.PeakListens > 0)
                    .Select(l => l.Rel.Album.WeeklyListens.Skip(52).Take(52).Average() / l.Rel.Album.PeakListens).ToList();
                var old = rs.Select(r => OldShare(r, years)).Where(x => x >= 0).ToList();
                Console.WriteLine(Row(sc, recs.Count.ToString(), r52.Count == 0 ? "-" : D2(MedD(r52)), r104.Count == 0 ? "-" : D2(MedD(r104)), ppl.Count == 0 ? "-" : D2(MedD(ppl)),
                    kept.Count == 0 ? "-" : D2(MedD(kept)), yr2.Count == 0 ? "-" : D2(MedD(yr2)), old.Count == 0 ? "-" : P0(MedD(old))));
            }

            // ---- 4. live attendance against the audience ----
            Console.WriteLine();
            Console.WriteLine("4. Live attendance against the audience. att/fans = a gig's attendance / the band's London fans before it (gigs with 200+ fans), all gigs and the");
            Console.WriteLine("   last year's; sold out = share of gigs sold out (last year); fill = mean fill (last year); tier5 sold = careers that sold out a 2,500-5,000 room;");
            Console.WriteLine("   home/aud = London fans in the home scene / the city's gig-goers in that scene (city sceneAudience) at the end.");
            Console.WriteLine(Row("scene", "att/fans", "late a/f", "sold out", "fill", "tier5 sold", "home/aud", "aud"));
            foreach (var sc in scenes)
            {
                var rs = Of(sc);
                if (rs.Count == 0) continue;
                int lastYear = (years - 1) * 364;
                double AttFans(Run r, int from)
                {
                    var xs = r.P.Log.Where(l => !l.Cancelled && l.Date.Day >= from).Select(l => (l, before: l.FansTotal - (int) l.NewFans)).Where(x => x.before >= 200)
                        .Select(x => x.l.Attendance / (double) x.before).ToList();
                    return xs.Count == 0 ? double.NaN : MedD(xs);
                }

                var all1 = rs.Select(r => AttFans(r, 0)).Where(x => !double.IsNaN(x)).ToList();
                var late = rs.Select(r => AttFans(r, lastYear)).Where(x => !double.IsNaN(x)).ToList();
                var lateGigs = rs.SelectMany(r => r.P.Log.Where(l => !l.Cancelled && l.Date.Day >= lastYear)).ToList();
                int aud = w.SceneAudience(sc);
                var home = rs.Select(r => r.P.S.Fans.TryGetValue(sc, out var f) ? f.Total / (double) Math.Max(1, aud) : 0).ToList();
                Console.WriteLine(Row(sc, all1.Count == 0 ? "-" : D2(MedD(all1)), late.Count == 0 ? "-" : D2(MedD(late)),
                    lateGigs.Count == 0 ? "-" : P0(lateGigs.Count(l => l.SoldOut) / (double) lateGigs.Count),
                    lateGigs.Count == 0 ? "-" : P0(lateGigs.Average(l => l.Capacity <= 0 ? 0 : l.Attendance / (double) l.Capacity)),
                    P0(rs.Count(r => r.MaxSoldTier >= 5) / (double) rs.Count), P0(MedD(home)), aud.ToString()));
            }

            // ---- 5. sustainable careers and the big hits ----
            Console.WriteLine();
            Console.WriteLine("5. Sustainable careers (the outcome buckets): niche+ = sold out a 1,000-2,500 room, a 25k+ single or a single still 1k+/wk two years on, or better;");
            Console.WriteLine("   modest- = obscure or modest. Big hits for contrast: exceptional share, best single's peak p50 / p90, world size (release.worldSize).");
            Console.WriteLine(Row("scene", "modest-", "niche+", "major+", "exceptional", "best p50", "best p90", "funds p50", "world"));
            foreach (var sc in scenes)
            {
                var rs = Of(sc);
                if (rs.Count == 0) continue;
                int B(Run r) => Array.IndexOf(Buckets, r.Bucket);
                Console.WriteLine(Row(sc, P0(rs.Count(r => B(r) <= 1) / (double) rs.Count), P0(rs.Count(r => B(r) >= 2) / (double) rs.Count), P0(rs.Count(r => B(r) >= 3) / (double) rs.Count),
                    P0(rs.Count(r => B(r) >= 4) / (double) rs.Count), Med(rs.Select(r => r.Best)), Pct(rs.Select(r => r.Best), 0.9), Med(rs.Select(r => r.Funds)),
                    Listening.WorldSize(t, sc).ToString()));
            }

            // ---- probes for a cause ----
            Console.WriteLine();
            Console.WriteLine("Probes. flop = singles with the flop shape; big flop = A-sides with a big campaign that flopped; home fit = released recordings' fit to the home scene;");
            Console.WriteLine("home fans = the home scene's share of all the band's fans; tier4 sold = careers that sold out a 1,000-2,500 room; first SO = first sell-out gig (median).");
            Console.WriteLine(Row("scene", "flop", "big flop", "home fit", "home fans", "tier4 sold", "first SO", "London", "elsewhere"));
            foreach (var sc in scenes)
            {
                var rs = Of(sc);
                if (rs.Count == 0) continue;
                var recs = rs.SelectMany(r => r.Singles).ToList();
                var big = recs.Where(s => s.Promo.Contains("big")).ToList();
                var fit = rs.SelectMany(r => r.Singles.Select(s => rig.Fit(s.Rec.SongKey, sc))).ToList();
                var homeFans = rs.Select(r => r.P.S.Fans.TryGetValue(sc, out var f) ? f.Everywhere / Math.Max(1.0, r.P.S.Fans.Values.Sum(x => x.Everywhere)) : 0).ToList();
                Console.WriteLine(Row(sc, P0(recs.Count(s => s.Shapes.Contains("flop")) / (double) Math.Max(1, recs.Count)),
                    big.Count == 0 ? "-" : P0(big.Count(s => s.Shapes.Contains("flop")) / (double) big.Count) + "/" + big.Count,
                    fit.Count == 0 ? "-" : D2(MedD(fit)), P0(MedD(homeFans)), P0(rs.Count(r => r.MaxSoldTier >= 4) / (double) rs.Count),
                    Med(rs.Where(r => r.FirstSellOut > 0).Select(r => r.FirstSellOut)), Med(rs.Select(r => r.London)), Med(rs.Select(r => r.Elsewhere))));
            }

            // ---- the library side: each scene's best songs and how much the genre hint gives them ----
            Console.WriteLine();
            Console.WriteLine("Library. A band starts from its scene's top 40 by fit (one song per artist). fit #1 / #10 / #40; genre+ = top 40 songs whose library genre the");
            Console.WriteLine("scene lists with a positive hint; genre part = mean of taste.wGenre x hint over the top 40; top genres = the top 40's commonest library genres.");
            Console.WriteLine(Row("scene", "#1", "#10", "#40", "genre+", "genre part") + "  top genres");
            foreach (var sc in scenes)
            {
                var def = w.Scene(sc);
                var fits = rig.Library.Select(s => rig.Fit(s.Key, sc)).OrderByDescending(v => v).ToList();
                var top = rig.Career.StartingSongs(rig.TopFit(sc, rig.Library.Count), 40).ToList();
                double Hint(LibrarySong s)
                {
                    string g = Prof(rig, s.Key).Genre;
                    return g != null && def.Genres.TryGetValue(g, out var v) ? v : 0;
                }

                string genres = string.Join(", ", top.GroupBy(s => string.IsNullOrEmpty(Prof(rig, s.Key).Genre) ? "none" : Prof(rig, s.Key).Genre).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                    .Take(4).Select(g => g.Key + " " + g.Count()));
                Console.WriteLine(Row(sc, D2(fits[0]), D2(fits[9]), D2(fits[39]), top.Count(s => Hint(s) > 0).ToString(), (w.Tuning.Taste.WGenre * top.Average(Hint)).ToString("0.000")) + "  " + genres);
            }
        }

        /// <summary>The share of the band's listens in its last year that came from recordings released 2+ years before that year; -1 with no listens.</summary>
        static double OldShare(Run r, int years)
        {
            int from = (years - 1) * 52, to = years * 52, cutoff = (years - 3) * 364;
            double tot = 0, old = 0;
            foreach (var rec in r.P.S.Recordings.Where(x => x.ReleasedOn.HasValue))
            {
                int start = (rec.ReleasedOn.Value.Day + 6) / 7;
                for (int i = Math.Max(0, from - start); i < rec.WeeklyListens.Count && start + i < to; i++)
                {
                    tot += rec.WeeklyListens[i];
                    if (rec.ReleasedOn.Value.Day < cutoff) old += rec.WeeklyListens[i];
                }
            }

            return tot <= 0 || years < 3 ? -1 : old / tot;
        }
    }
}
