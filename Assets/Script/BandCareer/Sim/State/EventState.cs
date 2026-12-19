using System.Collections.Generic;
using Newtonsoft.Json;

namespace BandCareer.Sim
{
    // ---- S4 random events: what a save remembers (specs/S4-events.md "State additions"). All sparse; empty with events off. ----

    /// <summary>What or who an event is about: a kind (song, recording, album, venue, place, person, artist, scene, publication, media) and an id.</summary>
    public sealed class EventSubject
    {
        /// <summary>The <see cref="SubjectKind"/> in lower case ("song", "artist"...).</summary>
        public string Kind;
        /// <summary>Song key, recording id, release id, venue or place id, cast id, artist key, scene id, publication id or media id.</summary>
        public string Id;

        public EventSubject()
        {
        }

        public EventSubject(SubjectKind kind, string id)
        {
            Kind = EventVocabulary.Id(kind);
            Id = id;
        }

        /// <summary>"kind:id", for comparisons.</summary>
        [JsonIgnore] public string Key => Kind + ":" + Id;

        public bool Is(SubjectKind kind) => Kind == EventVocabulary.Id(kind);

        public override string ToString() => Key;

        internal EventSubject Copy() => new EventSubject { Kind = Kind, Id = Id };
    }

    /// <summary>
    /// An event's or offer's circumstances, drawn once when it's created and saved with it, so a reload never rerolls them: who,
    /// where, the crowd, and a luck seed for anything drawn later (the crowd's make-up on the night, the noise).
    /// </summary>
    public sealed class EventCircumstances
    {
        public int? PersonId;
        public string ArtistKey;
        public string VenueId;
        public string PlaceId;
        /// <summary>The crowd of a special gig (null otherwise).</summary>
        public CrowdSpec Crowd;
        public ulong LuckSeed;

        internal EventCircumstances Copy() => new EventCircumstances
        {
            PersonId = PersonId, ArtistKey = ArtistKey, VenueId = VenueId, PlaceId = PlaceId, Crowd = Crowd?.Copy(), LuckSeed = LuckSeed,
        };
    }

    /// <summary>Who comes to a special gig, replacing the venue's usual draw (T65 fills and reads it).</summary>
    public sealed class CrowdSpec
    {
        /// <summary>Scene id -> share of the crowd.</summary>
        public Dictionary<string, double> Scenes = new Dictionary<string, double>();
        /// <summary>People expected.</summary>
        public int Size;
        /// <summary>Share of the crowd who are the band's own fans (the rest are new faces).</summary>
        public double FanShare;
        /// <summary>A secret show: devoted fans only.</summary>
        public bool DevotedOnly;

        internal CrowdSpec Copy() => new CrowdSpec { Scenes = StateCopy.Dict(Scenes, x => x), Size = Size, FanShare = FanShare, DevotedOnly = DevotedOnly };
    }

    /// <summary>One event that fired. Cooldowns, one-time events and EventSim read the log; nothing else is stored for them.</summary>
    public sealed class EventRecord
    {
        public int Id;
        public string Archetype;
        public string Variant;
        public GameDate Date;
        public EventFormat Format;
        /// <summary>Slot -> subject.</summary>
        public Dictionary<string, EventSubject> Subjects = new Dictionary<string, EventSubject>();
        public int? ThreadId;
        /// <summary>The offer it made (opportunities and decisions).</summary>
        public int? OfferId;
        /// <summary>The answer (accepted, declined, expired, or a decision's option id); null for news or while open.</summary>
        public string Answer;
        public GameDate? AnsweredOn;
        /// <summary>Its own message, or null when it went to the digest.</summary>
        public int? MessageId;
        /// <summary>It goes (or went) out in an "Around the scene" digest: MessageId is the digest's once it's sent.</summary>
        public bool Digest;
        public EventCircumstances Circumstances = new EventCircumstances();
        /// <summary>Its words, filled from this career's facts when it fired (T66 refines them).</summary>
        public string Line;
        /// <summary>The slots whose histories it joins (the history consequence): a song, album, venue or person page.</summary>
        public List<string> History = new List<string>();

