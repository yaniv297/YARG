using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    public enum ListeningEventKind
    {
        Released,
        Spark,
        RadioAdded,
        RadioDropped,
        NewPeak,
        /// <summary>An EP's or album's first week (S3). ReleaseId is set; RecordingId is 0.</summary>
        AlbumReleased,
        /// <summary>An album track ended up with more engaged listeners than the album's singles (once per album).</summary>
        SurpriseFavourite,
        /// <summary>A publication reviewed a record (ReleaseId, PublicationId).</summary>
        Reviewed,
        /// <summary>A publication started championing the band.</summary>
        Championed,
        /// <summary>A publication that championed the band went off it.</summary>
        Soured,
        /// <summary>A new era was recognised (T45). ReleaseId = its first release.</summary>
        EraRecognised,
        /// <summary>A retrospective checkpoint found a story (T44): ReleaseId, PublicationId (who writes it).</summary>
        Reassessed,
        /// <summary>Fans in a scene drifted away over a new sound this week (T46). SceneId, Listens = how many.</summary>
        FansLapsed,
        /// <summary>Lapsed fans in a scene came back with a later release (T46). SceneId, Listens = how many.</summary>
        FansReturned,
        /// <summary>
        /// An advance single caught on before its record is out (T47): RecordingId (its A-side), ReleaseId (the record, once
        /// finalised). Once per single, when its popularity first reaches album.words.advancePopularity.
        /// </summary>
        AdvanceSingleCaughtOn,
        /// <summary>An EP or album first rose past a set point of weekly listens (T47): ReleaseId, Listens = the set point.</summary>
        AlbumListenersRose,
        /// <summary>An EP or album settled below the highest set point it reached (T47): ReleaseId, Listens = the set point.</summary>
        AlbumListenersFell,
        /// <summary>
        /// T176: a recording is hot in two or more channels at once (playlists, radio, press, live): something is happening.
        /// Once a year at most per recording.
        /// </summary>
        CatchingOn,
    }

    /// <summary>Something that happened to a recording this week (words and inbox read these).</summary>
    public sealed class ListeningEvent
    {
        public ListeningEventKind Kind;
        public int RecordingId;
        public string SceneId;
        public int Listens;
        /// <summary>S3: the EP or album it is about.</summary>
        public int? ReleaseId;
        /// <summary>S3: the publication, for reviews and champions.</summary>
        public string PublicationId;
        /// <summary>S4: the event that told this spark's story (then the S2 spark words aren't posted). Null with events off.</summary>
        public int? EventId;
    }

    /// <summary>
    /// S4: asks the event engine for a spark's story before its contacts are added (specs/S4-events.md "Sparks get stories").
    /// Returns true when the story holds the contacts until the player answers. The spark itself (recording, scene, size, week) is
    /// already decided and never changes.
    /// </summary>
    public delegate bool SparkTeller(Recording rec, string sceneId, double contacts, double quantile, ListeningEvent ev);

    /// <summary>
    /// The Monday tick for releases (specs/S2-singles.md "The weekly listening model"). People, not listens:
    /// only people who haven't heard a recording yet count as exposure or can become fans, so repeat listens never
    /// feed word of mouth or conversion. Runs on a state the caller already owns (inside Continue).
    /// </summary>
    public static class Listening
    {
        /// <summary>
        /// Tools only (GigSim, one career at a time): when set, each recording-scene-week's new fans are reported split by
        /// where their contacts came from ("promotion", "radio", "spark", "word of mouth"). Null in the game.
        /// </summary>
        public static Action<string, double> FanSources;
        [ThreadStatic] private static Dictionary<(int, string), double> _sparkPending;
        [ThreadStatic] private static (double promo, double radio, double spark, double wom) _diag;

        /// <param name="sparks">S4: the spark story hook (null with events off: every spark is delivered, as in S2).</param>
        public static List<ListeningEvent> Week(World world, CareerState s, SparkTeller sparks = null)
        {
            var t = world.Tuning.Release;
            var events = new List<ListeningEvent>();
            var today = s.Today;
            var outNow = s.Recordings.Where(r => r.IsOut(today)).ToList();
            if (outNow.Count == 0) return events;

            foreach (var rel in s.Releases.Where(r => r.Date <= today && !r.Reported))
            {
                rel.Reported = true;
                // An EP or album's first week is the album model's event (AlbumWeek).
                if (rel.Kind == ReleaseKind.Single) events.Add(new ListeningEvent { Kind = ListeningEventKind.Released, RecordingId = rel.ASide });
            }

            foreach (var r in outNow) Heat.Fade(r, t.HeatDecay); // T176

            var scenes = world.Scenes.Select(x => x.Id).ToList();
            var fans = scenes.ToDictionary(x => x, x => s.Fans.TryGetValue(x, out var f) ? (double) f.Everywhere : 0);
            double totalFans = fans.Values.Sum();

            // Who in each scene has already met the band through another of its records (and didn't become a fan):
            // per recording, the chance a new listener is new to the band, treating the records' audiences as independent.
            // EPs and albums count too (S3): their listeners met the band as well.
            var albums = OutAlbums(s);
            var metBand = scenes.ToDictionary(x => x, x =>
            {
                double wp = Math.Max(1, WorldSize(t, x) - fans[x]);
                return outNow.ToDictionary(r => r.Id, r => r.Scenes.TryGetValue(x, out var au) ? Math.Log(Math.Max(1e-9, 1 - Math.Min(1, au.PublicAware / wp))) : 0.0);
            });
            var logNew = metBand.ToDictionary(kv => kv.Key, kv => kv.Value.Values.Sum() + AlbumsMet(t, albums, kv.Key, fans[kv.Key]));

            var attention = FollowRates(world, s, outNow, albums);
            var followRate = attention.Recordings;
            double catalogue = attention.Catalogue;

            // Radio first: this week's playlists decide airplay contacts.
            var radio = Radio(world, s, outNow, events);

            // S3 fans and change: a release far from what the band is known for is felt as change by its fans.
            var ct = world.Tuning.Album.Change;
            bool known = s.Identity != null && s.Identity.Public.Count > 0;
            bool sustained = known && IdentityModel.SustainedChange(world, s);
            var lapsedNow = new Dictionary<string, int>();
            var returnedNow = new Dictionary<string, int>();

            foreach (var rec in outNow)
            {
                var promo = PromotionContacts(world, s, rec, fans, totalFans);
                Spark(world, s, rec, fans, events, outNow.Count, sparks);
                double felt = known ? ChangeModel.FeltFor(world, s, rec) : 0;

                int listens = 0;
                double newEngagedAll = 0;
                var wom = new Dictionary<string, double>();
                foreach (var sc in scenes)
                {
                    double W = WorldSize(t, sc);
                    double F = fans[sc];
                    var aud = rec.In(sc);
                    double appeal = Appeal(world, s, rec, sc);
                    double att = Attach(t, appeal);

                    // The band's own fans (and those who heard it on an EP or album last week, S3).
                    double unheardFans = Math.Max(0, F - aud.FansHeard);
                    double extraFollow = promo.TryGetValue(("follow", sc), out var cf) && F > 0 ? 1 - Math.Exp(-cf / F) : 0;
                    bool current = followRate.TryGetValue(rec.Id, out var fr);
                    // T90: a scene's fans hear new releases and dig into older ones by their mix of tiers.
                    double rate = Math.Min(1, (current ? fr : catalogue) * FanTiers.Follow(world.Tuning, s, sc, deep: !current));
                    double fromRecord = aud.PendingFans > 0 && F > 0 ? Math.Exp(-aud.PendingFans / F) : 1;
                    aud.PendingFans = 0;
                    double fansFromAlbum = unheardFans * (1 - fromRecord); // T141: unheard fans an EP or album reached
                    double notFollowing = (1 - rate) * (1 - extraFollow) * fromRecord;
                    // T78: fans who already know and like it from gigs are likelier to hear it early (reach, not liking).
                    aud.LiveFans ??= LiveFamiliar(s, rec, sc);
                    double liveUnheard = Math.Min(unheardFans, Math.Max(0, aud.LiveFans.Value));
                    double liveNew = liveUnheard * (1 - notFollowing * (1 - t.LiveFamiliarFollow));
                    double fanNew = liveNew + (unheardFans - liveUnheard) * (1 - notFollowing);
                    aud.LiveFans = liveUnheard - liveNew;

                    // Everyone else: contacts reach unique new people, saturating on the scene's size.
                    double Wp = Math.Max(1, W - F);
                    double contacts = aud.Pending
                                      + (promo.TryGetValue(("public", sc), out var pc) ? pc : 0)
                                      + (radio.TryGetValue((rec.Id, sc), out var rc) ? rc : 0);
                    if (FanSources != null)
                    {
                        _sparkPending ??= new Dictionary<(int, string), double>();
                        double sp = _sparkPending.TryGetValue((rec.Id, sc), out var spv) ? Math.Min(spv, aud.Pending) : 0;
                        _sparkPending.Remove((rec.Id, sc));
                        _diag = (pc, rc, sp, aud.Pending - sp);
                    }
                    // T174: how many of these people live in the home country: a domestic push's, the home stations', and word
                    // of mouth by how much of the band's following is at home.
                    double homeContacts = (promo.TryGetValue(("home", sc), out var hc) ? hc : 0) + rc * t.RadioHome + aud.Pending * t.WomHome * HomeFans(s, sc);
                    double home = contacts > 0 ? Math.Min(1, homeContacts / contacts) : 0;
                    double albumContacts = Math.Min(aud.PendingFromAlbum, contacts);
                    aud.Pending = 0;
                    aud.PendingFromAlbum = 0;
                    double unheard = Math.Max(0, Wp - aud.PublicAware);
                    double publicNew = unheard * (1 - Math.Exp(-contacts / Wp));
                    double publicFromAlbum = unheard * (1 - Math.Exp(-albumContacts / Wp)); // T141: reached by an EP or album (perhaps by other contacts too)

                    var groups = felt > 0 ? ChangeModel.SplitOf(ct, world.Scene(sc)) : default;
                    double likeFans = felt > 0 ? ChangeModel.FanLike(x => Like(t, x), appeal + t.FanWarmth, ct, groups, felt, 0) : Like(t, appeal + t.FanWarmth);
                    double likePublic = Like(t, appeal);
                    double engagedFans = fanNew * likeFans;
                    double engagedPublic = publicNew * likePublic;
                    double newEngaged = engagedFans + engagedPublic;
                    double newCore = newEngaged * t.CoreShare * att * att;

                    // Listening this week: first listens of new people + returning listens.
                    double plays = fanNew + publicNew
                                   + aud.Engaged * t.PlaysBase * (1 + t.PlaysAttach * att)
                                   + aud.Core * t.CorePlays;
                    aud.Engaged += newEngaged - newCore;
                    aud.Core += newCore;

                    // New fans: only people hearing it for the first time, once each.
                    // Someone who heard the band's other records and didn't become a fan converts less readily now.
                    double newToBand = Math.Exp(logNew[sc] - metBand[sc][rec.Id]);
                    double fanned = Math.Min(engagedPublic, engagedPublic * t.FanConv * att * (newToBand + (1 - newToBand) * t.RepeatConversion));
                    int newFans = (int) Math.Floor(fanned + Frac(s, rec, sc, "fans"));
                    // Fans are people of the scene, counted once across the whole catalogue: never more than the scene holds.
                    // Lapsed fans (S3) are people of the scene too: they come back as returning fans, never convert again.
                    newFans = Math.Max(0, Math.Min(newFans, (int) Math.Floor(W - fans[sc] - ChangeModel.LapsedIn(s, sc))));
                    if (newFans > 0)
                    {
                        AddFans(t, s, sc, newFans, home);
                        fans[sc] += newFans; // later recordings this week see them as fans, not as people to convert
                    }
                    rec.FansWon += newFans;
                    if (FanSources != null && newFans > 0)
                    {
                        double all = _diag.promo + _diag.radio + _diag.spark + _diag.wom;
                        if (all > 0)
                        {
                            FanSources("promotion", newFans * _diag.promo / all);
                            FanSources("radio", newFans * _diag.radio / all);
                            FanSources("spark", newFans * _diag.spark / all);
                            FanSources("word of mouth", newFans * _diag.wom / all);
                        }
                    }

                    // Low-tolerance fans who didn't take to a change can lapse; lapsed fans can come back with a fresh
                    // release (as returning fans, never as new ones).
                    if (felt > 0 && fanNew > 0)
                    {
                        double share = ChangeModel.LapseShare(x => Like(t, x), appeal + t.FanWarmth, ct, groups, felt, 0);
                        int lapsed = ChangeModel.Lapse(world, s, sc, (int) Math.Floor(fanNew * share + Frac(s, rec, sc, "lapse")), sustained);
                        if (lapsed > 0)
                        {
                            fans[sc] -= lapsed;
                            lapsedNow[sc] = (lapsedNow.TryGetValue(sc, out var l) ? l : 0) + lapsed;
                        }
                    }

                    int lapsedHere = ChangeModel.LapsedIn(s, sc);
                    if (lapsedHere > 0 && rate > catalogue)
                    {
                        double back = lapsedHere * Math.Min(1, (rate - catalogue) * ct.LapsedFollow) * likePublic * ct.ReturnShare;
                        int returned = ChangeModel.Return(s, sc, (int) Math.Floor(back + Frac(s, rec, sc, "return")));
                        if (returned > 0)
                        {
                            fans[sc] += returned;
                            returnedNow[sc] = (returnedNow.TryGetValue(sc, out var r) ? r : 0) + returned;
                        }
                    }

                    Eras.TookTo(world, s, sc, engagedFans); // T91: fans who took to it attach to the current era
                    aud.FansHeard += fanNew + newFans;
                    aud.PublicAware += publicNew - newFans;
                    ReputationFromListening(world, s, rec, sc, fanNew, appeal + t.FanWarmth, F);

                    // Drift: people move on, slower the more they care.
                    aud.Engaged *= t.RetainLow + (t.RetainHigh - t.RetainLow) * att;
                    aud.Core *= t.CoreRetain;

                    // Word of mouth for next week comes only from this week's newly engaged.
                    // T90: fans who took to it talk by tier (devoted most); the public as before.
                    // T142: people who came to it through an EP or album talked once, about that record (AlbumWeek), not again here.
                    double ownPublic = Math.Max(0, publicNew - publicFromAlbum) * likePublic;
                    double ownFans = fanNew > 0 ? Math.Max(0, Math.Min(1, (fanNew - fansFromAlbum) / fanNew)) : 0;
                    double w = (ownPublic + engagedFans * ownFans * FanTiers.Talk(world.Tuning, s, sc)) * t.Wom * att + liveNew * ownFans * likeFans * t.Wom * t.LiveFamiliarWom;
                    w *= Heat.Lifted(t, rec, Carry(t, F, aud.PublicAware)); // 12-16: slower once it is out among strangers; T176: unless it is hot elsewhere
                    if (w > 0) wom[sc] = w;
                    newEngagedAll += newEngaged;

                    aud.LastListens = (int) Math.Round(plays);
                    aud.LastNewListeners = (int) Math.Round(fanNew + publicNew);
                    aud.LastNewFromAlbum = Math.Min(fanNew + publicNew, fansFromAlbum + publicFromAlbum);
                    listens += aud.LastListens;
                }

                SpreadWordOfMouth(world, s, rec, wom, scenes);
                Clean(rec);
                CatchingOn(t, s, rec, events);

                rec.WeeklyListens.Add(listens);
                rec.TotalListens += listens;
                if (listens > rec.PeakListens)
                {
                    // A second wave beating the old peak clearly is a moment for the chart, never a message.
                    if (rec.PeakListens >= t.NewPeakMinListens && listens >= rec.PeakListens * t.NewPeakMargin
                                                               && rec.WeeklyListens.Count - rec.PeakWeek >= t.NewPeakGapWeeks)
                    {
                        rec.Moments.Add(new RecordingMoment { Week = rec.WeeklyListens.Count, Date = today, Kind = RecordingMomentKind.NewPeak });
                        events.Add(new ListeningEvent { Kind = ListeningEventKind.NewPeak, RecordingId = rec.Id, Listens = listens });
                    }

                    rec.PeakListens = listens;
                    rec.PeakWeek = rec.WeeklyListens.Count;
                }

                rec.Popularity = Popularity(world, s, rec);
                rec.PeakPopularity = Math.Max(rec.PeakPopularity, rec.Popularity);
            }

            foreach (var sc in scenes)
            {
                if (lapsedNow.TryGetValue(sc, out var l)) events.Add(new ListeningEvent { Kind = ListeningEventKind.FansLapsed, SceneId = sc, Listens = l });
                if (returnedNow.TryGetValue(sc, out var r)) events.Add(new ListeningEvent { Kind = ListeningEventKind.FansReturned, SceneId = sc, Listens = r });
            }

            return events;
        }

        // ---- attention (shared with the album model) ----

        internal sealed class Attention
        {
            /// <summary>recording id -> weekly share of the fans not yet reached who hear it.</summary>
            public Dictionary<int, double> Recordings = new Dictionary<int, double>();
            /// <summary>EP or album release id -> the same for the record as a whole.</summary>
            public Dictionary<int, double> Albums = new Dictionary<int, double>();
            public double Catalogue;
        }

        /// <summary>EPs and albums that are out, oldest first.</summary>
        internal static List<Release> OutAlbums(CareerState s) =>
            s.Releases.Where(r => r.Kind != ReleaseKind.Single && r.Album != null && r.Date <= s.Today).OrderBy(r => r.Date.Day).ThenBy(r => r.Id).ToList();

        /// <summary>A recording that first came out on an EP or album: fans meet it through the record (AlbumWeek), not on its own.</summary>
        internal static bool FirstOnARecord(CareerState s, Recording r)
        {
            if (!r.FirstReleaseId.HasValue) return false;
            var first = s.Releases.FirstOrDefault(x => x.Id == r.FirstReleaseId.Value);
            return first != null && first.Kind != ReleaseKind.Single;
        }

        /// <summary>A later single (S3) of a recording that first came out on an EP or album: the single out by today, or null.</summary>
        internal static Release LaterSingle(CareerState s, Recording r) =>
            s.Releases.Where(x => x.Kind == ReleaseKind.Single && x.Date <= s.Today && (x.ASide == r.Id || x.BSide == r.Id)).OrderBy(x => x.Date.Day).LastOrDefault();

        /// <summary>
        /// The soft attention share: fans hear a new A-side quickly while it is fresh (its pull fades with age), and
        /// releases close together split that attention, so a fan skips some of them. Older releases keep a small
        /// catalogue rate (new fans exploring, old ones coming back). An EP or album is one release here, a bigger event
        /// than a single (album.followWeight); its own tracks are heard through it.
        /// </summary>
        internal static Attention FollowRates(World world, CareerState s, List<Recording> outNow, List<Release> albums)
        {
            var t = world.Tuning.Release;
            var at = world.Tuning.Album;
            var today = s.Today;
            var res = new Attention();
            var followRate = res.Recordings;
            // A track first out on a record that later went out as a single (S3) is a fresh release again from the single's date.
            var later = outNow.Where(r => FirstOnARecord(s, r)).Select(r => (r, single: LaterSingle(s, r))).Where(x => x.single != null)
                .ToDictionary(x => x.r.Id, x => x.single);
            var aSides = outNow.Where(r => !r.BSide && (!FirstOnARecord(s, r) || (later.TryGetValue(r.Id, out var ls) && ls.ASide == r.Id))).ToList();
            var fresh = aSides.ToDictionary(r => r.Id, r => Math.Exp(-(today.Day - (later.TryGetValue(r.Id, out var ls) ? ls.Date : r.ReleasedOn.Value).Day) / 7.0
                                                                     / Math.Max(0.1, t.AttentionWeeks)));
            var albumFresh = albums.ToDictionary(r => r.Id, r => Math.Exp(-(today.Day - r.Date.Day) / 7.0 / Math.Max(0.1, t.AttentionWeeks)));
            double freshSum = fresh.Values.Sum() + albumFresh.Values.Sum();
            // A fan's time for the back catalogue is shared too: past CatalogueSplit releases, each older one gets less of it.
            double catalogue = t.FollowCatalogue * Math.Min(1, t.CatalogueSplit / Math.Max(1.0, aSides.Count + albums.Count));
            res.Catalogue = catalogue;
            foreach (var r in aSides) followRate[r.Id] = Math.Max(catalogue, t.FollowNewest * fresh[r.Id] * fresh[r.Id] / Math.Pow(Math.Max(1, freshSum), t.AttentionSplit));
            foreach (var b in outNow.Where(r => r.BSide))
            {
                var rel = s.Releases.FirstOrDefault(x => x.BSide == b.Id);
                double aRate = rel != null && followRate.TryGetValue(rel.ASide, out var ar) ? ar : catalogue;
                followRate[b.Id] = Math.Max(catalogue * t.BSideCatalogue, aRate * t.BSideFollow);
            }

            foreach (var r in outNow.Where(r => !r.BSide && FirstOnARecord(s, r)))
            {
                if (!later.TryGetValue(r.Id, out var single)) followRate[r.Id] = 0;
                else if (single.BSide == r.Id)
                    followRate[r.Id] = (followRate.TryGetValue(single.ASide, out var ar) ? ar : catalogue) * t.BSideFollow;
            }
            foreach (var a in albums)
            {
                double f = albumFresh[a.Id];
                res.Albums[a.Id] = Math.Max(catalogue * at.CatalogueWeight,
                    Math.Min(1, t.FollowNewest * at.FollowWeight) * f * f / Math.Pow(Math.Max(1, freshSum), t.AttentionSplit));
            }

            // S4 firstWeekReach: an event's factor on a release's first week of following (null on every release with events off).
            foreach (var rel in s.Releases)
            {
                if (!rel.FirstWeekReach.HasValue || rel.Date > today || today.Day - rel.Date.Day >= 7) continue;
                double reach = rel.FirstWeekReach.Value;
                if (rel.Kind == ReleaseKind.Single)
                {
                    if (followRate.TryGetValue(rel.ASide, out var r)) followRate[rel.ASide] = Math.Min(1, r * reach);
                }
                else if (res.Albums.TryGetValue(rel.Id, out var r)) res.Albums[rel.Id] = Math.Min(1, r * reach);
            }

            return res;
        }

        /// <summary>Log-share of a scene's public that hasn't met the band through any of its EPs or albums (independence, as for recordings).</summary>
        internal static double AlbumsMet(ReleaseTuning t, List<Release> albums, string sceneId, double fans)
        {
            double sum = 0;
            double wp = Math.Max(1, WorldSize(t, sceneId) - fans);
            foreach (var a in albums)
                if (a.Album.Scenes.TryGetValue(sceneId, out var au)) sum += Math.Log(Math.Max(1e-9, 1 - Math.Min(1, au.PublicHeard / wp)));
            return sum;
        }

        // ---- appeal ----

        /// <summary>How strongly a scene's listeners respond to this recording, in appeal points (reaction scale).</summary>
        public static double Appeal(World world, CareerState s, Recording rec, string sceneId)
        {
            var t = world.Tuning;
            var scene = world.Scenes.First(x => x.Id == sceneId);
            var profile = s.Repertoire.TryGetValue(rec.SongKey, out var e) ? world.Songs.Profile(e.Song) : world.Songs.Profile(rec.SongKey);
            double fit = Fit.Of(profile, scene);
            double fitTerm = t.Reception.WFit * Reception.Saturate(fit, t.Release.FitKnee);
            double res = t.Release.ResonanceSpread * Resonance.Recorded(s.Seed, rec.SongKey, t.Reception.Resonance, t.Release.ResonanceCorrelation);
            double noise = Rng.For(s.Seed, "appeal", rec.Id, sceneId).Signed(t.Release.AppealNoise);
            return fitTerm + res + rec.Quality + noise;
        }

        public static double Like(ReleaseTuning t, double appeal) => 1 / (1 + Math.Exp(-(appeal - t.LikeMid) / t.LikeWidth));

        public static double Attach(ReleaseTuning t, double appeal) =>
            Math.Max(0, Math.Min(1, t.AttachBase + t.AttachSlope * (appeal - t.LikeMid)));

        public static double WorldSize(ReleaseTuning t, string sceneId) =>
            t.WorldSize != null && t.WorldSize.TryGetValue(sceneId, out var n) ? n : t.DefaultWorldSize;

        // ---- promotion ----

        private static Dictionary<(string, string), double> PromotionContacts(World world, CareerState s, Recording rec, Dictionary<string, double> fans, double totalFans)
        {
            var t = world.Tuning.Release;
            var outp = new Dictionary<(string, string), double>();
            foreach (var p in s.Promotions.Where(p => p.RecordingId == rec.Id && !p.ReleaseId.HasValue && p.Kind != PromotionKind.RadioPitch && p.Kind != PromotionKind.Radio && p.Start <= s.Today))
            {
                int week = (s.Today.Day - p.Start.Day) / 7;
                if (Channels.Over(t, p, week)) continue;
                double reach, follow, compatible;
                bool abroad = p.Kind == PromotionKind.Video || Channels.Abroad(p); // T174: a video is seen anywhere
                switch (p.Kind)
                {
                    case PromotionKind.CampaignSmall: reach = t.CampaignSmallReach * Math.Pow(t.CampaignDecay, week); follow = t.CampaignFollowing; compatible = t.CampaignCompatible; break;
                    case PromotionKind.CampaignBig: reach = t.CampaignBigReach * Math.Pow(t.CampaignDecay, week); follow = t.CampaignFollowing; compatible = t.CampaignCompatible; break;
                    case PromotionKind.Local:
                    case PromotionKind.Press:
                    case PromotionKind.National: // T131
                        reach = Channels.WeekOne(world.Tuning.Money, p.Kind, Channels.Weekly(p), Channels.Recent(world.Tuning.Money, s, p) + Channels.Own(p, week), Channels.Abroad(p))
                                * Math.Pow(t.CampaignDecay, Channels.Faded(p, week));
                        follow = Channels.Split(world.Tuning.Money, p.Kind)[0];
                        compatible = Channels.Split(world.Tuning.Money, p.Kind)[1];
                        break;
                    default: reach = t.VideoReach * Math.Pow(p.Cost / (double) t.VideoCost, world.Tuning.Money.ChannelPower) * Math.Pow(t.VideoDecay, week); follow = 0.1; compatible = t.VideoCompatible; break;
                }

                if (reach < 1) continue;
                double general = Math.Max(0, 1 - follow - compatible);
                if (totalFans <= 0) { general += follow; follow = 0; }

                var compatW = world.Scenes.ToDictionary(x => x.Id, x => Math.Max(0, Appeal(world, s, rec, x.Id) - t.LikeMid + 0.15) * WorldSize(t, x.Id));
                double compatSum = compatW.Values.Sum();
                if (compatSum <= 0) { general += compatible; compatible = 0; }
                double worldSum = world.Scenes.Sum(x => WorldSize(t, x.Id));

                foreach (var sc in world.Scenes.Select(x => x.Id))
                {
                    if (follow > 0) Add(outp, ("follow", sc), reach * follow * fans[sc] / totalFans);
                    double pub = reach * general * WorldSize(t, sc) / worldSum;
                    if (compatible > 0) pub += reach * compatible * compatW[sc] / compatSum;
                    Add(outp, ("public", sc), pub);
                    if (!abroad) Add(outp, ("home", sc), pub); // T174: reached at home
                }
            }

            return outp;
        }

        private static void Add<TK>(Dictionary<TK, double> d, TK k, double v) => d[k] = (d.TryGetValue(k, out var x) ? x : 0) + v;

        // ---- radio ----

        private static Dictionary<(int, string), double> Radio(World world, CareerState s, List<Recording> outNow, List<ListeningEvent> events)
        {
            var t = world.Tuning.Release;
            var contacts = new Dictionary<(int, string), double>();
            double bandFans = s.Fans.Values.Sum(f => (double) f.Everywhere);
            double known = t.RadioUnknownFloor + (1 - t.RadioUnknownFloor) * bandFans / (bandFans + t.RadioKnownHalf);
            foreach (var sc in world.Scenes.Select(x => x.Id))
            {
                double W = WorldSize(t, sc);
                foreach (var rec in outNow)
                {
                    var on = s.Airplay.FirstOrDefault(a => a.OnAir && a.SceneId == sc && a.RecordingId == rec.Id);
                    var rng = Rng.For(s.Seed, "radio", sc, rec.Id, s.Today.Day);
                    if (on != null)
                    {
                        on.Weeks++;
                        int recent = rec.In(sc).LastListens;
                        double drop = t.RadioDropBase + t.RadioDropPerWeek * on.Weeks;
                        if (rec.Scenes.TryGetValue(sc, out var aud) && aud.LastNewListeners < aud.LastListens * 0.1) drop *= 1.5;
                        if (rng.Chance(drop))
                        {
                            on.DroppedOn = s.Today;
                            events.Add(new ListeningEvent { Kind = ListeningEventKind.RadioDropped, RecordingId = rec.Id, SceneId = sc, Listens = recent });
                            AddMoment(rec, s.Today, RecordingMomentKind.RadioDropped, sc);
                        }
                        else contacts[(rec.Id, sc)] = W * t.RadioReach * Math.Pow(t.RadioDecay, on.Weeks - 1);
                        continue;
                    }

                    if (s.Airplay.Any(a => a.SceneId == sc && a.RecordingId == rec.Id)) continue; // a station never comes back to a song in S2
                    double plugging = Channels.Plugging(world, s, rec.Id); // T131: a pitch, or a plugger with a budget
                    bool pitched = plugging > 0;
                    int listensHere = rec.Scenes.TryGetValue(sc, out var a2) ? a2.LastListens : 0;
                    if (!pitched && listensHere < t.RadioUnpitchedMinListens) continue;
                    double appeal = Appeal(world, s, rec, sc);
                    double momentum = 1 + Math.Min(2, listensHere / 2000.0);
                    double p = t.RadioAddPitched * (pitched ? plugging : t.RadioUnpitchedFactor) * Math.Exp((appeal - t.LikeMid) / t.RadioAppealScale) * momentum * known
                               * (1 + t.HeatCross * Heat.Others(rec, Heat.Radio)) // T176: playlists, press and live draw radio
                               * Heat.Affinity(world, s, rec, Heat.Radio); // T176: catchy, accessible songs suit radio
                    if (rng.Chance(Math.Min(0.9, p)))
                    {
                        s.Airplay.Add(new Airplay { SceneId = sc, RecordingId = rec.Id, AddedOn = s.Today, Weeks = 1, Pitched = pitched });
                        contacts[(rec.Id, sc)] = W * t.RadioReach;
                        Heat.Add(rec, Heat.Radio, t.HeatRadio);
                        events.Add(new ListeningEvent { Kind = ListeningEventKind.RadioAdded, RecordingId = rec.Id, SceneId = sc });
                        AddMoment(rec, s.Today, RecordingMomentKind.RadioAdded, sc);
                    }
                }
            }

            return contacts;
        }

        // ---- sparks ----

        /// <summary>
        /// A rare pickup (playlist, DJ, blog). The band's chance is shared across its catalogue: past SparkCatalogue
        /// recordings, each one's chance shrinks, so releasing many songs doesn't buy many more tickets.
        /// </summary>
        private static void Spark(World world, CareerState s, Recording rec, Dictionary<string, double> fans, List<ListeningEvent> events, int recordingsOut,
            SparkTeller sparks)
        {
            var t = world.Tuning.Release;
            var rng = Rng.For(s.Seed, "spark", rec.Id, s.Today.Day);
            double best = world.Scenes.Max(x => Appeal(world, s, rec, x.Id));
            double momentum = 1 + Math.Min(2, rec.LastListens / 5000.0);
            double share = Math.Min(1, t.SparkCatalogue / Math.Max(1.0, recordingsOut));
            double p = t.SparkBase * Math.Exp((best - t.LikeMid) / t.SparkAppealScale) * momentum * share * Math.Pow(t.SparkRepeatFactor, rec.Sparks)
                       * (1 + t.HeatCross * Heat.Others(rec, Heat.Playlists)) // T176: radio, press and live make a pickup likelier
                       * Heat.Affinity(world, s, rec, Heat.Playlists); // T176: danceable, atmospheric songs suit playlists
            if (!rng.Chance(Math.Min(0.2, p))) return;

            // Which scene: usually one the band is known in, sometimes one it isn't (a crossover can start here).
            bool elsewhere = rng.Chance(t.SparkElsewhere) || fans.Values.Sum() <= 0;
            var weights = world.Scenes.Select(x =>
            {
                double a = Math.Max(0.02, Appeal(world, s, rec, x.Id) - t.LikeMid + 0.2);
                double w = elsewhere ? a * WorldSize(t, x.Id) : a * fans[x.Id];
                return (x.Id, w);
            }).ToList();
            double sum = weights.Sum(x => x.w);
            if (sum <= 0) return;
            double pick = rng.NextDouble() * sum;
            string sc = weights.Last().Id;
            foreach (var (id, w) in weights)
            {
                if ((pick -= w) <= 0) { sc = id; break; }
            }

            double z = Normal(ref rng);
            double size = WorldSize(t, sc) * t.SparkSize * Math.Exp(t.SparkSizeSpread * z - t.SparkSizeSpread * t.SparkSizeSpread / 2);
            var ev = new ListeningEvent { Kind = ListeningEventKind.Spark, RecordingId = rec.Id, SceneId = sc };
            bool held = sparks != null && sparks(rec, sc, size, NormalCdf(z), ev);
            if (!held)
            {
                rec.In(sc).Pending += size;
                if (FanSources != null)
                {
                    _sparkPending ??= new Dictionary<(int, string), double>();
                    _sparkPending[(rec.Id, sc)] = (_sparkPending.TryGetValue((rec.Id, sc), out var v) ? v : 0) + size;
                }
            }
            rec.Sparks++;
            Heat.Add(rec, Heat.Playlists, t.HeatSpark);
            events.Add(ev);
            AddMoment(rec, s.Today, RecordingMomentKind.Spark, sc);
        }

        /// <summary>The standard normal distribution function (Abramowitz and Stegun 7.1.26): a spark's size draw as a quantile.</summary>
        internal static double NormalCdf(double z)
        {
            double x = Math.Abs(z) / Math.Sqrt(2);
            double k = 1 / (1 + 0.3275911 * x);
            double erf = 1 - (((((1.061405429 * k - 1.453152027) * k) + 1.421413741) * k - 0.284496736) * k + 0.254829592) * k * Math.Exp(-x * x);
            return z >= 0 ? 0.5 * (1 + erf) : 0.5 * (1 - erf);
        }

        private static double Normal(ref Rng rng)
        {
            double u1 = Math.Max(1e-12, rng.NextDouble()), u2 = rng.NextDouble();
            return Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
        }

        /// <summary>
        /// A chart marker in the week being worked out (or, for a gig, the next Monday's figure): week n of WeeklyListens is
        /// the n-th Monday since release.
        /// </summary>
        internal static void AddMoment(Recording rec, GameDate date, RecordingMomentKind kind, string sceneId = null, int? gigId = null) =>
            rec.Moments.Add(new RecordingMoment { Week = rec.WeeklyListens.Count + 1, Date = date, Kind = kind, SceneId = sceneId, GigId = gigId });

        /// <summary>T176: two or more channels hot at once, at most once a year per recording: a message and a chart marker.</summary>
        private static void CatchingOn(ReleaseTuning t, CareerState s, Recording rec, List<ListeningEvent> events)
        {
            if (Heat.HotChannels(rec, t.HeatCatchingOn).Count < 2) return;
            if (rec.Moments.Any(m => m.Kind == RecordingMomentKind.CatchingOn && s.Today.Day - m.Date.Day < 364)) return;
            AddMoment(rec, s.Today, RecordingMomentKind.CatchingOn);
            events.Add(new ListeningEvent { Kind = ListeningEventKind.CatchingOn, RecordingId = rec.Id });
        }

        // ---- word of mouth ----

        /// <summary>
        /// 12-16 hits: how well word of mouth carries, 0..1. At full inside the band's own circle in the scene (a base plus so
        /// many people per fan), fading toward WomBeyond as more strangers have heard the record. No ceiling: it fades smoothly,
        /// and luck, radio, press and campaigns (never slowed) can still carry a loved record a long way past the circle.
        /// </summary>
        internal static double Carry(ReleaseTuning t, double fans, double publicHeard)
        {
            if (t.WomBeyond >= 1) return 1;
            double circle = Math.Max(1, t.WomCircleBase + t.WomCirclePerFan * Math.Max(0, fans));
            double inside = circle / (circle + Math.Max(0, publicHeard));
            return Math.Max(0, t.WomBeyond) + (1 - Math.Max(0, t.WomBeyond)) * inside;
        }

        /// <summary>T90: what spills into other scenes goes by their size times how compatible the record is there (a floor keeps crossovers possible).</summary>
        internal static void SpreadWordOfMouth(World world, CareerState s, Recording rec, Dictionary<string, double> wom, List<string> scenes)
        {
            var t = world.Tuning.Release;
            var weight = scenes.ToDictionary(x => x, x => FanTiers.SpillWeight(world.Tuning, WorldSize(t, x), Appeal(world, s, rec, x)));
            foreach (var kv in wom)
            {
                rec.In(kv.Key).Pending += kv.Value * (1 - t.WomSpill);
                var others = scenes.Where(x => x != kv.Key).ToList();
                double sum = others.Sum(x => weight[x]);
                if (sum <= 0) continue;
                foreach (var o in others) rec.In(o).Pending += kv.Value * t.WomSpill * weight[o] / sum;
            }
        }

        /// <summary>Keeps the save small: a scene entry nobody has heard (and nothing pending) is dropped.</summary>
        private static void Clean(Recording rec)
        {
            foreach (var k in rec.Scenes.Where(kv => kv.Value.FansHeard < 0.5 && kv.Value.PublicAware < 0.5 && kv.Value.Pending < 0.5 && kv.Value.PendingFans < 0.5)
                         .Select(kv => kv.Key).ToList())
                rec.Scenes.Remove(k);
        }

        // ---- fans and reputation ----

        /// <summary>T174: the share of the band's fans in a scene who live in the home country (the home city's and those placed at home).</summary>
        internal static double HomeFans(CareerState s, string sceneId)
        {
            if (!s.Fans.TryGetValue(sceneId, out var f) || f == null || f.Everywhere <= 0) return 1;
            return (f.Total + f.ElsewhereTotal * f.HomeShare) / f.Everywhere;
        }

        /// <param name="home">T174: the share of the new people (away from the home city) who live in the home country.</param>
        private static void AddFans(ReleaseTuning t, CareerState s, string sceneId, int n, double home = 0)
        {
            var f = s.FansIn(sceneId);
            int london = (int) Math.Round(n * t.LondonShare);
            f.Casual += london;
            f.ElsewhereCasual += n - london;
            f.PlaceElsewhere(n - london, (n - london) * home);
            Eras.Discovered(s, sceneId, n); // T91
        }

        /// <summary>London fans who hear the record now know the song, and their attachment moves with how much they like it (S1-rules 4.7).</summary>
        /// <summary>
        /// T78: the band's fans in a scene who know the song from gigs and like it (known x positive attachment), before the
        /// record is out. Known counts London fans, the only ones who come to gigs.
        /// </summary>
        private static double LiveFamiliar(CareerState s, Recording rec, string sceneId) =>
            s.Reputation != null && s.Reputation.TryGetValue(rec.SongKey, out var rep) && rep.Scenes.TryGetValue(sceneId, out var mem)
                ? Math.Max(0, mem.Known) * Math.Max(0, Math.Min(1, mem.Attachment))
                : 0;

        private static void ReputationFromListening(World world, CareerState s, Recording rec, string sceneId, double fanNew, double fanAppeal, double fansEverywhere)
        {
            if (fanNew <= 0 || fansEverywhere <= 0 || !s.Fans.TryGetValue(sceneId, out var f) || f.Total <= 0) return;
            double londonNew = fanNew * f.Total / fansEverywhere;
            var rep = s.ReputationOf(rec.SongKey);
            if (!rep.Scenes.TryGetValue(sceneId, out var mem))
            {
                mem = new SceneSongMemory();
                rep.Scenes[sceneId] = mem;
            }

            mem.Known = Math.Min(f.Total, mem.Known + londonNew);
            double exposure = Math.Min(1, londonNew / f.Total);
            mem.Attachment += world.Tuning.Resolution.AttachRate * exposure * (fanAppeal - mem.Attachment);
        }

        /// <summary>A seeded fractional part so small numbers of fans still appear over time without drifting.</summary>
        private static double Frac(CareerState s, Recording rec, string sceneId, string what) =>
            Rng.For(s.Seed, what, rec.Id, sceneId, s.Today.Day).NextDouble();

        // ---- popularity ----

        /// <summary>
        /// 0..100 from the people who currently care: engaged listeners weighted by how much they care, the lasting
        /// core, and London fans who know the song and like it live. Not a points total: it falls as people move on.
        /// </summary>
        public static double Popularity(World world, CareerState s, Recording rec) =>
            Math.Min(100, world.Tuning.Release.PopularityPerDecade * Math.Log10(1 + Care(world, s, rec)));

        internal static double Care(World world, CareerState s, Recording rec)
        {
            var t = world.Tuning.Release;
            double care = 0;
            foreach (var kv in rec.Scenes)
            {
                double att = Attach(t, Appeal(world, s, rec, kv.Key));
                care += kv.Value.Engaged * (0.5 + att) + kv.Value.Core * 1.5;
            }

            care += LiveCare(s, rec.SongKey);
            return care;
        }

        internal static double LiveCare(CareerState s, string songKey)
        {
            if (!s.Reputation.TryGetValue(songKey, out var rep)) return 0;
            return rep.Scenes.Values.Sum(m => m.Known * Math.Max(0, m.Attachment));
        }
    }

    /// <summary>
    /// T176 "exposure breeds exposure": a recording's heat per channel. Pickups add to their channel and fade weekly; heat
    /// elsewhere makes the next pickup likelier and keeps word of mouth carrying past the band's circle. The same channel
    /// again stays less likely (sparks keep their repeat factor; a station never re-adds a song).
    /// </summary>
    public static class Heat
    {
        public const string Playlists = "playlists", Radio = "radio", Press = "press", Live = "live";

        public static void Add(Recording rec, string channel, double amount)
        {
            if (rec == null || amount <= 0) return;
            rec.Heat ??= new Dictionary<string, double>();
            rec.Heat[channel] = (rec.Heat.TryGetValue(channel, out var h) ? h : 0) + amount;
        }

        public static double Total(Recording rec) => rec?.Heat == null ? 0 : rec.Heat.Values.Sum();

        /// <summary>The channels at or above a heat, hottest first.</summary>
        public static List<string> HotChannels(Recording rec, double atLeast) =>
            rec?.Heat == null ? new List<string>() : rec.Heat.Where(kv => kv.Value >= atLeast).OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Key).ToList();

        /// <summary>Heat in every channel but the given one.</summary>
        public static double Others(Recording rec, string channel) =>
            rec?.Heat == null ? 0 : rec.Heat.Where(kv => kv.Key != channel).Sum(kv => kv.Value);

        /// <summary>Song attributes (0..10) that suit each channel.</summary>
        private static readonly Dictionary<string, string[]> ChannelAttributes = new Dictionary<string, string[]>
        {
            [Radio] = new[] { "catchiness", "accessibility", "sing_along", "melodicism" },
            [Playlists] = new[] { "catchiness", "danceability", "groove", "atmosphere", "euphoria" },
            [Press] = new[] { "complexity", "experimentalism", "lyrical_depth", "lyrical_emphasis" },
            [Live] = new[] { "energy", "sing_along", "euphoria", "groove", "dynamics" },
        };

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, System.Collections.Concurrent.ConcurrentDictionary<(string, string), double>> _affinity =
            new System.Runtime.CompilerServices.ConditionalWeakTable<World, System.Collections.Concurrent.ConcurrentDictionary<(string, string), double>>();

        /// <summary>
        /// T176 "songs catch on for different reasons": how well a recording's song suits a channel, 1 for an average song,
        /// x(1 + release.channelLean x (the channel attributes' average - 5) / 5). Kept per song and channel.
        /// </summary>
        public static double Affinity(World world, CareerState s, Recording rec, string channel)
        {
            double lean = world.Tuning.Release.ChannelLean;
            if (rec == null || lean == 0 || !ChannelAttributes.TryGetValue(channel, out var attrs)) return 1;
            var cache = _affinity.GetOrCreateValue(world);
            return cache.GetOrAdd((rec.SongKey, channel), _ =>
            {
                SongProfile profile;
                try { profile = s.Repertoire.TryGetValue(rec.SongKey, out var e) ? world.Songs.Profile(e.Song) : world.Songs.Profile(rec.SongKey); }
                catch (KeyNotFoundException) { return 1.0; }
                double sum = 0;
                int n = 0;
                foreach (var a in attrs)
                    if (profile.Values.TryGetValue(a, out var v)) { sum += v; n++; }
                return n == 0 ? 1.0 : Math.Max(0.1, 1 + lean * (sum / n - 5) / 5);
            });
        }

        internal static void Fade(Recording rec, double decay)
        {
            if (rec?.Heat == null || rec.Heat.Count == 0) return;
            foreach (var k in rec.Heat.Keys.ToList())
            {
                double v = rec.Heat[k] * decay;
                if (v < 0.01) rec.Heat.Remove(k);
                else rec.Heat[k] = v;
            }
        }

        /// <summary>Word of mouth's carry, lifted back toward full by the recording's heat.</summary>
        internal static double Lifted(ReleaseTuning t, Recording rec, double carry) =>
            carry + (1 - carry) * Math.Min(1, t.HeatLift * Total(rec));
    }
}
