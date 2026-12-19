using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// The named subject selectors (specs/S4-events.md "Conditions, subjects and boosters"): each finds the weighted candidates for
    /// one song, recording, album, venue, place, person, real artist, scene, publication or media item. They only read. Picking
    /// (seeded, leaning away from recent subjects, never a real artist with their own song) is <see cref="EventSubjects"/>.
    /// Candidates come in a fixed order so a seeded pick is repeatable.
    /// </summary>
    public static class EventSelectors
    {
        private delegate SelectorFn Compiler(DataArgs a, CompileScope s);

        private static readonly Dictionary<string, (SubjectKind kind, Compiler compile)> Registry = new Dictionary<string, (SubjectKind, Compiler)>
        {
            ["anySong"] = (SubjectKind.Song, AnySong),
            ["overlookedSong"] = (SubjectKind.Song, OverlookedSong),
            ["lovedSong"] = (SubjectKind.Song, LovedSong),
            ["songMost"] = (SubjectKind.Song, SongMost),
            ["liveFavourite"] = (SubjectKind.Song, LiveFavourite),
            ["songUnplayedFor"] = (SubjectKind.Song, SongUnplayedFor),
            ["triggerRecording"] = (SubjectKind.Recording, TriggerRecording),
            ["oldRecording"] = (SubjectKind.Recording, OldRecording),
            ["unusedRecording"] = (SubjectKind.Recording, UnusedRecording),
            ["bSideRecording"] = (SubjectKind.Recording, BSideRecording),
            ["leastKnownRecording"] = (SubjectKind.Recording, LeastKnownRecording),
            ["album"] = (SubjectKind.Album, AlbumSel),
            ["firstVenue"] = (SubjectKind.Venue, FirstVenue),
            ["venue"] = (SubjectKind.Venue, VenueSel),
            ["place"] = (SubjectKind.Place, PlaceSel),
            ["castVenue"] = (SubjectKind.Venue, CastVenue),
            ["triggerVenue"] = (SubjectKind.Venue, TriggerVenue),
            ["castBy"] = (SubjectKind.Person, CastBy),
            ["triggerPerson"] = (SubjectKind.Person, TriggerPerson),
            ["artistAny"] = (SubjectKind.Artist, ArtistAny),
            ["artistFor"] = (SubjectKind.Artist, ArtistFor),
            ["scene"] = (SubjectKind.Scene, SceneSel),
            ["triggerScene"] = (SubjectKind.Scene, TriggerScene),
            ["championPublication"] = (SubjectKind.Publication, ChampionPublication),
            ["publication"] = (SubjectKind.Publication, PublicationSel),
            ["media"] = (SubjectKind.Media, MediaSel),
        };

        public static IReadOnlyCollection<string> Names => Registry.Keys;
        public static bool Has(string name) => Registry.ContainsKey(name);
        public static SubjectKind KindOf(string name) => Registry[name].kind;

        public static SelectorFn Compile(string name, JToken args, CompileScope scope)
        {
            if (!Registry.TryGetValue(name, out var r)) throw new EventDataException(scope.Where + ": unknown selector '" + name + "'");
            var a = new DataArgs(args, scope.Where + ", selector " + name);
            var fn = r.compile(a, scope);
            a.Done();
            return fn;
        }

        /// <summary>Prefix of a person subject that doesn't exist yet: T59 creates someone of that role when the event fires.</summary>
        public const string NewPerson = "new:";

        // ---- shared helpers (conditions use them too) ----

        private static SubjectCandidate C(SubjectKind kind, string id, double w) => new SubjectCandidate(new EventSubject(kind, id), w);

        /// <summary>How many of the band's fans know a song, and how attached they are on average (known-weighted).</summary>
        internal static (double known, double attachment) Attachment(CareerState s, string songKey)
        {
            if (!s.Reputation.TryGetValue(songKey, out var r) || r?.Scenes == null) return (0, 0);
            double k = r.Scenes.Values.Where(m => m != null).Sum(m => m.Known);
            return k <= 0 ? (0, 0) : (k, r.Scenes.Values.Where(m => m != null).Sum(m => m.Known * m.Attachment) / k);
        }

        /// <summary>The song's popularity (0-100): its best released recording's.</summary>
        internal static double Popularity(EventContext ctx, string songKey) =>
            ctx.State.Recordings.Where(r => r.SongKey == songKey && r.IsOut(ctx.Today)).Select(r => r.Popularity).DefaultIfEmpty(0).Max();

        internal static bool IsReleased(EventContext ctx, string songKey) => ctx.State.Recordings.Any(r => r.SongKey == songKey && r.IsOut(ctx.Today));

        /// <summary>Never put out: not released and on no released record.</summary>
        internal static bool Unused(EventContext ctx, Recording r) =>
            !r.IsOut(ctx.Today) && !ctx.Released.Any(rel => rel.ASide == r.Id || rel.BSide == r.Id || (rel.Tracks != null && rel.Tracks.Contains(r.Id)));

        /// <summary>A released single whose B-side has had more listens than its A-side.</summary>
        internal static bool BSideOutdid(EventContext ctx, Release r)
        {
            if (r.Kind != ReleaseKind.Single || !r.BSide.HasValue) return false;
            var a = ctx.Recording(r.ASide);
            var b = ctx.Recording(r.BSide.Value);
            return a != null && b != null && b.TotalListens > a.TotalListens;
        }

        /// <summary>The venue of the band's first gig.</summary>
        internal static string FirstVenueId(EventContext ctx) =>
            ctx.State.Gigs.Where(g => g.VenueId != null).OrderBy(g => g.Date.Day).ThenBy(g => g.Id).FirstOrDefault()?.VenueId;

        /// <summary>Last date the song was played at a gig, or null.</summary>
        internal static GameDate? LastPlayedLive(EventContext ctx, string songKey) =>
            ctx.State.Gigs.Where(g => g.SongKeys != null && g.SongKeys.Contains(songKey)).Select(g => (GameDate?) g.Date).OrderByDescending(d => d?.Day).FirstOrDefault();

        private static IEnumerable<string> RepertoireKeys(EventContext ctx) => ctx.State.Repertoire.Keys.OrderBy(k => k, StringComparer.Ordinal);

        private static int StateRank(ArtistState s)
        {
            switch (s)
            {
                case ArtistState.Emerging: return 1;
                case ArtistState.Returning: return 2;
                case ArtistState.Established: return 2;
                case ArtistState.Major: return 3;
                case ArtistState.Legendary: return 4;
                default: return 0;
            }
        }

        private static ArtistState? StateArg(DataArgs a, string key)
        {
            var v = a.OneOf(key, Enum.GetNames(typeof(ArtistState)).Select(n => n.ToLowerInvariant()));
            return v == null ? (ArtistState?) null : (ArtistState) Enum.Parse(typeof(ArtistState), v, true);
        }

        // ---- songs ----

        /// <summary>Any song in the repertoire; debuted and/or released when asked.</summary>
        private static SelectorFn AnySong(DataArgs a, CompileScope s)
        {
            var debuted = a.Bool("debuted");
            var released = a.Bool("released");
            return (ctx, chosen) => RepertoireKeys(ctx)
                .Where(k => (debuted == null || ctx.State.Repertoire[k].Debuted == debuted) && (released == null || IsReleased(ctx, k) == released))
                .Select(k => C(SubjectKind.Song, k, 1));
        }

        /// <summary>A released song the few who know it are attached to, though few people know it: low popularity, real attachment.</summary>
        private static SelectorFn OverlookedSong(DataArgs a, CompileScope s)
        {
            double maxPop = a.Double("maxPopularity", 25), minAtt = a.Double("minAttachment", 0.3), minKnown = a.Double("minKnown", 5);
            return (ctx, chosen) => RepertoireKeys(ctx).Where(k => IsReleased(ctx, k)).Select(k =>
            {
                var (known, att) = Attachment(ctx.State, k);
                double pop = Popularity(ctx, k);
                return known >= minKnown && att >= minAtt && pop <= maxPop ? C(SubjectKind.Song, k, att * (1 - pop / 100.0)) : null;
            }).Where(c => c != null);
        }

        /// <summary>A song people are deeply attached to (a tattoo, a wedding).</summary>
        private static SelectorFn LovedSong(DataArgs a, CompileScope s)
        {
            double minAtt = a.Double("minAttachment", 0.35), minKnown = a.Double("minKnown", 10);
            return (ctx, chosen) => RepertoireKeys(ctx).Select(k =>
            {
                var (known, att) = Attachment(ctx.State, k);
                return known >= minKnown && att >= minAtt ? C(SubjectKind.Song, k, att * Math.Sqrt(known)) : null;
            }).Where(c => c != null);
        }

        /// <summary>
        /// The songs that score highest on some attributes (the most serious: lyrical_depth and melancholy up, playfulness down).
        /// The top few, weighted by rank. Attributes are weights; scores are measured from the neutral 5.
        /// </summary>
        private static SelectorFn SongMost(DataArgs a, CompileScope s)
        {
            var attrs = a.Object("attributes") ?? throw a.Fail("needs attributes");
            var weights = attrs.Raw.Properties().ToDictionary(p => p.Name, p => attrs.Double(p.Name) ?? 0);
            attrs.Done();
            if (weights.Count == 0) throw a.Fail("needs at least one attribute");
            foreach (var id in weights.Keys)
                if (s.AttributeIds.Count > 0 && !s.AttributeIds.Contains(id)) throw a.Fail("unknown attribute '" + id + "'");
            int top = a.Int("top", 3);
            var released = a.Bool("released");
            return (ctx, chosen) =>
            {
                var scored = RepertoireKeys(ctx).Where(k => released == null || IsReleased(ctx, k) == released).Select(k =>
                {
                    var p = ctx.World.Songs.Profile(ctx.Song(k));
                    return (k, score: weights.Sum(w => w.Value * (p[w.Key] - SongCatalog.Neutral)));
                }).OrderByDescending(x => x.score).ThenBy(x => x.k, StringComparer.Ordinal).Take(top).ToList();
                return scored.Select((x, i) => C(SubjectKind.Song, x.k, top - i));
            };
        }

        /// <summary>A song crowds love live: played at least minPlays times with a best reaction of minReaction. recorded: false = never recorded.</summary>
        private static SelectorFn LiveFavourite(DataArgs a, CompileScope s)
        {
            int minPlays = a.Int("minPlays", 3);
            double minReaction = a.Double("minReaction", 0.3);
            var recorded = a.Bool("recorded");
            return (ctx, chosen) => RepertoireKeys(ctx).Select(k =>
            {
                if (!ctx.State.Reputation.TryGetValue(k, out var r) || r == null) return null;
                if (r.TimesPlayedLive < minPlays || r.BestReaction < minReaction) return null;
                if (recorded != null && ctx.State.Recordings.Any(x => x.SongKey == k) != recorded) return null;
                return C(SubjectKind.Song, k, r.BestReaction);
            }).Where(c => c != null);
        }

        /// <summary>A song once played live (minPlays) and not played for minYears.</summary>
        private static SelectorFn SongUnplayedFor(DataArgs a, CompileScope s)
        {
            double minYears = a.Double("minYears", 3);
            int minPlays = a.Int("minPlays", 3);
            return (ctx, chosen) => RepertoireKeys(ctx).Select(k =>
            {
                if (!ctx.State.Reputation.TryGetValue(k, out var r) || r == null || r.TimesPlayedLive < minPlays) return null;
                var last = LastPlayedLive(ctx, k);
                return last.HasValue && ctx.YearsSince(last.Value) >= minYears ? C(SubjectKind.Song, k, 1) : null;
            }).Where(c => c != null);
        }

        // ---- recordings ----

        private static SelectorFn TriggerRecording(DataArgs a, CompileScope s) => (ctx, chosen) =>
            ctx.Trigger?.RecordingId != null && ctx.Recording(ctx.Trigger.RecordingId.Value) != null
                ? new[] { C(SubjectKind.Recording, ctx.Trigger.RecordingId.Value.ToString(), 1) }
                : Enumerable.Empty<SubjectCandidate>();

        /// <summary>A released recording at least minYears old (and at most maxYears).</summary>
        private static SelectorFn OldRecording(DataArgs a, CompileScope s)
        {
            double min = a.Double("minYears", 3);
            var max = a.Double("maxYears");
            return (ctx, chosen) => ctx.State.Recordings.Where(r => r.IsOut(ctx.Today))
                .Where(r => ctx.YearsSince(r.ReleasedOn.Value) >= min && (!max.HasValue || ctx.YearsSince(r.ReleasedOn.Value) <= max.Value))
                .OrderBy(r => r.Id).Select(r => C(SubjectKind.Recording, r.Id.ToString(), 1));
        }

        /// <summary>A recording never put out, at least minYears old.</summary>
        private static SelectorFn UnusedRecording(DataArgs a, CompileScope s)
        {
            double min = a.Double("minYears", 0);
            return (ctx, chosen) => ctx.State.Recordings.Where(r => Unused(ctx, r) && ctx.YearsSince(r.RecordedOn) >= min)
                .OrderBy(r => r.Id).Select(r => C(SubjectKind.Recording, r.Id.ToString(), 1));
        }

        /// <summary>A released single's B-side; outdid: true = only one that has had more listens than its A-side.</summary>
        private static SelectorFn BSideRecording(DataArgs a, CompileScope s)
        {
            bool outdid = a.Bool("outdid", false);
            return (ctx, chosen) => ctx.Released.Where(r => r.Kind == ReleaseKind.Single && r.BSide.HasValue && (!outdid || BSideOutdid(ctx, r)))
                .Select(r => r.BSide.Value).Distinct().OrderBy(id => id).Select(id => C(SubjectKind.Recording, id.ToString(), 1));
        }

        /// <summary>The least known released recordings (the bottom `count` by popularity).</summary>
        private static SelectorFn LeastKnownRecording(DataArgs a, CompileScope s)
        {
            int count = a.Int("count", 1);
            return (ctx, chosen) => ctx.State.Recordings.Where(r => r.IsOut(ctx.Today)).OrderBy(r => r.Popularity).ThenBy(r => r.Id).Take(count)
                .Select(r => C(SubjectKind.Recording, r.Id.ToString(), 1));
        }

        // ---- albums ----

        /// <summary>A released EP or album (kind ep, album or any), between minYears and maxYears old, with reviews at least minReception.</summary>
        private static SelectorFn AlbumSel(DataArgs a, CompileScope s)
        {
            var kind = a.OneOf("kind", new[] { "ep", "album", "any" }, "any");
            var min = a.Double("minYears");
            var max = a.Double("maxYears");
            var reception = a.Double("minReception");
            return (ctx, chosen) => ctx.Released.Where(r => r.Kind != ReleaseKind.Single)
                .Where(r => kind == "any" || (kind == "ep" ? r.Kind == ReleaseKind.EP : r.Kind == ReleaseKind.Album))
                .Where(r => (!min.HasValue || ctx.YearsSince(r.Date) >= min.Value) && (!max.HasValue || ctx.YearsSince(r.Date) <= max.Value))
                .Where(r => !reception.HasValue || (r.Standing?.Reception ?? -1) >= reception.Value)
                .OrderBy(r => r.Id).Select(r => C(SubjectKind.Album, r.Id.ToString(), 1));
        }

        // ---- venues and places ----

        private static SelectorFn FirstVenue(DataArgs a, CompileScope s) => (ctx, chosen) =>
        {
            var id = FirstVenueId(ctx);
            return id != null && ctx.World.City.Venues.Any(v => v.Id == id) && ctx.VenueOpen(id)
                ? new[] { C(SubjectKind.Venue, id, 1) }
                : Enumerable.Empty<SubjectCandidate>();
        };

        /// <summary>
        /// An open venue: by tier (minTier, maxTier, or aboveBest = this many tiers above the biggest the band has played), scene
        /// (weighted by its share), marks (historic, iconic) and history (played, minTimes).
        /// </summary>
        private static SelectorFn VenueSel(DataArgs a, CompileScope s)
        {
            var minTier = a.Int("minTier");
            var maxTier = a.Int("maxTier");
            var above = a.Int("aboveBest");
            var scene = s.Scene(a, "scene");
            var historic = a.Bool("historic");
            var iconic = a.Bool("iconic");
            var played = a.Bool("played");
            int minTimes = a.Int("minTimes", 0);
            return (ctx, chosen) =>
            {
                int best = ctx.State.Gigs.Where(g => !g.CutShort).Select(g => ctx.World.City.Venues.FirstOrDefault(v => v.Id == g.VenueId)?.Tier ?? 0)
                    .DefaultIfEmpty(0).Max();
                return ctx.World.City.Venues.Where(v => ctx.VenueOpen(v.Id))
                    .Where(v => (!minTier.HasValue || v.Tier >= minTier.Value) && (!maxTier.HasValue || v.Tier <= maxTier.Value))
                    .Where(v => !above.HasValue || v.Tier == Math.Min(5, Math.Max(1, best + above.Value)))
                    .Where(v => (historic == null || v.Historic == historic) && (iconic == null || v.Iconic == iconic))
                    .Where(v =>
                    {
                        int times = ctx.State.Venues.TryGetValue(v.Id, out var rel) && rel != null ? rel.TimesPlayed : 0;
                        return (played == null || (times > 0) == played) && times >= minTimes;
                    })
                    .Select(v => C(SubjectKind.Venue, v.Id, scene == null ? 1 : v.Share(scene)))
                    .Where(c => c.Weight > 0).OrderBy(c => c.Subject.Id, StringComparer.Ordinal).ToList();
            };
        }

        /// <summary>The home venue of a person picked for an earlier slot (`of`): a local band's usual haunt, a promoter's night. Open only.</summary>
        private static SelectorFn CastVenue(DataArgs a, CompileScope s)
        {
            var of = s.Slot(a, "of", SubjectKind.Person) ?? throw a.Fail("needs of (a person slot)");
            return (ctx, chosen) =>
            {
                if (!chosen.TryGetValue(of, out var x) || !int.TryParse(x.Id, out var id)) return Enumerable.Empty<SubjectCandidate>();
                var p = ctx.State.Cast.FirstOrDefault(c => c != null && c.Id == id);
                if (p == null || p.LinkedKind != "venue" || p.LinkedId == null) return Enumerable.Empty<SubjectCandidate>();
                return ctx.World.City.Venues.Any(v => v.Id == p.LinkedId) && ctx.VenueOpen(p.LinkedId)
                    ? new[] { C(SubjectKind.Venue, p.LinkedId, 1) }
                    : Enumerable.Empty<SubjectCandidate>();
            };
        }

        /// <summary>The venue of the gig that triggered the event (gig-driven archetypes), when it's still open.</summary>
        private static SelectorFn TriggerVenue(DataArgs a, CompileScope s) => (ctx, chosen) =>
        {
            var gig = ctx.TriggerGig;
            return gig?.VenueId != null && ctx.World.City.Venues.Any(v => v.Id == gig.VenueId) && ctx.VenueOpen(gig.VenueId)
                ? new[] { C(SubjectKind.Venue, gig.VenueId, 1) }
                : Enumerable.Empty<SubjectCandidate>();
        };

        /// <summary>A place from the city's places list (record shop, gallery, church...), of one of the kinds when given.</summary>
        private static SelectorFn PlaceSel(DataArgs a, CompileScope s)
        {
            var kinds = a.Strings("kind");
            return (ctx, chosen) => (ctx.World.City.Places ?? new List<VenueDef>()).Where(p => kinds.Count == 0 || kinds.Contains(p.Kind))
                .OrderBy(p => p.Id, StringComparer.Ordinal).Select(p => C(SubjectKind.Place, p.Id, 1));
        }

        // ---- people ----

        /// <summary>
        /// The filter behind castBy and the castMember condition: role, warmth, career step, known (has history with the band), local
        /// (one of the city's local scene, cast.json "locals") and personality ranges (curiosity: [0.6, 1]...). People away from the scene never match.
        /// </summary>
        internal static Func<EventContext, CastMember, bool> CastFilter(DataArgs a, CompileScope s)
        {
            var role = s.Role(a, "role");
            var minWarmth = a.Double("minWarmth");
            var maxWarmth = a.Double("maxWarmth");
            var minStep = a.Int("minStep");
            var known = a.Bool("known");
            var local = a.Bool("local");
            var ranges = CastTraits.All.Select(t => (t, r: a.Range(t))).Where(x => x.r != null).ToList();
            return (ctx, p) =>
                (role == null || p.Role == role) && (!p.AwayUntil.HasValue || p.AwayUntil.Value <= ctx.Today) &&
                (!minWarmth.HasValue || p.Warmth >= minWarmth.Value) && (!maxWarmth.HasValue || p.Warmth <= maxWarmth.Value) &&
                (!minStep.HasValue || p.Step >= minStep.Value) && (known == null || (p.Events.Count > 0) == known) &&
                (local == null || (p.Key != null) == local) &&
                ranges.All(x => p.Personality != null && p.Personality.Trait(x.t) >= x.r[0] && p.Personality.Trait(x.t) <= x.r[1]);
        }

        /// <summary>
        /// A cast member matching the filter (warmer people likelier). With nobody yet and allowNew (the default), a new person of
        /// the role: "new:&lt;role&gt;", created by T59 when the event fires.
        /// </summary>
        private static SelectorFn CastBy(DataArgs a, CompileScope s)
        {
            var role = s.Role(a, "role", required: true);
            var match = CastFilter(a, s);
            bool allowNew = a.Bool("allowNew", true);
            bool preferFans = a.Bool("preferFans", false);
            return (ctx, chosen) =>
            {
                double fans = preferFans ? ctx.State.Fans.Values.Where(f => f != null).Sum(f => (double) f.Total) : 0;
                // preferFans: people of the scenes where the band's fans are (a local band of the same sound) are likelier.
                double Fit(CastMember p) => !preferFans || fans <= 0 || p.Scene == null ? 1
                    : 1 + 2 * (ctx.State.Fans.TryGetValue(p.Scene, out var f) && f != null ? f.Total / fans : 0);
                var found = ctx.State.Cast.Where(p => p != null && match(ctx, p)).OrderBy(p => p.Id)
                    .Select(p => C(SubjectKind.Person, p.Id.ToString(), Math.Max(0.1, 1 + p.Warmth) * Fit(p))).ToList();
                if (found.Count == 0 && allowNew) found.Add(C(SubjectKind.Person, NewPerson + role, 1));
                return found;
            };
        }

        /// <summary>The person whose offer the triggering gig came from (the local band that invited the band, the promoter of the night).</summary>
        private static SelectorFn TriggerPerson(DataArgs a, CompileScope s) => (ctx, chosen) =>
        {
            var id = ctx.TriggerOffer?.PersonId;
            return id.HasValue && ctx.State.Cast.Any(c => c != null && c.Id == id.Value)
                ? new[] { C(SubjectKind.Person, id.Value.ToString(), 1) }
                : Enumerable.Empty<SubjectCandidate>();
        };

        // ---- real artists: the active roster only ----

        /// <summary>An active roster artist who takes the role, at least minState now, weighted by affinity and credibility in a scene when given.</summary>
        private static SelectorFn ArtistAny(DataArgs a, CompileScope s)
        {
            var role = a.OneOf("role", EventVocabulary.ArtistRoles);
            var scene = s.Scene(a, "scene");
            var minState = StateArg(a, "minState");
            return (ctx, chosen) => ctx.ActiveArtists.Where(x => x.Takes(role))
                .Where(x => minState == null || StateRank(ctx.RosterEntry(x.Key).State) >= StateRank(minState.Value))
                .Select(x => C(SubjectKind.Artist, x.Key, scene == null ? 1 : x.Affinity(scene) + x.CredibilityIn(scene)))
                .Where(c => c.Weight > 0);
        }

        /// <summary>
        /// An active roster artist for one of the band's songs, recordings or records (the `of` slot): affinity to the scenes the
        /// music fits, times how close their sound leaning is to its experimentalism. Never the song's original artist (the engine
        /// drops those pairings in <see cref="EventSubjects"/>).
        /// </summary>
        private static SelectorFn ArtistFor(DataArgs a, CompileScope s)
        {
            var of = s.Slot(a, "of", SubjectKind.Song, SubjectKind.Recording, SubjectKind.Album) ?? throw a.Fail("needs of (a song, recording or album slot)");
            var role = a.OneOf("role", EventVocabulary.ArtistRoles);
            return (ctx, chosen) =>
            {
                if (!chosen.TryGetValue(of, out var subject)) return Enumerable.Empty<SubjectCandidate>();
                var songs = OriginalArtist.SongKeysOf(ctx, subject).Select(ctx.Song).Where(x => x != null).ToList();
                if (songs.Count == 0) return Enumerable.Empty<SubjectCandidate>();
                var profiles = songs.Select(x => ctx.World.Songs.Profile(x)).ToList();
                var fit = ctx.World.Scenes.ToDictionary(sc => sc.Id, sc => profiles.Average(p => Fit.Of(p, sc)));
                double experimental = profiles.Average(p => p["experimentalism"]);
                return ctx.ActiveArtists.Where(x => x.Takes(role)).Select(x =>
                {
                    double affinity = fit.Sum(f => Math.Max(0, f.Value) * (x.Affinity(f.Key) + (x.CrossScene.Contains(f.Key) ? 0.5 : 0)));
                    double sound = 1 - Math.Abs((10 - experimental) - x.SoundLeaning) / 20.0;
                    return C(SubjectKind.Artist, x.Key, affinity * sound);
                }).Where(c => c.Weight > 0).ToList();
            };
        }

        // ---- scenes ----

        /// <summary>A scene; withFans: true = the band has fans there (at least minFans), false = none yet.</summary>
        private static SelectorFn SceneSel(DataArgs a, CompileScope s)
        {
            var withFans = a.Bool("withFans");
            int minFans = a.Int("minFans", 1);
            return (ctx, chosen) => ctx.World.Scenes.Where(sc =>
            {
                int fans = ctx.State.Fans.TryGetValue(sc.Id, out var f) && f != null ? f.Everywhere : 0;
                return withFans == null || (withFans.Value ? fans >= minFans : fans == 0);
            }).Select(sc => C(SubjectKind.Scene, sc.Id, 1));
        }

        private static SelectorFn TriggerScene(DataArgs a, CompileScope s) => (ctx, chosen) =>
            ctx.Trigger?.SceneId != null ? new[] { C(SubjectKind.Scene, ctx.Trigger.SceneId, 1) } : Enumerable.Empty<SubjectCandidate>();

        // ---- publications ----

        private static SelectorFn ChampionPublication(DataArgs a, CompileScope s) => (ctx, chosen) =>
            ctx.State.Press.Where(kv => kv.Value != null && kv.Value.Champion && kv.Value.SouredOn == null && !ctx.OutletClosed("publication", kv.Key))
                .OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => C(SubjectKind.Publication, kv.Key, 1));

        /// <summary>A publication still going, weighted by its reach in a scene when given.</summary>
        private static SelectorFn PublicationSel(DataArgs a, CompileScope s)
        {
            var scene = s.Scene(a, "scene");
            return (ctx, chosen) => ctx.World.Publications.Where(p => !ctx.OutletClosed("publication", p.Id))
                .Select(p => C(SubjectKind.Publication, p.Id, scene == null ? 1 : p.Reach.TryGetValue(scene, out var r) ? r : 0))
                .Where(c => c.Weight > 0);
        }

        // ---- media ----

        /// <summary>
        /// A TV series, film, game or radio station or show from the media list. Real names only for positive or neutral archetypes
        /// that aren't dilemmas; negative ones and dilemmas get made-up names. Filtered by the trigger's spark size and scene where
        /// the item lists them. real: false asks for made-up ones only; id names one item.
        /// </summary>
        private static SelectorFn MediaSel(DataArgs a, CompileScope s)
        {
            var kind = a.OneOf("kind", EventVocabulary.MediaKinds);
            var real = a.Bool("real");
            var id = a.String("id");
            bool complication = s.Archetype != null && (s.Archetype.Tone == EventTone.Negative || s.Archetype.Dilemma);
            if (complication && real == true) throw a.Fail("a negative archetype or a dilemma only takes made-up media (real: true)");
            if (id != null)
            {
                var item = s.Data.Media.FirstOrDefault(m => m.Id == id) ?? throw a.Fail("unknown media '" + id + "'");
                if (complication && item.Real) throw a.Fail("a negative archetype or a dilemma only takes made-up media, and '" + id + "' is real");
                if (kind != null && item.Kind != kind) throw a.Fail("media '" + id + "' is " + item.Kind + ", not " + kind);
            }

            return (ctx, chosen) =>
            {
                bool madeUpOnly = real == false || Complication(ctx.Archetype);
                return ctx.World.Events.Media.Where(m => (id == null || m.Id == id) && (kind == null || m.Kind == kind) && !(madeUpOnly && m.Real) && (real != true || m.Real))
                    .Where(m => m.Sizes.Count == 0 || ctx.Trigger?.Size == null || m.Sizes.Contains(ctx.Trigger.Size))
                    .Where(m => m.Scenes.Count == 0 || ctx.Trigger?.SceneId == null || m.Scenes.Contains(ctx.Trigger.SceneId))
                    .Select(m => C(SubjectKind.Media, m.Id, 1)).ToList();
            };
        }

        /// <summary>Negative archetypes and dilemmas: complications, so only made-up people and media.</summary>
        public static bool Complication(EventArchetype a) => a != null && (a.Tone == EventTone.Negative || a.Dilemma);
    }
}