        internal EventRecord Copy() => new EventRecord
        {
            Id = Id, Archetype = Archetype, Variant = Variant, Date = Date, Format = Format, Subjects = StateCopy.Dict(Subjects, x => x?.Copy()),
            ThreadId = ThreadId, OfferId = OfferId, Answer = Answer, AnsweredOn = AnsweredOn, MessageId = MessageId, Digest = Digest,
            Circumstances = Circumstances?.Copy(), Line = Line, History = StateCopy.List(History, x => x),
        };
    }

    public enum OfferStatus
    {
        Open,
        Accepted,
        Declined,
        Expired,
        /// <summary>Accepted, then cancelled by the band (a let-down with the person who offered it).</summary>
        Cancelled,
    }

    /// <summary>An opportunity or decision waiting for (or given) an answer.</summary>
    public sealed class Offer
    {
        public int Id;
        public int EventId;
        public string Archetype;
        /// <summary>The kind (events.windows key): supportSlot, radioSession, releaseIdea, decision...</summary>
        public string Kind;
        public int? PersonId;
        public string ArtistKey;
        /// <summary>Open from Opens until Closes (inclusive).</summary>
        public GameDate Opens;
        public GameDate Closes;
        /// <summary>A special gig's date; null for a release idea or a decision.</summary>
        public GameDate? GigDate;
        public SpecialGig Special;
        /// <summary>A release idea (no date): the player still does it through the normal commands.</summary>
        public ReleaseIdea Idea;
        /// <summary>What it would clash with when it was offered, in plain words. Checked again on accepting.</summary>
        public List<string> Conflicts = new List<string>();
        public OfferStatus Status;
        public GameDate? AnsweredOn;
        /// <summary>The booking an accepted special gig became.</summary>
        public int? BookingId;
        /// <summary>For a cancelled one: the days of notice given before the gig.</summary>
        public int? NoticeDays;
        public EventCircumstances Circumstances = new EventCircumstances();

        [JsonIgnore] public bool IsOpen => Status == OfferStatus.Open;

        internal Offer Copy() => new Offer
        {
            Id = Id, EventId = EventId, Archetype = Archetype, Kind = Kind, PersonId = PersonId, ArtistKey = ArtistKey, Opens = Opens, Closes = Closes,
            GigDate = GigDate, Special = Special?.Copy(), Idea = Idea?.Copy(), Conflicts = StateCopy.List(Conflicts, x => x), Status = Status,
            AnsweredOn = AnsweredOn, BookingId = BookingId, NoticeDays = NoticeDays, Circumstances = Circumstances?.Copy(),
        };
    }

    /// <summary>An S2/S3 action an event opens for the player (promote a B-side, release an unused recording...).</summary>
    public sealed class ReleaseIdea
    {
        /// <summary>One of <see cref="EventVocabulary.ReleaseIdeas"/>.</summary>
        public string Kind;
        public int? RecordingId;
        public int? ReleaseId;

        internal ReleaseIdea Copy() => new ReleaseIdea { Kind = Kind, RecordingId = RecordingId, ReleaseId = ReleaseId };
    }

    /// <summary>A booking from an event: the normal gig rules with its own crowd, set length, fee and costs (T65).</summary>
    public sealed class SpecialGig
    {
        /// <summary>The offer kind (supportSlot, secretShow, radioSession...).</summary>
        public string Kind;
        /// <summary>A place from the city's places list, when it isn't at a venue (the booking's VenueId then stays null).</summary>
        public string PlaceId;
        public CrowdSpec Crowd;
        public int SetMinutes;
        public int Fee;
        public int Costs;
        /// <summary>An optional setlist request; ignoring it costs nothing.</summary>
        public SetlistRequest Request;
        /// <summary>A brief id (<see cref="EventVocabulary.Briefs"/>): shifts the crowd's taste for the night, never an objective.</summary>
        public string Brief;
        /// <summary>For a brief about one record or one era.</summary>
        public int? BriefReleaseId;
        public int? BriefEraId;
        public int? OfferId;

        internal SpecialGig Copy() => new SpecialGig
        {
            Kind = Kind, PlaceId = PlaceId, Crowd = Crowd?.Copy(), SetMinutes = SetMinutes, Fee = Fee, Costs = Costs, Request = Request?.Copy(),
            Brief = Brief, BriefReleaseId = BriefReleaseId, BriefEraId = BriefEraId, OfferId = OfferId,
        };
    }

