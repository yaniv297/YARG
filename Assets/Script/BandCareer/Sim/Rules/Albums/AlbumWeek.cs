using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// The Monday tick for EPs and albums (specs/S3-albums.md "The weekly album model"), after the S2 recording tick. People,
    /// not listens, as in S2: exposure reaches people who haven't tried the record yet; each new listener commits to the
    /// whole record or samples it from the top and stops early; every track a new listener hears is one contact for its
    /// recording next Monday (S2 then decides who likes the track). Only the newly committed spread the word or become fans,
    /// and each person converts once across the whole catalogue. Its random draws are its own streams ("album-...").
    /// </summary>
    public static class AlbumWeek
    {
        /// <param name="bd">The designer breakdown, filled when given (Continue with explain): every weekly number with its parts.</param>
        public static List<ListeningEvent> Run(World world, CareerState s, Breakdown bd = null)
        {
            var events = new List<ListeningEvent>();
            var albums = Listening.OutAlbums(s);
            if (albums.Count == 0) return events;

            var rt = world.Tuning.Release;
            var t = world.Tuning.Album;
            var today = s.Today;
            var outNow = s.Recordings.Where(r => r.IsOut(today)).ToList();
            var scenes = world.Scenes.Select(x => x.Id).ToList();
            var fans = scenes.ToDictionary(x => x, x => s.Fans.TryGetValue(x, out var f) ? (double) f.Everywhere : 0);
            double totalFans = fans.Values.Sum();
            var attention = Listening.FollowRates(world, s, outNow, albums);

            // Who has met the band already, per scene (as in S2): every recording's public and every record's.
            var logRecs = scenes.ToDictionary(x => x, x =>
            {
                double wp = Math.Max(1, Listening.WorldSize(rt, x) - fans[x]);
                return outNow.Sum(r => r.Scenes.TryGetValue(x, out var au) ? Math.Log(Math.Max(1e-9, 1 - Math.Min(1, au.PublicAware / wp))) : 0.0);
            });

            // S3 fans and change (T46).
            var ct = t.Change;
            bool known = s.Identity != null && s.Identity.Public.Count > 0;
            bool sustained = known && IdentityModel.SustainedChange(world, s);
            var lapsedNow = new Dictionary<string, int>();
            var returnedNow = new Dictionary<string, int>();

            foreach (var rel in albums)
            {
                var al = rel.Album;
                bool firstWeek = al.WeeklyListens.Count == 0;
                if (firstWeek) events.Add(new ListeningEvent { Kind = ListeningEventKind.AlbumReleased, ReleaseId = rel.Id });

                var tracks = rel.Tracks.Select(id => s.Recordings.First(r => r.Id == id)).ToList();
                var profile = AlbumTracks.ProfileOf(world, s, rel.Tracks);
                var appeal = scenes.ToDictionary(x => x, x => AlbumAppealModel.Of(world, s, rel, x, profile));
                var promo = Campaigns(world, s, rel, appeal, fans, totalFans);
                var spill = SingleSpill(world, s, tracks, scenes, firstWeek);
                double catalogueRate = attention.Catalogue * t.CatalogueWeight;
                double rate = attention.Albums.TryGetValue(rel.Id, out var ar) ? ar : catalogueRate;

                // Change from what the band is known for; the last record as the bar (stakes); anticipation after a loved one.
                double felt = known ? ChangeModel.Felt(world, s, IdentityModel.SoundOf(world, s, rel).Average) : 0;
                var prev = ChangeModel.Previous(s, rel);
                var prevAppeal = prev == null ? null : scenes.ToDictionary(x => x, x => AlbumAppealModel.Of(world, s, prev, x).Total);
                double plainRate = rate;
                if (prev != null && rate > catalogueRate) rate = Math.Min(1, rate + (rate - catalogueRate) * ct.AnticipationMax * ChangeModel.Loved(prev));

                var ab = bd?.Add("album " + rel.Id, 0, rel.Title);
                if (ab != null)
                {
                    var follow = ab.Add("following's pull", rate, firstWeek ? "release week" : "week " + (al.WeeklyListens.Count + 1));
                    follow.Add("catalogue rate", catalogueRate);
                    follow.Add("anticipation", rate - plainRate, prev == null ? "no record before" : "after " + prev.Title + ", loved " + ChangeModel.Loved(prev).ToString("0.00"));
                    ab.Add("felt change", felt, "distance from the public identity past album.change.free");
                    ab.Add("sustained change", sustained ? 1 : 0, "devoted fans can lapse too");
                }

                int listens = 0;
                var wom = new Dictionary<string, double>();
                foreach (var sc in scenes)
                {
                    var parts = appeal[sc];
                    double a = parts.Total;
                    var sb = ab?.Add("scene " + sc, a, "album appeal");
                    if (sb != null)
                    {
                        var ap = sb.Add("appeal", a);
                        ap.Add("tracks", parts.Tracks, "soft mix of the best tracks");
                        ap.Add("shape", parts.Shape);
                        ap.Add("closer", parts.Closer);
                        ap.Add("order", parts.Order);
                        ap.Add("resonance", parts.Resonance, "hidden, per record");
                        ap.Add("noise", parts.Noise);
                    }

                    double att = AlbumAppealModel.Attach(world.Tuning, a);
                    double W = Listening.WorldSize(rt, sc);
                    double F = fans[sc];
                    var aud = al.In(sc);

                    // People who tried it as the public and became fans through another record are fans now: the album's
                    // fan and public counts follow, so its aware never exceeds the scene's people.
                    double Wp = Math.Max(1, W - F);
                    if (aud.PublicHeard > Wp)
                    {
                        aud.FansHeard += aud.PublicHeard - Wp;
                        aud.PublicHeard = Wp;
                    }

                    if (aud.FansHeard > F) aud.FansHeard = F;

                    // 1-2. Exposure: the band's fans, then everyone else (saturating on the scene's people not yet reached).
                    double unheardFans = Math.Max(0, F - aud.FansHeard);
                    double extraFollow = promo.TryGetValue(("follow", sc), out var cf) && F > 0 ? 1 - Math.Exp(-cf / F) : 0;
                    double tierRate = Math.Min(1, rate * FanTiers.Follow(world.Tuning, s, sc, deep: false) * (1 + Announcements.AlbumFollow(world, s, rel))); // T90 tiers, T92 announcement
                    double fanNew = unheardFans * (1 - (1 - tierRate) * (1 - extraFollow));
                    double contacts = aud.Pending + (promo.TryGetValue(("public", sc), out var pc) ? pc : 0) + (spill.TryGetValue(sc, out var sp) ? sp : 0);
                    aud.Pending = 0;
                    double unheard = Math.Max(0, Wp - aud.PublicHeard);
                    double publicNew = unheard * (1 - Math.Exp(-contacts / Wp));
                    if (sb != null)
                    {
                        var ex = sb.Add("exposure", fanNew + publicNew, "new people trying it");
                        ex.Add("fans hearing it", fanNew, "of " + unheardFans.ToString("0") + " fans who hadn't");
                        ex.Add("word of mouth, reviews and live", contacts - (pc + sp), "contacts waiting from last week");
                        ex.Add("campaigns", pc + (extraFollow > 0 ? extraFollow * unheardFans : 0), "public contacts + extra following share");
                        ex.Add("single spill", sp, "singles' listeners looking it up");
                        ex.Add("new public", publicNew, "of " + unheard.ToString("0") + " not reached");
                    }

                    // 3. Committed (the album liking curve) or sampler. Fans feel a change of sound by their tolerance, and the
                    // low-tolerance ones hold the last record against it.
                    double stakes = prevAppeal == null ? 0 : ct.StakesWeight * Math.Max(0, prevAppeal[sc] - a);
                    var groups = felt > 0 || stakes > 0 ? ChangeModel.SplitOf(ct, world.Scene(sc)) : default;
                    double committedFans = fanNew * (felt > 0 || stakes > 0
                        ? ChangeModel.FanLike(x => AlbumAppealModel.Like(t, x), a + rt.FanWarmth, ct, groups, felt, stakes)
                        : AlbumAppealModel.Like(t, a + rt.FanWarmth));
                    double committedPublic = publicNew * AlbumAppealModel.Like(t, a);
                    double samplerFans = fanNew - committedFans, samplerPublic = publicNew - committedPublic;
                    double newCommitted = committedFans + committedPublic;
                    Eras.TookTo(world, s, sc, committedFans); // T91
                    double newSamplers = samplerFans + samplerPublic;
                    double newCore = newCommitted * t.CoreShare * att * att;
                    if (sb != null)
                    {
                        var cb = sb.Add("committed", newCommitted, "whole-record listeners, album liking curve");
                        cb.Add("fans", committedFans, "stakes " + stakes.ToString("0.000"));
                        cb.Add("public", committedPublic);
                        cb.Add("new core", newCore);
                        var smp = sb.Add("samplers", newSamplers, "stop early");
                        smp.Add("fans", samplerFans);
                        smp.Add("public", samplerPublic);
                    }

                    // 4 and 6. Samplers play from the top and stop early; the committed hear every track. Each track heard by a new
                    // listener is one contact for its recording (fans as fans), counted by S2 next Monday.
                    var reach = Continuation(world, parts.TrackAppeal);
                    var cont = sb?.Add("continuation", 0, "share of samplers reaching each track");
                    var handed = sb?.Add("track contacts", 0, "handed to each recording (fans + public), counted by S2 next Monday");
                    for (int i = 0; i < tracks.Count; i++)
                    {
                        double fanHeard = committedFans + samplerFans * reach[i];
                        double publicHeard = committedPublic + samplerPublic * reach[i];
                        cont?.Add("track " + (i + 1), reach[i], "own appeal " + parts.TrackAppeal[i].ToString("0.000"));
                        if (handed != null)
                        {
                            var h = handed.Add("track " + (i + 1), Math.Max(0, fanHeard) + Math.Max(0, publicHeard), tracks[i].SongKey);
                            handed.Value += h.Value;
                        }

                        if (fanHeard <= 0 && publicHeard <= 0) continue;
                        var ra = tracks[i].In(sc);
                        ra.PendingFans += fanHeard;
                        ra.Pending += publicHeard;
                        ra.PendingFromAlbum += Math.Max(0, publicHeard); // T141
                    }

                    // 7. Listens: first plays of the new, whole-record plays of the committed and the core.
                    double plays = newCommitted + newSamplers + aud.Committed * t.PlaysBase * (1 + t.PlaysAttach * att) + aud.Core * t.CorePlays;
                    aud.Committed += newCommitted - newCore;
                    aud.Core += newCore;
                    aud.CommittedEver += newCommitted;
                    aud.Samplers += newSamplers;

                    // 9. Fans: only the newly committed who aren't fans, once each across the catalogue.
                    double logOwn = aud.PublicHeard > 0 ? Math.Log(Math.Max(1e-9, 1 - Math.Min(1, aud.PublicHeard / Wp))) : 0;
                    double newToBand = Math.Exp(logRecs[sc] + Listening.AlbumsMet(rt, albums, sc, F) - logOwn);
                    double fanned = Math.Min(committedPublic, committedPublic * t.FanConv * att * (newToBand + (1 - newToBand) * rt.RepeatConversion));
                    int newFans = (int) Math.Floor(fanned + Rng.For(s.Seed, "album-fans", rel.Id, sc, today.Day).NextDouble());
                    newFans = Math.Max(0, Math.Min(newFans, (int) Math.Floor(W - fans[sc] - ChangeModel.LapsedIn(s, sc))));
                    if (newFans > 0)
                    {
                        var depthRng = Rng.For(s.Seed, "album-fan-depth", rel.Id, sc, today.Day);
                        AddFans(world.Tuning, s, sc, newFans, att, ref depthRng);
                        fans[sc] += newFans;
                    }

                    al.FansWon += newFans;

                    // Lapses over a change of sound, and lapsed fans coming back with a fresh record (not as new fans).
                    if (felt > 0 && fanNew > 0)
                    {
                        double share = ChangeModel.LapseShare(x => Listening.Like(rt, x), a + rt.FanWarmth, ct, groups, felt, stakes);
                        int n = (int) Math.Floor(fanNew * share + Rng.For(s.Seed, "album-lapse", rel.Id, sc, today.Day).NextDouble());
                        n = ChangeModel.Lapse(world, s, sc, n, sustained);
                        if (n > 0)
                        {
                            fans[sc] -= n;
                            lapsedNow[sc] = (lapsedNow.TryGetValue(sc, out var l) ? l : 0) + n;
                        }
                    }

                    int lapsedHere = ChangeModel.LapsedIn(s, sc);
                    if (lapsedHere > 0 && rate > catalogueRate)
                    {
                        double back = lapsedHere * Math.Min(1, (rate - catalogueRate) * ct.LapsedFollow) * AlbumAppealModel.Like(t, a) * ct.ReturnShare;
                        int n = ChangeModel.Return(s, sc, (int) Math.Floor(back + Rng.For(s.Seed, "album-return", rel.Id, sc, today.Day).NextDouble()));
                        if (n > 0)
                        {
                            fans[sc] += n;
                            returnedNow[sc] = (returnedNow.TryGetValue(sc, out var r) ? r : 0) + n;
                        }
                    }

                    aud.FansHeard += fanNew + newFans;
                    aud.PublicHeard += publicNew - newFans;
                    if (sb != null)
                    {
                        var fw = sb.Add("fans won", newFans, "newly committed non-fans, once each across the catalogue");
                        fw.Add("new to the band", newToBand);
                        fw.Add("lapsed", lapsedNow.TryGetValue(sc, out var lx) ? lx : 0, "running total this week");
                        fw.Add("returned", returnedNow.TryGetValue(sc, out var rx) ? rx : 0, "running total this week");
                    }

                    // 5. Drift: the committed slowly, the core very slowly.
                    aud.Committed *= t.RetainLow + (t.RetainHigh - t.RetainLow) * att;
                    aud.Core *= t.CoreRetain;

                    // 8. Word of mouth only from this week's newly committed.
                    double w = (committedPublic + committedFans * FanTiers.Talk(world.Tuning, s, sc)) * t.Wom * att; // T90: devoted fans talk most
                    double carry = Listening.Carry(rt, F, aud.PublicHeard); // 12-16: slower once it is out among strangers
                    w *= carry;
                    if (w > 0) wom[sc] = w;

                    aud.LastListens = (int) Math.Round(plays);
                    aud.LastNewCommitted = newCommitted;
                    aud.LastNewSamplers = newSamplers;
                    listens += aud.LastListens;
                    if (sb != null)
                    {
                        var lb = sb.Add("listens", aud.LastListens, "first plays + whole-record plays");
                        lb.Add("committed now", aud.Committed);
                        lb.Add("core now", aud.Core);
                        lb.Add("word of mouth out", w);
                        lb.Add("how far it carries", carry, "release.womBeyond: slower among strangers");
                    }
                }

                SpreadWordOfMouth(rt, al, wom, scenes);
                foreach (var k in al.Scenes.Where(kv => kv.Value.FansHeard < 0.5 && kv.Value.PublicHeard < 0.5 && kv.Value.Pending < 0.5).Select(kv => kv.Key).ToList())
                    al.Scenes.Remove(k);

                al.WeeklyListens.Add(listens);
                al.TotalListens += listens;
                if (ab != null)
                {
                    ab.Value = listens;
                    ab.Add("listens", listens);
                    ab.Add("fans won", al.FansWon, "so far");
                }

                if (listens > al.PeakListens)
                {
                    al.PeakListens = listens;
                    al.PeakWeek = al.WeeklyListens.Count;
                }

                SurpriseFavourite(world, s, rel, tracks, events);
            }

            foreach (var sc in scenes)
            {
                if (lapsedNow.TryGetValue(sc, out var l)) events.Add(new ListeningEvent { Kind = ListeningEventKind.FansLapsed, SceneId = sc, Listens = l });
                if (returnedNow.TryGetValue(sc, out var r)) events.Add(new ListeningEvent { Kind = ListeningEventKind.FansReturned, SceneId = sc, Listens = r });
            }

            return events;
        }

        /// <summary>
        /// Share of samplers who reach each track: all hear the opener; how many carry on past it is set strongly by the
        /// opener's appeal (album.openerHold), then each later track keeps a share by its own (album.trackHold).
        /// </summary>
        internal static double[] Continuation(World world, IReadOnlyList<double> trackAppeal)
        {
            var t = world.Tuning.Album;
            var rt = world.Tuning.Release;
            var reach = new double[trackAppeal.Count];
            if (reach.Length == 0) return reach;
            reach[0] = 1;
            for (int i = 1; i < reach.Length; i++)
            {
                var hold = i == 1 ? t.OpenerHold : t.TrackHold;
                double like = Listening.Like(rt, trackAppeal[i - 1]);
                reach[i] = reach[i - 1] * Math.Max(0, Math.Min(1, hold.Min + (hold.Max - hold.Min) * like));
            }

            return reach;
        }

        /// <summary>
        /// A single's listeners look up the album it's on: a share of its newly engaged, and on release week of everyone engaged with it.
        /// T141: only those who found the song some other way; people who came to it from an EP or album already know the record.
        /// </summary>
        private static Dictionary<string, double> SingleSpill(World world, CareerState s, List<Recording> tracks, List<string> scenes, bool firstWeek)
        {
            var t = world.Tuning.Album;
            var rt = world.Tuning.Release;
            var res = new Dictionary<string, double>();
            foreach (var rec in tracks)
            {
                bool single = rec.AppearsOn.Any(id => s.Releases.Any(x => x.Id == id && x.Kind == ReleaseKind.Single && x.Date <= s.Today));
                if (!single) continue;
                foreach (var kv in rec.Scenes)
                {
                    if (!scenes.Contains(kv.Key)) continue;
                    double newlyEngaged = Math.Max(0, kv.Value.LastNewListeners - kv.Value.LastNewFromAlbum) * Listening.Like(rt, Listening.Appeal(world, s, rec, kv.Key));
                    double v = t.SingleSpill * (newlyEngaged + (firstWeek ? kv.Value.Engaged + kv.Value.Core : 0));
                    if (v > 0) res[kv.Key] = (res.TryGetValue(kv.Key, out var x) ? x : 0) + v;
                }
            }

            return res;
        }

        /// <summary>Album campaigns: reach for the record, split like a single's campaign (following, compatible scenes by album appeal, general).</summary>
        private static Dictionary<(string, string), double> Campaigns(World world, CareerState s, Release rel, Dictionary<string, AlbumAppealParts> appeal,
            Dictionary<string, double> fans, double totalFans)
        {
            var rt = world.Tuning.Release;
            var t = world.Tuning.Album;
            var outp = new Dictionary<(string, string), double>();
            foreach (var p in s.Promotions.Where(p => p.ReleaseId == rel.Id && p.Start <= s.Today))
            {
                int week = (s.Today.Day - p.Start.Day) / 7;
                if (week >= rt.PromotionWeeks) continue;
                double reach = (p.Kind == PromotionKind.CampaignBig ? t.CampaignBigReach : t.CampaignSmallReach) * Math.Pow(rt.CampaignDecay, week);
                if (reach < 1) continue;
                double follow = rt.CampaignFollowing, compatible = rt.CampaignCompatible;
                double general = Math.Max(0, 1 - follow - compatible);
                if (totalFans <= 0) { general += follow; follow = 0; }

                var compatW = world.Scenes.ToDictionary(x => x.Id, x => Math.Max(0, appeal[x.Id].Total - t.LikeMid + 0.15) * Listening.WorldSize(rt, x.Id));
                double compatSum = compatW.Values.Sum();
                if (compatSum <= 0) { general += compatible; compatible = 0; }
                double worldSum = world.Scenes.Sum(x => Listening.WorldSize(rt, x.Id));
                foreach (var sc in world.Scenes.Select(x => x.Id))
                {
                    if (follow > 0) Add(outp, ("follow", sc), reach * follow * fans[sc] / totalFans);
                    double pub = reach * general * Listening.WorldSize(rt, sc) / worldSum;
                    if (compatible > 0) pub += reach * compatible * compatW[sc] / compatSum;
                    Add(outp, ("public", sc), pub);
                }
            }

            return outp;
        }

        /// <summary>The album track clearly ahead of every single from the album (album.surpriseMargin x the best) in its first album.surpriseWeeks (once per album).</summary>
        private static void SurpriseFavourite(World world, CareerState s, Release rel, List<Recording> tracks, List<ListeningEvent> events)
        {
            var al = rel.Album;
            if (al.SurpriseFavourite.HasValue) return;
            // T49: found in the record's first months, not when the singles have faded years on.
            if (al.WeeklyListens.Count > world.Tuning.Album.SurpriseWeeks) return;
            bool IsSingle(Recording r) => r.AppearsOn.Any(id => s.Releases.Any(x => x.Id == id && x.Kind == ReleaseKind.Single && x.Date <= s.Today));
            double Engaged(Recording r) => r.Scenes.Values.Sum(a => a.Engaged + a.Core);
            var singles = tracks.Where(IsSingle).ToList();
            if (singles.Count == 0) return;
            double best = singles.Max(Engaged);
            var top = tracks.Where(r => !IsSingle(r)).OrderByDescending(Engaged).ThenBy(r => r.Id).FirstOrDefault();
            if (top == null) return;
            double e = Engaged(top);
            if (e < world.Tuning.Album.SurpriseMinEngaged || e <= best * Math.Max(1, world.Tuning.Album.SurpriseMargin)) return;
            al.SurpriseFavourite = top.Id;
            al.SurpriseOn = s.Today;
            events.Add(new ListeningEvent { Kind = ListeningEventKind.SurpriseFavourite, ReleaseId = rel.Id, RecordingId = top.Id });
        }

        private static void SpreadWordOfMouth(ReleaseTuning t, AlbumListening al, Dictionary<string, double> wom, List<string> scenes)
        {
            foreach (var kv in wom)
            {
                al.In(kv.Key).Pending += kv.Value * (1 - t.WomSpill);
                var others = scenes.Where(x => x != kv.Key).ToList();
                double sum = others.Sum(x => Listening.WorldSize(t, x));
                if (sum <= 0) continue;
                foreach (var o in others) al.In(o).Pending += kv.Value * t.WomSpill * Listening.WorldSize(t, o) / sum;
            }
        }

        /// <summary>
        /// Album fans: London share as in S2. FANS T88: how deep they start depends on this audience's attachment to the
        /// record (instantDevoted x attachment², instantEstablished x attachment, the rest casual).
        /// </summary>
        private static void AddFans(Tuning t, CareerState s, string sceneId, int n, double attachment, ref Rng rng)
        {
            // Seeded rounding: a few new fans a week would otherwise always round their deeper share down to nobody.
            int Part(int of, double share, ref Rng r) => Math.Min(of, (int) Math.Floor(of * share + r.NextDouble()));
            var f = s.FansIn(sceneId);
            double a = Math.Max(0, Math.Min(1, attachment));
            double devShare = Math.Min(1, t.Album.InstantDevoted * a * a), estShare = Math.Min(1 - devShare, t.Album.InstantEstablished * a);
            int london = (int) Math.Round(n * t.Release.LondonShare);
            int elsewhere = n - london;
            int devotedLondon = Part(london, devShare, ref rng), establishedLondon = Part(london - devotedLondon, estShare / Math.Max(1e-9, 1 - devShare), ref rng);
            int devotedElsewhere = Part(elsewhere, devShare, ref rng), establishedElsewhere = Part(elsewhere - devotedElsewhere, estShare / Math.Max(1e-9, 1 - devShare), ref rng);
            f.Devoted += devotedLondon;
            f.Established += establishedLondon;
            f.Casual += london - devotedLondon - establishedLondon;
            f.ElsewhereDevoted += devotedElsewhere;
            f.ElsewhereEstablished += establishedElsewhere;
            f.ElsewhereCasual += elsewhere - devotedElsewhere - establishedElsewhere;
            Eras.Discovered(s, sceneId, n); // T91
        }

        private static void Add<TK>(Dictionary<TK, double> d, TK k, double v) => d[k] = (d.TryGetValue(k, out var x) ? x : 0) + v;
    }
}
