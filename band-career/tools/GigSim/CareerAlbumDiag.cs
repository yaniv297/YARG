using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace GigSim
{
    /// <summary>
    /// CareerSim album diagnostics (T49, --diag): what drives fans drifting, eras, surprise favourites, reassessment and the
    /// press, read from the rules' own parts. For tuning only.
    /// </summary>
    static partial class CareerCmd
    {
        internal sealed class AlbumDiag
        {
            /// <summary>Each release: single or record, felt change when it came out, fans lapsed and returned in the 8 weeks after.</summary>
            public List<(bool record, double felt, int lapsed, int returned, int day)> Releases = new List<(bool, double, int, int, int)>();
            /// <summary>Lapses with no release in the 8 weeks before.</summary>
            public int LapsedAlone;
            /// <summary>Each EP or album: distance to the current era and to the changes waiting, when it came out.</summary>
            public List<(double toEra, double toPending, int index)> Eras = new List<(double, double, int)>();
        }

        static void AttachDiag(Rig rig, Player p, Run run)
        {
            var d = run.A.Diag = new AlbumDiag();
            var w = rig.World;
            p.OnContinue = (s, res) =>
            {
                int today = s.Today.Day;
                foreach (var e in res.Events)
                {
                    if (e.Kind == ListeningEventKind.Released)
                    {
                        var rec = s.Recordings.FirstOrDefault(r => r.Id == e.RecordingId);
                        if (rec != null) d.Releases.Add((false, ChangeModel.Felt(w, s, ChangeModel.SongSound(w, s, rec.SongKey)), 0, 0, today));
                    }
                    else if (e.Kind == ListeningEventKind.AlbumReleased && e.ReleaseId.HasValue)
                    {
                        var rel = s.Releases.First(r => r.Id == e.ReleaseId.Value);
                        var sound = IdentityModel.SoundOf(w, s, rel);
                        d.Releases.Add((true, ChangeModel.Felt(w, s, sound.Average), 0, 0, today));
                        var eras = s.Identity.Eras;
                        // The identity tick runs after the album tick: the era as it stood before this record.
                        var era = eras.LastOrDefault(x => !x.Releases.Contains(rel.Id) || x.Releases.Count > 1);
                        if (era != null)
                        {
                            var others = era.Releases.Where(x => x != rel.Id).ToList();
                            double toEra = others.Count == 0 ? 0 : IdentityModel.Distance(w.Tuning.Album, sound, IdentityModel.SoundOf(w, s, others));
                            var pend = s.Identity.Pending.Where(x => x != rel.Id).ToList();
                            double toPending = pend.Count == 0 ? -1 : IdentityModel.Distance(w.Tuning.Album, sound, IdentityModel.SoundOf(w, s, pend));
                            d.Eras.Add((toEra, toPending, s.Releases.Count(r => r.Kind != ReleaseKind.Single && r.Date < rel.Date)));
                        }
                    }
                    else if (e.Kind == ListeningEventKind.FansLapsed || e.Kind == ListeningEventKind.FansReturned)
                    {
                        bool lapse = e.Kind == ListeningEventKind.FansLapsed;
                        int i = d.Releases.FindLastIndex(x => today - x.day <= 56);
                        if (i < 0)
                        {
                            if (lapse) d.LapsedAlone += e.Listens;
                            continue;
                        }

                        var x = d.Releases[i];
                        d.Releases[i] = lapse ? (x.record, x.felt, x.lapsed + e.Listens, x.returned, x.day) : (x.record, x.felt, x.lapsed, x.returned + e.Listens, x.day);
                    }
                }
            };
        }

        static void DiagReport(Rig rig, List<Run> all, string[] strategies)
        {
            var w = rig.World;
            var at = w.Tuning.Album;
            var rt = at.Reassess;
            var sts = strategies.Where(IsAlbumStrategy).ToList();
            var runs = all.Where(r => IsAlbumStrategy(r.Strategy) && r.A.Diag != null).ToList();
            if (runs.Count == 0) return;
            Console.WriteLine();
            Console.WriteLine("=== Album diagnostics (--diag) ===");

            Console.WriteLine("Felt change at release (0..1) and fans lapsed in the 8 weeks after: share of releases with felt > 0, felt p50/p90 of those, lapses per release (mean), share of all lapses");
            foreach (var st in sts)
            {
                var rs = runs.Where(r => r.Strategy == st).ToList();
                foreach (bool record in new[] { false, true })
                {
                    var xs = rs.SelectMany(r => r.A.Diag.Releases.Where(x => x.record == record)).ToList();
                    if (xs.Count == 0) continue;
                    var felt = xs.Where(x => x.felt > 0).Select(x => x.felt).ToList();
                    int lapsed = xs.Sum(x => x.lapsed), allLapsed = rs.Sum(r => r.A.Diag.Releases.Sum(x => x.lapsed) + r.A.Diag.LapsedAlone);
                    Console.WriteLine("  {0,-15} {1,-7} n {2,4}, felt>0 {3,3}%, felt p50 {4:0.00} p90 {5:0.00}, lapsed/release {6,6:0.0} (with felt>=0.3: {7,6:0.0}), returned/release {8,6:0.0}, share of lapses {9}%",
                        st, record ? "records" : "singles", xs.Count, Pc(felt.Count, xs.Count), felt.Count == 0 ? 0 : MedD(felt), Pq(felt, 0.9),
                        xs.Average(x => x.lapsed), xs.Where(x => x.felt >= 0.3).Select(x => (double) x.lapsed).DefaultIfEmpty(0).Average(), xs.Average(x => x.returned), Pc(lapsed, allLapsed));
                }
            }

            Console.WriteLine();
            Console.WriteLine("Eras: each EP or album's distance to the era before it (and to changes waiting); album.eraDistance " + at.EraDistance);
            foreach (var st in sts)
            {
                var rs = runs.Where(r => r.Strategy == st).ToList();
                var xs = rs.SelectMany(r => r.A.Diag.Eras).ToList();
                if (xs.Count == 0) continue;
                Console.WriteLine("  {0,-15} to era p10/p50/p90 {1:0.00} / {2:0.00} / {3:0.00}, past eraDistance {4}%, to waiting p50 {5:0.00}; careers with a new era {6}%, one-offs per career {7:0.0}",
                    st, Pq(xs.Select(x => x.toEra), 0.1), MedD(xs.Select(x => x.toEra)), Pq(xs.Select(x => x.toEra), 0.9), Pc(xs.Count(x => x.toEra > at.EraDistance), xs.Count),
                    xs.Any(x => x.toPending >= 0) ? MedD(xs.Where(x => x.toPending >= 0).Select(x => x.toPending)) : -1,
                    Pc(rs.Count(r => r.A.Eras > 1), rs.Count), rs.Average(r => (double) r.P.S.Identity.Eras.Sum(e => e.Departures.Count)));
            }

            Console.WriteLine();
            Console.WriteLine("Surprise favourites: records with singles, share with a favourite, and the best other track's engaged listeners / the best single's at the end (p25/p50/p75)");
            foreach (var st in sts)
            {
                var recs = runs.Where(r => r.Strategy == st).SelectMany(r => r.A.Records.Select(l => (r, l))).ToList();
                var ratios = new List<double>();
                int withSingles = 0, fav = 0;
                foreach (var (r, l) in recs)
                {
                    var s = r.P.S;
                    var tracks = l.Rel.Tracks.Select(id => s.Recordings.First(q => q.Id == id)).ToList();
                    bool IsSingle(Recording q) => q.AppearsOn.Any(id => s.Releases.Any(x => x.Id == id && x.Kind == ReleaseKind.Single));
                    double Eng(Recording q) => q.Scenes.Values.Sum(a => a.Engaged + a.Core);
                    var singles = tracks.Where(IsSingle).ToList();
                    var rest = tracks.Where(q => !IsSingle(q)).ToList();
                    if (singles.Count == 0 || rest.Count == 0) continue;
                    withSingles++;
                    if (l.Surprise.HasValue) fav++;
                    ratios.Add(rest.Max(Eng) / Math.Max(1, singles.Max(Eng)));
                }

                if (withSingles == 0) continue;
                Console.WriteLine("  {0,-15} {1,4} records with singles, favourite on {2,3}%, ratio {3:0.00} / {4:0.00} / {5:0.00}", st, withSingles, Pc(fav, withSingles),
                    Pq(ratios, 0.25), MedD(ratios), Pq(ratios, 0.75));
            }

            Console.WriteLine();
            Console.WriteLine("Reassessment terms (median, p10..p90) over every checkpoint run:");
            var rsm = runs.SelectMany(r => r.A.Records.SelectMany(l => (l.Rel.Standing?.Reassessments ?? new List<Reassessment>()).Select(x => (l, x)))).ToList();
            if (rsm.Count > 0)
            {
                string T(string name, Func<Reassessment, double> f)
                {
                    var v = rsm.Select(x => f(x.x)).ToList();
                    return string.Format("{0} {1:+0.000;-0.000} ({2:+0.000;-0.000}..{3:+0.000;-0.000})", name, MedD(v), Pq(v, 0.1), Pq(v, 0.9));
                }

                double Prev(Reassessment x) => x.Before ?? x.Reconsideration;
                Console.WriteLine("  n {0}; " + T("reconsideration", x => rt.ReconsiderWeight * (x.Reconsideration - Prev(x))), rsm.Count);
                Console.WriteLine("  " + T("caring", x => rt.CaringWeight * Math.Max(-1, Math.Min(1, (x.Caring - rt.CaringMid) / rt.CaringMid))) + "  raw caring share " + MedD(rsm.Select(x => x.x.Caring)).ToString("0.00"));
                Console.WriteLine("  " + T("attachment", x => rt.AttachmentWeight * (x.Attachment - rt.AttachmentMid)) + "  raw " + MedD(rsm.Select(x => x.x.Attachment)).ToString("0.00"));
                Console.WriteLine("  " + T("rediscovery", x => rt.RediscoveryWeight * Math.Max(-1, Math.Min(1, (x.Rediscovery - rt.RediscoveryMid) / rt.RediscoveryFull))) + "  raw " + MedD(rsm.Select(x => x.x.Rediscovery)).ToString("0.00"));
                Console.WriteLine("  " + T("development", x => rt.DevelopmentWeight * x.Development));
                Console.WriteLine("  " + T("after - before", x => x.After - Prev(x)) + "; up by the story margin " + Pc(rsm.Count(x => x.x.Story == ReassessmentStory.Rose), rsm.Count)
                                  + "%, down " + Pc(rsm.Count(x => x.x.Story == ReassessmentStory.Fell), rsm.Count) + "%, defining " + Pc(rsm.Count(x => x.x.Story == ReassessmentStory.Defining), rsm.Count) + "%");
            }

            Console.WriteLine();
            Console.WriteLine("Press: per strategy, the tracks part (best few) and the length-weighted mean track appeal in the record's best scene, and the gap (median)");
            foreach (var st in sts)
            {
                var recs = runs.Where(r => r.Strategy == st).SelectMany(r => r.A.Records.Select(l => (r, l))).ToList();
                if (recs.Count == 0) continue;
                var gaps = new List<double>();
                foreach (var (r, l) in recs)
                {
                    var parts = rig.Career.AlbumAppeal(r.P.S, l.Rel.Id, l.Scene);
                    var mins = l.Rel.Tracks.Select(id => Minutes(rig, r.P.S.Recordings.First(q => q.Id == id).SongKey)).ToList();
                    double mean = parts.TrackAppeal.Select((a, i) => a * mins[i]).Sum() / mins.Sum();
                    gaps.Add(parts.Tracks - mean);
                }

                Console.WriteLine("  {0,-15} tracks {1:0.000}, gap to the mean track {2:0.000} (p90 {3:0.000}), reception {4:0.00}", st, MedD(recs.Select(x => x.l.Tracks)), MedD(gaps), Pq(gaps, 0.9),
                    recs.Any(x => x.l.Reception.HasValue) ? MedD(recs.Where(x => x.l.Reception.HasValue).Select(x => x.l.Reception.Value)) : 0);
            }
        }
    }
}