    /// <summary>A song (by key; it may not be adopted yet), a record in full, or the first setlist ever played.</summary>
    public sealed class SetlistRequest
    {
        /// <summary>song, album or firstSetlist.</summary>
        public string Kind;
        public List<string> SongKeys = new List<string>();
        public int? ReleaseId;

        internal SetlistRequest Copy() => new SetlistRequest { Kind = Kind, SongKeys = StateCopy.List(SongKeys, x => x), ReleaseId = ReleaseId };
    }

    /// <summary>A recurring made-up person (T59), each 0-1.</summary>
    public sealed class Personality
    {
        /// <summary>Conservative 0 .. adventurous 1.</summary>
        public double Curiosity;
        public double Risk;
        /// <summary>Local 0 .. industry figure 1. Rises with career steps.</summary>
        public double Influence;
        public double Loyalty;
        /// <summary>Commercial 0 .. artist-minded 1.</summary>
        public double WorkingStyle;

        public double Trait(string name)
        {
            switch (name)
            {
                case "curiosity": return Curiosity;
                case "risk": return Risk;
                case "influence": return Influence;
                case "loyalty": return Loyalty;
                case "workingStyle": return WorkingStyle;
                default: throw new KeyNotFoundException("trait " + name);
            }
        }

        internal Personality Copy() => new Personality { Curiosity = Curiosity, Risk = Risk, Influence = Influence, Loyalty = Loyalty, WorkingStyle = WorkingStyle };
    }

    /// <summary>One of the save's 15-25 recurring made-up people (presenter, promoter, critic, curator, fellow band...).</summary>
    public sealed class CastMember
    {
        public int Id;
        /// <summary>A local scene person's cast.json key (they were there from the start); null for someone met through an event.</summary>
        public string Key;
        /// <summary>A cast.json role id.</summary>
        public string Role;
        public string Name;
        public Personality Personality = new Personality();
        /// <summary>Index on the role's career ladder.</summary>
        public int Step;
        public List<CareerStepRecord> Career = new List<CareerStepRecord>();
        /// <summary>publication, station, venue or place, and its id (a critic's publication, a presenter's station scene...).</summary>
        public string LinkedKind;
        public string LinkedId;
        /// <summary>A fellow band's scene and size (venue tier), the S8 hook; null and 0 for people.</summary>
        public string Scene;
        public int Size;
        public GameDate MetOn;
        /// <summary>Their yearly career date (day of the year, seeded).</summary>
        public int StepDay;
        /// <summary>Away from the scene until this date (null = around).</summary>
        public GameDate? AwayUntil;
        /// <summary>The band's history with them: event ids.</summary>
        public List<int> Events = new List<int>();
        /// <summary>How they feel about the band. Moves with how things went, never with a decline.</summary>
        public double Warmth;
        /// <summary>Accepted offers the band cancelled.</summary>
        public int LetDowns;
        /// <summary>When the player last asked them something (the local bands page).</summary>
        public GameDate? AskedOn;

        internal CastMember Copy() => new CastMember
        {
            Id = Id, Key = Key, Role = Role, Name = Name, Personality = Personality?.Copy(), Step = Step, Career = StateCopy.List(Career, x => x?.Copy()),
            LinkedKind = LinkedKind, LinkedId = LinkedId, Scene = Scene, Size = Size, MetOn = MetOn, StepDay = StepDay, AwayUntil = AwayUntil,
            Events = StateCopy.List(Events, x => x), Warmth = Warmth, LetDowns = LetDowns, AskedOn = AskedOn,
        };
    }

    public sealed class CareerStepRecord
    {
        public GameDate Date;
        /// <summary>The ladder step taken (or kept).</summary>
        public int Step;
        /// <summary>They left the scene for a while.</summary>
        public bool Left;
        /// <summary>A critic's new publication, a presenter's new station...</summary>
        public string LinkedId;

        internal CareerStepRecord Copy() => new CareerStepRecord { Date = Date, Step = Step, Left = Left, LinkedId = LinkedId };
    }

