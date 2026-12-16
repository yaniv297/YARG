using System;
using System.Collections.Generic;
using System.IO;
using BandCareer.Sim;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace BandCareer.Save
{
    /// <summary>
    /// Upgrades older state JSON one version at a time. Adding a field with a sensible default needs no step
    /// (missing fields keep their defaults, see <see cref="StateJson.Normalize"/>). Add a step only when a
    /// field is renamed, re-shaped or needs a computed value, and bump CareerState.CurrentVersion with it.
    /// </summary>
    public sealed class StateMigrations
    {
        /// <summary>
        /// The game's migrations. None yet: v1 gained the S2 fields (Recordings, Releases, Promotions, Airplay,
        /// SceneFans.Elsewhere*, FirstSungBackDone) as plain additions, so a pre-S2 v1 save loads as it is.
        /// Register a step like: <c>.Add(1, s =&gt; s["NewName"] = s["OldName"])</c>.
        /// </summary>
        public static readonly StateMigrations Current = new StateMigrations(CareerState.CurrentVersion);

        private readonly Dictionary<int, Action<JObject>> _steps = new Dictionary<int, Action<JObject>>();

        public int Target { get; }

        public StateMigrations(int target)
        {
            Target = target;
        }

        /// <summary>Registers the step from version <paramref name="from"/> to from + 1.</summary>
        public StateMigrations Add(int from, Action<JObject> step)
        {
            if (from < 1 || from >= Target) throw new ArgumentOutOfRangeException(nameof(from), "a step must go from 1.." + (Target - 1));
            _steps.Add(from, step ?? throw new ArgumentNullException(nameof(step)));
            return this;
        }

        /// <summary>The version a state document says it is. A document without one is version 1.</summary>
        public static int VersionOf(JObject state)
        {
            var v = state["Version"];
            if (v == null || v.Type != JTokenType.Integer) return 1;
            return Math.Max(1, (int) v);
        }

        /// <summary>Upgrades in place to <see cref="Target"/>. Returns true if anything ran.</summary>
        public bool Upgrade(JObject state)
        {
            int v = VersionOf(state);
            if (v > Target) throw new SaveTooNewException("the career was saved as version " + v + ", this build knows up to " + Target);
            bool ran = false;
            for (; v < Target; v++)
            {
                if (!_steps.TryGetValue(v, out var step)) throw new InvalidOperationException("no migration from state version " + v);
                step(state);
                state["Version"] = v + 1;
                ran = true;
            }

            return ran;
        }
    }

    /// <summary>Reads and writes the State row's JSON.</summary>
    public static class StateJson
    {
        public static string Write(CareerState state) => state.ToJson();

        public static CareerState Read(string json) => Read(json, StateMigrations.Current);

        public static CareerState Read(string json, StateMigrations migrations)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("empty state", nameof(json));
            var doc = Parse(json);
            CareerState state = migrations.Upgrade(doc)
                ? CareerState.FromJson(doc.ToString(Formatting.None))
                : CareerState.FromJson(json);
            if (state == null) throw new InvalidDataException("the state JSON is empty");
            Normalize(state);
            state.Version = migrations.Target;
            return state;
        }

        /// <summary>Parses without Newtonsoft's date guessing, so text that looks like a date stays text.</summary>
        public static JObject Parse(string json)
        {
            using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
            {
                return JObject.Load(reader);
            }
        }

        /// <summary>
        /// Gives every collection a value: a field missing from an older save keeps its initializer, but an
        /// explicit null (or a hand-edited file) would trip the Sim.
        /// </summary>
        public static void Normalize(CareerState s)
        {
            s.Fans ??= new Dictionary<string, SceneFans>();
            s.Announcements ??= new List<Announcement>();
            s.TurnedAway ??= new Dictionary<string, double>();
            s.TalkFriends ??= new Dictionary<string, double>();
            s.TalkCurious ??= new Dictionary<string, double>();
            s.Keen ??= new Dictionary<string, double>();
            s.Ledger ??= new List<LedgerEntry>();
            s.Commitments ??= new List<Commitment>();
            s.Repertoire ??= new Dictionary<string, RepertoireEntry>();
            s.Bookings ??= new List<Booking>();
            s.Venues ??= new Dictionary<string, VenueRelation>();
            s.Reputation ??= new Dictionary<string, SongReputation>();
            s.Inbox ??= new List<Message>();
            s.Gigs ??= new List<GigRecord>();
            s.Recordings ??= new List<Recording>();
            s.Releases ??= new List<Release>();
            s.Promotions ??= new List<Promotion>();
            s.Airplay ??= new List<Airplay>();
            s.Projects ??= new List<AlbumProject>();
            s.StudioSessions ??= new List<StudioSession>();
            s.UsualTakes ??= new Dictionary<string, UsualTake>();
            s.Press ??= new Dictionary<string, PublicationMemory>();
            foreach (var m in s.Press.Values)
                if (m != null) m.Delayed ??= new List<DelayedReview>();
            s.Identity ??= new BandIdentity();
            s.Identity.Public ??= new Dictionary<string, double>();
            s.Identity.Eras ??= new List<Era>();
            s.Identity.Pending ??= new List<int>();
            // S4: a save from before events has none of these; they load empty.
            s.EventLog ??= new List<EventRecord>();
            s.Offers ??= new List<Offer>();
            s.Cast ??= new List<CastMember>();
            s.Threads ??= new List<EventThread>();
            s.Roster ??= new Dictionary<string, RosterArtist>();
            s.HeldSparks ??= new List<HeldSpark>();
            s.VenueClosures ??= new List<VenueClosure>();
            s.ClosedOutlets ??= new List<ClosedOutlet>();
            foreach (var e in s.EventLog)
                if (e != null)
                {
                    e.Subjects ??= new Dictionary<string, EventSubject>();
                    e.Circumstances ??= new EventCircumstances();
                    e.History ??= new List<string>();
                }

            foreach (var o in s.Offers)
                if (o != null)
                {
                    o.Conflicts ??= new List<string>();
                    o.Circumstances ??= new EventCircumstances();
                }

            foreach (var c in s.Cast)
                if (c != null)
                {
                    c.Personality ??= new Personality();
                    c.Career ??= new List<CareerStepRecord>();
                    c.Events ??= new List<int>();
                }

            foreach (var t in s.Threads)
                if (t != null)
                {
                    t.People ??= new List<int>();
                    t.Subjects ??= new List<EventSubject>();
                    t.Steps ??= new List<string>();
                    t.Events ??= new List<int>();
                }

            foreach (var r in s.Roster.Values)
                if (r != null) r.History ??= new List<ArtistStateChange>();
            foreach (var e in s.Identity.Eras)
                if (e != null)
                {
                    e.Releases ??= new List<int>();
                    e.Departures ??= new List<int>();
                }

            foreach (var r in s.Releases)
                if (r?.Standing != null)
                {
                    r.Standing.Checkpoints ??= new List<int>();
                    r.Standing.Reassessments ??= new List<Reassessment>();
                }

            foreach (var key in new List<string>(s.Fans.Keys))
            {
                if (s.Fans[key] == null) s.Fans[key] = new SceneFans();
                s.Fans[key].EraAttachment ??= new Dictionary<int, int>();
            }

            foreach (var e in s.Repertoire.Values)
            {
                if (e != null) e.Recent ??= new List<ManualResult>();
            }

            foreach (var v in s.Venues.Values)
            {
                if (v != null) v.Reached ??= new Dictionary<string, double>();
            }

            foreach (var r in s.Reputation.Values)
            {
                if (r != null) r.Scenes ??= new Dictionary<string, SceneSongMemory>();
            }

            foreach (var g in s.Gigs)
            {
                if (g == null) continue;
                g.SongKeys ??= new List<string>();
                g.Outcomes ??= new List<SlotOutcome>();
            }

            foreach (var r in s.Recordings)
            {
                if (r == null) continue;
                r.Scenes ??= new Dictionary<string, RecordingAudience>(); // T141 PendingFromAlbum, LastNewFromAlbum: missing = 0, nothing to fix
                r.WeeklyListens ??= new List<int>();
                r.Moments ??= new List<RecordingMoment>();
            }
        }
    }
}
