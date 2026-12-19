using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// The named conditions events.json composes with all / any / not (specs/S4-events.md "Conditions, subjects and boosters").
    /// Each one only reads the state, and is compiled once from its arguments, so a bad argument fails the load naming the
    /// archetype. Career stage is never stored: archetypes use the stage conditions directly. A new condition is one entry in
    /// <see cref="Registry"/> plus its true and false test.
    /// </summary>
    public static class EventConditions
    {
        private delegate Func<EventContext, bool> Compiler(DataArgs a, CompileScope s);

        private static readonly Dictionary<string, Compiler> Registry = new Dictionary<string, Compiler>
        {
            // career stage
            ["yearsActive"] = YearsActive,
            ["gigsPlayed"] = GigsPlayed,
            ["releasedAtLeast"] = ReleasedAtLeast,
            ["playedTierAtLeast"] = PlayedTierAtLeast,
            ["fansAtLeast"] = FansAtLeast,
            // songs and records
            ["songWith"] = SongWith,
            ["has"] = Has,
            ["recordingAgeYears"] = RecordingAgeYears,
            ["unusedRecordingAgeYears"] = UnusedRecordingAgeYears,
            ["bSideOutdidASide"] = BSideOutdidASide,
            ["albumAgeYears"] = AlbumAgeYears,
            ["surpriseFavourite"] = SurpriseFavourite,
            ["reassessed"] = Reassessed,
            // fans and identity
            ["devotedAtLeast"] = DevotedAtLeast,
            ["lapsedFansIn"] = LapsedFansIn,
            ["eraCount"] = EraCount,
            ["directionFarFromPublic"] = DirectionFarFromPublic,
            ["sungBackTimes"] = SungBackTimes,
            // the world
            ["castMember"] = CastMemberIs,
            ["thread"] = ThreadIs,
            ["publicationChampion"] = PublicationChampion,
            ["stationPlaying"] = StationPlaying,
            ["venueHistory"] = VenueHistory,
            ["rosterChanged"] = RosterChanged,
            // the calendar
            ["freeDaysWithin"] = FreeDaysWithin,
            ["bookingWithin"] = BookingWithin,
            ["releaseWithin"] = ReleaseWithin,
            ["noOpenOfferOf"] = NoOpenOfferOf,
            // what triggered a simulation-driven event
            ["trigger"] = TriggerIs,
            ["sparkSize"] = SparkSize,
            ["triggerGig"] = TriggerGig,
            ["chance"] = Chance,
        };

        public static IReadOnlyCollection<string> Names => Registry.Keys;

        public static bool Has(string name) => Registry.ContainsKey(name);

        /// <summary>Compiles a condition tree. A null token means "always".</summary>
        public static ConditionNode Compile(JToken node, CompileScope scope)
        {
            if (node == null || node.Type == JTokenType.Null) return ConditionNode.Always;
            if (!(node is JObject o) || o.Count != 1)
                throw new EventDataException(scope.Where + ": a condition is an object with exactly one key (all, any, not or a condition name), got " +
                                             node.ToString(Newtonsoft.Json.Formatting.None));
            var p = o.Properties().First();
            switch (p.Name)
            {
                case "all":
                case "any":
                    if (!(p.Value is JArray arr) || arr.Count == 0) throw new EventDataException(scope.Where + ": " + p.Name + " needs a non-empty list");
                    return new ConditionNode(p.Name, arr.Select(x => Compile(x, scope)).ToList(), null, null);
                case "not":
                    return new ConditionNode("not", new List<ConditionNode> { Compile(p.Value, scope) }, null, null);
            }

            if (!Registry.TryGetValue(p.Name, out var compile))
                throw new EventDataException(scope.Where + ": unknown condition '" + p.Name + "'");
            var args = new DataArgs(p.Value, scope.Where + ", condition " + p.Name);
            var check = compile(args, scope);
            args.Done();
            return new ConditionNode(p.Name, new List<ConditionNode>(), args.Raw, check);
        }

        /// <summary>One named condition with its arguments (tests, the designer view).</summary>
        public static ConditionNode Named(string name, JObject args, CompileScope scope = null) =>
            Compile(new JObject { [name] = args ?? new JObject() }, scope ?? new CompileScope { Where = "test" });

        // ---- helpers ----

        private static (double? min, double? max) MinMax(DataArgs a)
        {
            var min = a.Double("min");
            var max = a.Double("max");
            if (min == null && max == null) throw a.Fail("needs min or max");
            if (min > max) throw a.Fail("min is above max");
            return (min, max);
        }

        private static bool In(double v, double? min, double? max) => (!min.HasValue || v >= min.Value) && (!max.HasValue || v <= max.Value);

        private static ReleaseKind? Kind(DataArgs a, string def)
        {
            var k = a.OneOf("kind", new[] { "single", "ep", "album", "any" }, def);
            switch (k)
            {
                case "single": return ReleaseKind.Single;
                case "ep": return ReleaseKind.EP;
                case "album": return ReleaseKind.Album;
                default: return null;
            }
        }

        // ---- career stage ----

        private static Func<EventContext, bool> YearsActive(DataArgs a, CompileScope s)
        {
            var (min, max) = MinMax(a);
            return ctx => In(ctx.YearsSince(ctx.State.StartedOn), min, max);
        }

        /// <summary>Gigs played to the end (cut-short ones don't count).</summary>
        private static Func<EventContext, bool> GigsPlayed(DataArgs a, CompileScope s)
        {
            var (min, max) = MinMax(a);
            return ctx => In(ctx.State.Gigs.Count(g => !g.CutShort), min, max);
        }

        private static Func<EventContext, bool> ReleasedAtLeast(DataArgs a, CompileScope s)
        {
            var kind = Kind(a, "any");
            int count = a.Int("count", 1);
            return ctx => ctx.Released.Count(r => kind == null || r.Kind == kind) >= count;
        }

        private static Func<EventContext, bool> PlayedTierAtLeast(DataArgs a, CompileScope s)
        {
            int tier = a.Int("tier") ?? throw a.Fail("needs tier");
            return ctx => ctx.State.Gigs.Any(g => !g.CutShort && (ctx.World.City.Venues.FirstOrDefault(v => v.Id == g.VenueId)?.Tier ?? 0) >= tier);
        }

        /// <summary>Fans in one scene or all; at home (who can come to gigs) or everywhere (default).</summary>
        private static Func<EventContext, bool> FansAtLeast(DataArgs a, CompileScope s)
        {
            int count = a.Int("count") ?? throw a.Fail("needs count");
            var scene = s.Scene(a, "scene");
            bool home = a.OneOf("where", new[] { "home", "everywhere" }, "everywhere") == "home";
            return ctx => ctx.State.Fans.Where(kv => scene == null || kv.Key == scene).Sum(kv => home ? kv.Value.Total : kv.Value.Everywhere) >= count;
        }

        // ---- songs and records ----

        /// <summary>The selector (a song, recording or album selector) finds something.</summary>
        private static Func<EventContext, bool> SongWith(DataArgs a, CompileScope s) =>
            SelectorFinds(a, s, SubjectKind.Song, SubjectKind.Recording, SubjectKind.Album);

        /// <summary>Any selector finds something (a historic venue, a champion publication...).</summary>
        private static Func<EventContext, bool> Has(DataArgs a, CompileScope s) => SelectorFinds(a, s);

        private static Func<EventContext, bool> SelectorFinds(DataArgs a, CompileScope s, params SubjectKind[] kinds)
        {
            var name = a.Required("selector");
            if (!EventSelectors.Has(name)) throw a.Fail("unknown selector '" + name + "'");
            if (kinds.Length > 0 && !kinds.Contains(EventSelectors.KindOf(name)))
                throw a.Fail("selector '" + name + "' picks a " + EventVocabulary.Id(EventSelectors.KindOf(name)) + ", not a song, recording or album");
            var fn = EventSelectors.Compile(name, a.Token("args"), s.At(a.Where));
            var none = new Dictionary<string, EventSubject>();
            return ctx => fn(ctx, none).Any(c => c.Weight > 0);
        }

        private static Func<EventContext, bool> RecordingAgeYears(DataArgs a, CompileScope s)
        {
            var (min, max) = MinMax(a);
            return ctx => ctx.State.Recordings.Any(r => r.IsOut(ctx.Today) && In(ctx.YearsSince(r.ReleasedOn.Value), min, max));
        }

        /// <summary>A recording never put out (not released, not on a released record), at least min years old.</summary>
        private static Func<EventContext, bool> UnusedRecordingAgeYears(DataArgs a, CompileScope s)
        {
            double min = a.Double("min") ?? throw a.Fail("needs min");
            return ctx => ctx.State.Recordings.Any(r => EventSelectors.Unused(ctx, r) && ctx.YearsSince(r.RecordedOn) >= min);
        }

        /// <summary>A single whose B-side has been listened to more than its A-side.</summary>
        private static Func<EventContext, bool> BSideOutdidASide(DataArgs a, CompileScope s) =>
            ctx => ctx.Released.Any(r => EventSelectors.BSideOutdid(ctx, r));

        private static Func<EventContext, bool> AlbumAgeYears(DataArgs a, CompileScope s)
        {
            var (min, max) = MinMax(a);
            var kind = Kind(a, "album");
            return ctx => ctx.Released.Any(r => r.Kind != ReleaseKind.Single && (kind == null || r.Kind == kind) && In(ctx.YearsSince(r.Date), min, max));
        }

        private static Func<EventContext, bool> SurpriseFavourite(DataArgs a, CompileScope s) =>
            ctx => ctx.Released.Any(r => r.Album?.SurpriseFavourite != null);

        /// <summary>A record's standing was re-judged: up (rose, or became the defining work), down, or either.</summary>
        private static Func<EventContext, bool> Reassessed(DataArgs a, CompileScope s)
        {
            var dir = a.OneOf("direction", new[] { "up", "down", "any" }, "any");
            return ctx => ctx.Released.Where(r => r.Standing?.Reassessments != null).SelectMany(r => r.Standing.Reassessments).Any(x =>
                x.Date <= ctx.Today && (dir == "up" ? x.Story == ReassessmentStory.Rose || x.Story == ReassessmentStory.Defining
                    : dir == "down" ? x.Story == ReassessmentStory.Fell
                    : x.Story != ReassessmentStory.None));
        }

        // ---- fans and identity ----

        /// <summary>Devoted fans at home (the ones a secret show admits), in one scene or all.</summary>
        private static Func<EventContext, bool> DevotedAtLeast(DataArgs a, CompileScope s)
        {
            int count = a.Int("count") ?? throw a.Fail("needs count");
            var scene = s.Scene(a, "scene");
            return ctx => ctx.State.Fans.Where(kv => scene == null || kv.Key == scene).Sum(kv => kv.Value.Devoted) >= count;
        }

        private static Func<EventContext, bool> LapsedFansIn(DataArgs a, CompileScope s)
        {
            var scene = s.Scene(a, "scene");
            int min = a.Int("min", 1);
            return ctx => ctx.State.Fans.Where(kv => scene == null || kv.Key == scene).Sum(kv => kv.Value.Lapsed + kv.Value.ElsewhereLapsed) >= min;
        }

        /// <summary>Eras so far (the first one counts).</summary>
        private static Func<EventContext, bool> EraCount(DataArgs a, CompileScope s)
        {
            int min = a.Int("min") ?? throw a.Fail("needs min");
            return ctx => ctx.State.Identity.Eras.Count(e => e != null && (!e.RecognisedOn.HasValue || e.RecognisedOn.Value <= ctx.Today)) >= min;
        }

        /// <summary>What the band makes now is at least min (attribute points, RMS) from what people know it for.</summary>
        private static Func<EventContext, bool> DirectionFarFromPublic(DataArgs a, CompileScope s)
        {
            double min = a.Double("min") ?? throw a.Fail("needs min");
            return ctx =>
            {
                var pub = ctx.State.Identity.Public;
                if (pub == null || pub.Count == 0) return false;
                var now = IdentityModel.Direction(ctx.World, ctx.State);
                return now.Count > 0 && IdentityModel.Distance(now, pub) >= min;
            };
        }

        /// <summary>A song has been sung back by a crowd at least min times.</summary>
        private static Func<EventContext, bool> SungBackTimes(DataArgs a, CompileScope s)
        {
            int min = a.Int("min") ?? throw a.Fail("needs min");
            return ctx => ctx.State.Reputation.Values.Any(r => r != null && r.TimesSungBack >= min);
        }

        // ---- the world ----

        /// <summary>
        /// A cast member around now matching every given filter: role, warmth, career step, known (has history with the band) and
        /// personality ranges (curiosity: [0.6, 1]...).
        /// </summary>
        private static Func<EventContext, bool> CastMemberIs(DataArgs a, CompileScope s)
        {
            var match = EventSelectors.CastFilter(a, s);
            return ctx => ctx.State.Cast.Any(p => p != null && match(ctx, p));
        }

        private static Func<EventContext, bool> ThreadIs(DataArgs a, CompileScope s)
        {
            var family = a.String("family");
            if (family != null && s.Data.Families.Count > 0 && s.Data.Families.All(f => f.Id != family)) throw a.Fail("unknown family '" + family + "'");
            var state = a.OneOf("state", new[] { "active", "dormant", "completed", "any" }, "active");
            int minSteps = a.Int("minSteps", 0);
            return ctx => ctx.State.Threads.Any(t => t != null && (family == null || t.Family == family) && t.Steps.Count >= minSteps &&
                                                     (state == "any" || t.State.ToString().ToLowerInvariant() == state));
        }

        /// <summary>A publication that champions the band (and hasn't soured or closed).</summary>
        private static Func<EventContext, bool> PublicationChampion(DataArgs a, CompileScope s)
        {
            var id = a.String("publication");
            return ctx => ctx.State.Press.Any(kv => (id == null || kv.Key == id) && kv.Value != null && kv.Value.Champion && kv.Value.SouredOn == null &&
                                                     !ctx.OutletClosed("publication", kv.Key));
        }

        /// <summary>A station has a song of the band on air (in one scene or any).</summary>
        private static Func<EventContext, bool> StationPlaying(DataArgs a, CompileScope s)
        {
            var scene = s.Scene(a, "scene");
            return ctx => ctx.State.Airplay.Any(x => x.OnAir && (scene == null || x.SceneId == scene));
        }

        /// <summary>
        /// The band's history with a venue: "first" (the venue of its first gig, the default) or a venue id; played at least minTimes
        /// (and at most maxTimes), and last played at least minYearsSince ago.
        /// </summary>
        private static Func<EventContext, bool> VenueHistory(DataArgs a, CompileScope s)
        {
            var venue = a.String("venue", "first");
            int min = a.Int("minTimes", 1);
            var max = a.Int("maxTimes");
            var since = a.Double("minYearsSince");
            return ctx =>
            {
                var id = venue == "first" ? EventSelectors.FirstVenueId(ctx) : venue;
                if (id == null || !ctx.State.Venues.TryGetValue(id, out var rel) || rel == null) return false;
                if (rel.TimesPlayed < min || (max.HasValue && rel.TimesPlayed > max.Value)) return false;
                return !since.HasValue || (rel.LastPlayed.HasValue && ctx.YearsSince(rel.LastPlayed.Value) >= since.Value);
            };
        }

        /// <summary>An artist in the roster changed state this game year (to the given state, or any), so returns and farewells can be news.</summary>
        private static Func<EventContext, bool> RosterChanged(DataArgs a, CompileScope s)
        {
            var to = a.OneOf("to", Enum.GetNames(typeof(ArtistState)).Select(n => n.ToLowerInvariant()));
            return ctx => ctx.State.Roster.Values.Any(r => r != null && r.ChangedYear == ctx.Today.Year && ctx.World.RealArtist(r.Key) != null &&
                                                           (to == null || r.State.ToString().ToLowerInvariant() == to));
        }

        // ---- the calendar ----

        /// <summary>At least min days in the next `days` with no booked gig and no studio day.</summary>
        private static Func<EventContext, bool> FreeDaysWithin(DataArgs a, CompileScope s)
        {
            int days = a.Int("days") ?? throw a.Fail("needs days");
            int min = a.Int("min", 1);
            return ctx =>
            {
                int free = 0;
                for (int i = 1; i <= days; i++)
                {
                    var d = ctx.Today.AddDays(i);
                    if (ctx.State.Bookings.Any(b => b.Status == BookingStatus.Booked && b.Date == d)) continue;
                    if (ctx.State.StudioSessions.Any(x => x.Covers(d))) continue;
                    free++;
                }

                return free >= min;
            };
        }

        /// <summary>A booked gig today or in the next `days`.</summary>
        private static Func<EventContext, bool> BookingWithin(DataArgs a, CompileScope s)
        {
            int days = a.Int("days") ?? throw a.Fail("needs days");
            return ctx => ctx.State.Bookings.Any(b => b.Status == BookingStatus.Booked && b.Date >= ctx.Today && b.Date <= ctx.Today.AddDays(days));
        }

        /// <summary>A release coming out in the next `days` (when: next, the default) or out in the last `days` (when: last).</summary>
        private static Func<EventContext, bool> ReleaseWithin(DataArgs a, CompileScope s)
        {
            int days = a.Int("days") ?? throw a.Fail("needs days");
            bool last = a.OneOf("when", new[] { "next", "last" }, "next") == "last";
            var kind = Kind(a, "any");
            return ctx => ctx.State.Releases.Any(r => (kind == null || r.Kind == kind) &&
                                                      (last ? r.Date <= ctx.Today && r.Date >= ctx.Today.AddDays(-days) : r.Date > ctx.Today && r.Date <= ctx.Today.AddDays(days)));
        }

        /// <summary>No open offer of this kind (or archetype; or none at all when neither is given).</summary>
        private static Func<EventContext, bool> NoOpenOfferOf(DataArgs a, CompileScope s)
        {
            var kind = a.String("kind");
            if (kind != null && !s.Tuning.Events.Windows.ContainsKey(kind)) throw a.Fail("unknown offer kind '" + kind + "'");
            var archetype = a.String("archetype");
            return ctx => !ctx.State.Offers.Any(o => o != null && o.IsOpen && (kind == null || o.Kind == kind) && (archetype == null || o.Archetype == archetype));
        }

        // ---- the trigger ----

        private static Func<EventContext, bool> TriggerIs(DataArgs a, CompileScope s)
        {
            var kind = a.OneOf("kind", EventTrigger.Kinds) ?? throw a.Fail("needs kind");
            return ctx => ctx.Trigger?.Kind == kind;
        }

        /// <summary>
        /// The gig that triggered the event: its crowd's reaction (minReaction, maxReaction, -1..1), how full it was (minFill, 0-1),
        /// played to the end (default), and whether it came from an offer (fromOffer) of a kind (offerKind).
        /// </summary>
        private static Func<EventContext, bool> TriggerGig(DataArgs a, CompileScope s)
        {
            var minReaction = a.Double("minReaction");
            var maxReaction = a.Double("maxReaction");
            var minFill = a.Double("minFill");
            var fromOffer = a.Bool("fromOffer");
            var kind = a.String("offerKind");
            if (kind != null && !s.Tuning.Events.Windows.ContainsKey(kind)) throw a.Fail("unknown offer kind '" + kind + "'");
            return ctx =>
            {
                var gig = ctx.TriggerGig;
                if (gig == null || gig.CutShort) return false;
                if (minReaction.HasValue && gig.Reaction < minReaction.Value) return false;
                if (maxReaction.HasValue && gig.Reaction > maxReaction.Value) return false;
                if (minFill.HasValue && (gig.Capacity <= 0 || gig.Attendance < minFill.Value * gig.Capacity)) return false;
                if (fromOffer == null && kind == null) return true;
                var offer = ctx.TriggerOffer;
                if (fromOffer.HasValue && (offer != null) != fromOffer.Value) return false;
                return kind == null || offer?.Kind == kind;
            };
        }

        /// <summary>A seeded roll that passes p of the time (0-1): the same answer for the same archetype, day and trigger.</summary>
        private static Func<EventContext, bool> Chance(DataArgs a, CompileScope s)
        {
            double p = a.Double("p") ?? throw a.Fail("needs p");
            if (p <= 0 || p >= 1) throw a.Fail("p " + p + " must be between 0 and 1");
            return ctx =>
            {
                var rng = Rng.For(ctx.State.Seed, "event", "chance", ctx.Archetype?.Id ?? "", ctx.Trigger?.Kind ?? "day", ctx.Trigger?.GigId ?? 0, ctx.Today.Day);
                return rng.NextDouble() < p;
            };
        }

        /// <summary>The triggering spark's size is between min and max (small, medium, large, huge).</summary>
        private static Func<EventContext, bool> SparkSize(DataArgs a, CompileScope s)
        {
            var min = a.OneOf("min", EventVocabulary.SparkSizes);
            var max = a.OneOf("max", EventVocabulary.SparkSizes);
            if (min == null && max == null) throw a.Fail("needs min or max");
            int lo = min == null ? 0 : EventVocabulary.SizeIndex(min), hi = max == null ? 3 : EventVocabulary.SizeIndex(max);
            if (lo > hi) throw a.Fail("min is above max");
            return ctx =>
            {
                if (ctx.Trigger?.Kind != "spark") return false;
                int i = EventVocabulary.SizeIndex(ctx.Trigger.Size);
                return i >= lo && i <= hi;
            };
        }
    }
}