    public enum ThreadState
    {
        Active,
        Dormant,
        Completed,
    }

    /// <summary>The events of one story (T60). Never deleted; no step is ever required.</summary>
    public sealed class EventThread
    {
        public int Id;
        /// <summary>A family id from events.json, or null for a loose thread.</summary>
        public string Family;
        public List<int> People = new List<int>();
        public List<EventSubject> Subjects = new List<EventSubject>();
        public ThreadState State;
        /// <summary>Archetype ids of the steps taken, in order.</summary>
        public List<string> Steps = new List<string>();
        public List<int> Events = new List<int>();
        public GameDate StartedOn;
        public GameDate LastActivity;

        internal EventThread Copy() => new EventThread
        {
            Id = Id, Family = Family, People = StateCopy.List(People, x => x), Subjects = StateCopy.List(Subjects, x => x?.Copy()), State = State,
            Steps = StateCopy.List(Steps, x => x), Events = StateCopy.List(Events, x => x), StartedOn = StartedOn, LastActivity = LastActivity,
        };
    }

    /// <summary>A real artist's light career state in this save (T63). Active = every state but Inactive.</summary>
    public enum ArtistState
    {
        Emerging,
        Established,
        Major,
        Legendary,
        Inactive,
        Returning,
    }

    /// <summary>One artist in the save's active roster.</summary>
    public sealed class RosterArtist
    {
        /// <summary>real_artists.json key.</summary>
        public string Key;
        public string Name;
        public ArtistState State;
        /// <summary>The game year (GameDate.Year) it last changed.</summary>
        public int ChangedYear;
        public List<ArtistStateChange> History = new List<ArtistStateChange>();

        [JsonIgnore] public bool Active => State != ArtistState.Inactive;

        internal RosterArtist Copy() => new RosterArtist
        {
            Key = Key, Name = Name, State = State, ChangedYear = ChangedYear, History = StateCopy.List(History, x => x?.Copy()),
        };
    }

    public sealed class ArtistStateChange
    {
        public int Year;
        public ArtistState State;

        internal ArtistStateChange Copy() => new ArtistStateChange { Year = Year, State = State };
    }

    /// <summary>A spark whose contacts wait on a decision (the shorter edit): delivered on the Monday after accepting, dropped otherwise.</summary>
    public sealed class HeldSpark
    {
        public int RecordingId;
        public string SceneId;
        /// <summary>The contacts the spark would have added (its size).</summary>
        public double Size;
        public GameDate Date;
        public int? OfferId;
        public int? EventId;

        internal HeldSpark Copy() => new HeldSpark { RecordingId = RecordingId, SceneId = SceneId, Size = Size, Date = Date, OfferId = OfferId, EventId = EventId };
    }

    public enum ClosureKind
    {
        /// <summary>Renovation or another made-up reason; it reopens.</summary>
        Temporary,
        /// <summary>After a farewell night (a historic venue): closed for good in this save.</summary>
        Farewell,
        /// <summary>The very rare permanent closure.</summary>
        Permanent,
    }

    /// <summary>A venue closed in this save, for a while or for good. Its history stays.</summary>
    public sealed class VenueClosure
    {
        public string VenueId;
        public GameDate From;
        /// <summary>Null = closed for good.</summary>
        public GameDate? ReopensOn;
        public ClosureKind Kind;
        /// <summary>A made-up reason, for words.</summary>
        public string Reason;
        public int? EventId;

        public bool ClosedOn(GameDate d) => d >= From && (!ReopensOn.HasValue || d < ReopensOn.Value);

        internal VenueClosure Copy() => new VenueClosure { VenueId = VenueId, From = From, ReopensOn = ReopensOn, Kind = Kind, Reason = Reason, EventId = EventId };
    }

    /// <summary>A publication, radio show or station, or festival that closed in this save ("the world moves on").</summary>
    public sealed class ClosedOutlet
    {
        /// <summary>publication, show, station or festival.</summary>
        public string Kind;
        public string Id;
        public GameDate On;
        public int? EventId;

        internal ClosedOutlet Copy() => new ClosedOutlet { Kind = Kind, Id = Id, On = On, EventId = EventId };
    }
}
