using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// What a simulation-driven event reacts to (a spark, a station's add, a gig, the week). Conditions such as sparkSize and
    /// selectors such as triggerRecording read it; null for conditional and world events.
    /// </summary>
    public sealed class EventTrigger
    {
        public static readonly string[] Kinds = { "spark", "radio", "gig", "week", "review", "reassessment" };

        public string Kind;
        public int? RecordingId;
        public string SceneId;
        /// <summary>small, medium, large or huge (sparks).</summary>
        public string Size;
        public int? GigId;
        public int? ReleaseId;
        public string PublicationId;
        /// <summary>A spark's contacts (what it adds to the recording's pending exposure).</summary>
        public double Contacts;
    }

    /// <summary>
    /// Everything a condition or selector may read: the world, the state (never changed), the archetype being checked and the
    /// trigger. Conditions only read; the engine owns the state.
    /// </summary>
    public sealed class EventContext
    {
        public World World { get; }
        public CareerState State { get; }
        public EventTrigger Trigger { get; }
        /// <summary>The archetype being checked (selectors read its tone, e.g. the media rule).</summary>
        public EventArchetype Archetype { get; internal set; }

        private List<RealArtistDef> _active;
        private HashSet<string> _recent;

        public EventContext(World world, CareerState state, EventTrigger trigger = null)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            State = state ?? throw new ArgumentNullException(nameof(state));
            Trigger = trigger;
        }

        public GameDate Today => State.Today;
        public Tuning Tuning => World.Tuning;

        /// <summary>Years from a date to today (365-day years).</summary>
        public double YearsSince(GameDate d) => (Today.Day - d.Day) / 365.0;

        /// <summary>The library entry behind a song key: the repertoire's copy, else the library's.</summary>
        public LibrarySong Song(string key) =>
            key != null && State.Repertoire.TryGetValue(key, out var e) && e.Song != null ? e.Song : World.Songs?.Song(key);

        /// <summary>The gig that triggered a gig-driven event, or null.</summary>
        public GigRecord TriggerGig => Trigger?.GigId == null ? null : State.Gigs.FirstOrDefault(g => g.Id == Trigger.GigId.Value);

        /// <summary>The offer whose booking the triggering gig was (a support slot, a band night), or null.</summary>
        public Offer TriggerOffer
        {
            get
            {
                var gig = TriggerGig;
                return gig == null ? null : State.Offers.FirstOrDefault(o => o != null && o.BookingId == gig.BookingId);
            }
        }

        public Recording Recording(int id) => State.Recordings.FirstOrDefault(r => r.Id == id);
        public Release Release(int id) => State.Releases.FirstOrDefault(r => r.Id == id);

        /// <summary>Releases already out.</summary>
        public IEnumerable<Release> Released => State.Releases.Where(r => r.Date <= Today);

        /// <summary>The recordings on a release (A-side and B-side, or the tracks).</summary>
        public IEnumerable<Recording> RecordingsOf(Release r)
        {
            var ids = r.Tracks != null && r.Tracks.Count > 0 ? r.Tracks.ToList() : new List<int> { r.ASide };
            if (r.BSide.HasValue && !ids.Contains(r.BSide.Value)) ids.Add(r.BSide.Value);
            return ids.Select(Recording).Where(x => x != null);
        }

        /// <summary>Real artists named by events: the save's roster, every state but inactive, that real_artists.json knows.</summary>
        public IReadOnlyList<RealArtistDef> ActiveArtists
        {
            get
            {
                if (_active != null) return _active;
                _active = State.Roster.Values.Where(r => r != null && r.Active).OrderBy(r => r.Key, StringComparer.Ordinal)
                    .Select(r => World.RealArtist(r.Key)).Where(a => a != null).ToList();
                return _active;
            }
        }

        public RosterArtist RosterEntry(string key) => key != null && State.Roster.TryGetValue(key, out var r) ? r : null;

        /// <summary>Open on this day (not closed in this save).</summary>
        public bool VenueOpen(string venueId) => !State.VenueClosures.Any(c => c.VenueId == venueId && c.ClosedOn(Today));

        public bool OutletClosed(string kind, string id) => State.ClosedOutlets.Any(c => c.Kind == kind && c.Id == id && c.On <= Today);

        /// <summary>Used by an event in the last events.recentSubjectDays: selectors lean away from it.</summary>
        public bool UsedRecently(EventSubject s)
        {
            if (_recent == null)
            {
                var since = Today.AddDays(-Tuning.Events.RecentSubjectDays);
                _recent = new HashSet<string>(State.EventLog.Where(e => e != null && e.Date >= since && e.Subjects != null)
                    .SelectMany(e => e.Subjects.Values).Where(x => x != null).Select(x => x.Key));
            }

            return _recent.Contains(s.Key);
        }
    }

    /// <summary>A possible subject with its weight. Selectors return them in a fixed order, so seeded picks are repeatable.</summary>
    public sealed class SubjectCandidate
    {
        public EventSubject Subject;
        public double Weight;

        public SubjectCandidate(EventSubject subject, double weight)
        {
            Subject = subject;
            Weight = weight;
        }
    }

    /// <summary>A compiled selector: its candidates given the subjects already picked for earlier slots.</summary>
    public delegate IEnumerable<SubjectCandidate> SelectorFn(EventContext ctx, IReadOnlyDictionary<string, EventSubject> chosen);

    /// <summary>What a condition or selector may refer to while it's compiled: known ids and the slots picked before it.</summary>
    public sealed class CompileScope
    {
        public IReadOnlyCollection<string> SceneIds = new List<string>();
        public IReadOnlyCollection<string> AttributeIds = new List<string>();
        public EventsData Data = EventsData.Empty;
        public CastData Cast = CastData.Empty;
        public Tuning Tuning = new Tuning();
        /// <summary>Slots picked before this point (empty for an archetype's own conditions, which run first).</summary>
        public Dictionary<string, SubjectKind> Slots = new Dictionary<string, SubjectKind>();
        /// <summary>The archetype being compiled, or null (a test compiling one condition).</summary>
        public EventArchetype Archetype;
        public string Where = "";

        public CompileScope At(string where)
        {
            var c = (CompileScope) MemberwiseClone();
            c.Where = where;
            return c;
        }

        public string Scene(DataArgs a, string key, bool required = false)
        {
            var id = required ? a.Required(key) : a.String(key);
            if (id != null && SceneIds.Count > 0 && !SceneIds.Contains(id)) throw a.Fail("unknown scene '" + id + "'");
            return id;
        }

        /// <summary>A slot name that must already be picked and be one of the kinds.</summary>
        public string Slot(DataArgs a, string key, params SubjectKind[] kinds)
        {
            var slot = a.String(key);
            if (slot == null) return null;
            if (!Slots.TryGetValue(slot, out var k)) throw a.Fail(key + " names slot '" + slot + "', which isn't picked before it");
            if (kinds.Length > 0 && !kinds.Contains(k)) throw a.Fail(key + " slot '" + slot + "' is a " + EventVocabulary.Id(k) + ", not " + string.Join(" or ", kinds.Select(EventVocabulary.Id)));
            return slot;
        }

        public string Role(DataArgs a, string key, bool required = false)
        {
            var id = required ? a.Required(key) : a.String(key);
            if (id != null && Cast.Roles.Count > 0 && !Cast.HasRole(id)) throw a.Fail("unknown cast role '" + id + "'");
            return id;
        }
    }

    /// <summary>
    /// A condition tree from events.json: <c>{ "all": [...] }</c>, <c>{ "any": [...] }</c>, <c>{ "not": node }</c>, or one named
    /// condition <c>{ "gigsPlayed": { "min": 4 } }</c>. Compiled once at load (EventConditions.Compile); evaluating only reads.
    /// </summary>
    public sealed class ConditionNode
    {
        /// <summary>No conditions: always true.</summary>
        public static readonly ConditionNode Always = new ConditionNode("all", new List<ConditionNode>(), null, null);

        /// <summary>all, any, not, or a condition name.</summary>
        public string Op { get; }
        public IReadOnlyList<ConditionNode> Children { get; }
        public JObject Args { get; }
        private readonly Func<EventContext, bool> _check;

        internal ConditionNode(string op, IReadOnlyList<ConditionNode> children, JObject args, Func<EventContext, bool> check)
        {
            Op = op;
            Children = children ?? new List<ConditionNode>();
            Args = args;
            _check = check;
        }

        public bool Evaluate(EventContext ctx)
        {
            switch (Op)
            {
                case "all": return Children.All(c => c.Evaluate(ctx));
                case "any": return Children.Any(c => c.Evaluate(ctx));
                case "not": return !Children[0].Evaluate(ctx);
                default: return _check(ctx);
            }
        }

        /// <summary>Every named condition in the tree.</summary>
        public IEnumerable<string> Names() =>
            Op == "all" || Op == "any" || Op == "not" ? Children.SelectMany(c => c.Names()) : new[] { Op };

        public override string ToString()
        {
            switch (Op)
            {
                case "all": return Children.Count == 0 ? "always" : "all(" + string.Join(", ", Children) + ")";
                case "any": return "any(" + string.Join(", ", Children) + ")";
                case "not": return "not(" + Children[0] + ")";
                default: return Op + (Args == null || !Args.HasValues ? "" : Args.ToString(Newtonsoft.Json.Formatting.None));
            }
        }
    }
}
