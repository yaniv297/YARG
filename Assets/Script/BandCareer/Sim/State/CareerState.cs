using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace BandCareer.Sim
{
    /// <summary>
    /// Everything that changes during one band's career. Plain data: the Sim serializes it (versioned JSON)
    /// and the game stores it. Commands never mutate the state they're given; they return a new one.
    /// </summary>
    public sealed partial class CareerState
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public string BandName;
        public ulong Seed;
        public string CityId;
        public GameDate StartedOn;
        public GameDate Today;
        public int Funds;
        /// <summary>Short-term heat, 0..1. Fades weekly. Brings curious locals.</summary>
        public double Buzz;
        /// <summary>Whole gigs simulated one after another, with no song played for real. Any gig with a played song resets it.</summary>
        public int SimulatedInARow;
        /// <summary>Gigs that friends and family have come to so far (their turnout fades after a few).</summary>
        public int FriendsGigs;
        /// <summary>When the band had T-shirts made, or null when it has none to sell.</summary>
        public GameDate? ShirtsMadeOn;
        public GameDate? LastGigDate;
        public bool FirstSellOutDone;
        /// <summary>The first gig where a crowd sang back a released song has happened (S2 milestone, once per career).</summary>
        public bool FirstSungBackDone;
        /// <summary>After repeated bad gigs, word gets round: venues are warier and locals stay away until this date.</summary>
        public GameDate? LiveRepDamagedUntil;
        public int NextId = 1;
        /// <summary>
        /// S4: ids for everything the event engine makes (events, offers, people, threads, their messages and special gig bookings)
        /// come from their own counter, far above the band's own, so switching events on never shifts the ids (and with them the
        /// seeded streams) of recordings, releases, gigs or anything else.
        /// </summary>
        public int NextEventId = FirstEventId;
        /// <summary>MONEY T127: ledger and commitment ids, apart from every other id so the rest of the career never shifts.</summary>
        public int NextMoneyId = 1;

        public const int FirstEventId = 1000000000;

        /// <summary>scene id -> the band's fans with that scene's taste. No entry = nobody there knows the band.</summary>
        public Dictionary<string, SceneFans> Fans = new Dictionary<string, SceneFans>();
        /// <summary>song key -> entry. Never shrinks.</summary>
        public Dictionary<string, RepertoireEntry> Repertoire = new Dictionary<string, RepertoireEntry>();
        public List<Booking> Bookings = new List<Booking>();
        /// <summary>venue id -> the band's history with it.</summary>
        public Dictionary<string, VenueRelation> Venues = new Dictionary<string, VenueRelation>();
        /// <summary>song key -> reputation. Per-scene memory only where the song was actually heard.</summary>
        public Dictionary<string, SongReputation> Reputation = new Dictionary<string, SongReputation>();
        public List<Message> Inbox = new List<Message>();
        public List<GigRecord> Gigs = new List<GigRecord>();
        public List<Recording> Recordings = new List<Recording>();
        public List<Release> Releases = new List<Release>();
        public List<Promotion> Promotions = new List<Promotion>();
        /// <summary>The band's music videos, one to a song at most. A video stays for good.</summary>
        public List<MusicVideo> Videos = new List<MusicVideo>();
        public MusicWorldState MusicWorld = new MusicWorldState();
        /// <summary>City id, then scene id: how many of the band's fans live in that city, not at home. Part of Fans, not on top.</summary>
        public Dictionary<string, Dictionary<string, double>> FansAway = new Dictionary<string, Dictionary<string, double>>();
        public List<Airplay> Airplay = new List<Airplay>();
        /// <summary>EP and album projects, in progress or done (S3).</summary>
        public List<AlbumProject> Projects = new List<AlbumProject>();
        /// <summary>MONEY T127: every money movement (funds = their sum) and the money set aside for confirmed costs.</summary>
        public List<LedgerEntry> Ledger = new List<LedgerEntry>();
        public List<Commitment> Commitments = new List<Commitment>();
        /// <summary>MONEY T132: the money milestones already told (MilestoneKinds), each once.</summary>
        public List<string> Milestones = new List<string>();
        /// <summary>PACKED T97: scene id -> people turned away at the door lately (keener to come next time; fades weekly).</summary>
        public Dictionary<string, double> TurnedAway = new Dictionary<string, double>();
        /// <summary>T136: scene id -> friends of fans, and curious newcomers, who heard about the band and may come soon. Fade weekly.</summary>
        public Dictionary<string, double> TalkFriends = new Dictionary<string, double>();
        public Dictionary<string, double> TalkCurious = new Dictionary<string, double>();
        /// <summary>T137: scene id -> how many of the casual fans were won at a gig lately and are still keen. Fades weekly.</summary>
        public Dictionary<string, double> Keen = new Dictionary<string, double>();
        /// <summary>FANS T92: announced albums and tours, oldest first.</summary>
        public List<Announcement> Announcements = new List<Announcement>();
        /// <summary>Studio sessions that recorded something, singles and album sessions: their days (the header strip's STUDIO).</summary>
        public List<StudioSession> StudioSessions = new List<StudioSession>();
        /// <summary>The road: tours the band has booked, as a whole (its dates are ordinary bookings carrying the tour's id).</summary>
        public List<Tour> Tours = new List<Tour>();
        /// <summary>The road: invitations from promoters in other cities and support slots on bigger acts' tours.</summary>
        public List<RoadOffer> RoadOffers = new List<RoadOffer>();
        /// <summary>The road: the band asking real acts for a support slot, and their answers.</summary>
        public List<ActAsk> ActAsks = new List<ActAsk>();
        /// <summary>The road: city id -> how well it knows the band as a live act, 0 to 1.</summary>
        public Dictionary<string, double> LiveStanding = new Dictionary<string, double>();
        /// <summary>Festivals: the band's applications, and every appearance (kept for good, with the poster as it was).</summary>
        public List<FestivalApplication> FestivalApplications = new List<FestivalApplication>();
        public List<FestivalAppearance> FestivalHistory = new List<FestivalAppearance>();
        /// <summary>
        /// song key -> the band's usual take, drawn before a studio session and fixed (no reroll on reload or on a later
        /// session). Dropped once the song is recorded.
        /// </summary>
        public Dictionary<string, UsualTake> UsualTakes = new Dictionary<string, UsualTake>();
        /// <summary>publication id -> its memory of the band (S3). Sparse: only publications that have considered a record.</summary>
        public Dictionary<string, PublicationMemory> Press = new Dictionary<string, PublicationMemory>();
        /// <summary>The band's public identity and its eras (S3). Empty until filled by the identity rules (T45).</summary>
        public BandIdentity Identity = new BandIdentity();

        // ---- S4 random events (specs/S4-events.md "State additions"). All sparse: empty with events off. ----
        /// <summary>Every event that fired, oldest first. Cooldowns, one-time events and EventSim read it.</summary>
        public List<EventRecord> EventLog = new List<EventRecord>();
        /// <summary>Open and answered offers (opportunities and decisions).</summary>
        public List<Offer> Offers = new List<Offer>();
        /// <summary>The save's recurring made-up people, created when an event first needs their role.</summary>
        public List<CastMember> Cast = new List<CastMember>();
        public List<EventThread> Threads = new List<EventThread>();
        /// <summary>artist key -> the save's active roster of real artists and their career states (T63).</summary>
        public Dictionary<string, RosterArtist> Roster = new Dictionary<string, RosterArtist>();
        /// <summary>Sparks waiting on a decision.</summary>
        public List<HeldSpark> HeldSparks = new List<HeldSpark>();
        /// <summary>Venues closed in this save, for a while (with a reopening date) or for good.</summary>
        public List<VenueClosure> VenueClosures = new List<VenueClosure>();
        /// <summary>Publications, shows, stations and festivals closed in this save.</summary>
        public List<ClosedOutlet> ClosedOutlets = new List<ClosedOutlet>();
        /// <summary>T175: achievements earned, and the facts behind them kept over time.</summary>
        public AchievementState Achievements = new AchievementState();

        public int TakeId() => NextId++;

        public int TakeEventId() => NextEventId++;
        public int TakeMoneyId() => NextMoneyId++;

        public string ToJson() => JsonConvert.SerializeObject(this, Formatting.None);

        public static CareerState FromJson(string json) => JsonConvert.DeserializeObject<CareerState>(json);

        /// <summary>
        /// Deep copy, so a command can change its copy freely. Hand-written (CareerState.Copy.cs) and equal to
        /// FromJson(ToJson()); the Foundation copy tests fail if a new field isn't copied.
        /// </summary>
        public CareerState Clone() => Copy();

        public SceneFans FansIn(string sceneId)
        {
            if (!Fans.TryGetValue(sceneId, out var f))
            {
                f = new SceneFans();
                Fans[sceneId] = f;
            }

            return f;
        }

        public VenueRelation VenueWith(string venueId)
        {
            if (!Venues.TryGetValue(venueId, out var v))
            {
                v = new VenueRelation();
                Venues[venueId] = v;
            }

            return v;
        }

        public SongReputation ReputationOf(string songKey)
        {
            if (!Reputation.TryGetValue(songKey, out var r))
            {
                r = new SongReputation();
                Reputation[songKey] = r;
            }

            return r;
        }
    }

    /// <summary>
    /// One scene's fans (FANS-devotion, T87). Three tiers, casual, established and devoted, each engaged or dormant, in London
    /// (the ones who can come to gigs) and elsewhere. Outside the tiers: alienated (Lapsed: heard a new direction and didn't
    /// connect; music closer to what they loved brings them back) and lost (moved on; only rediscovering the band brings them
    /// back). The original fields keep their names: Casual and Devoted are London's engaged casual and devoted fans.
    /// </summary>
    public sealed class SceneFans
    {
        /// <summary>London, engaged.</summary>
        public int Devoted;
        public int Casual;
        public int Established;
        /// <summary>London, dormant: still fans, not engaging lately.</summary>
        public int DevotedDormant;
        public int EstablishedDormant;
        public int CasualDormant;
        /// <summary>Fans who don't live in London, engaged. They don't come to London gigs (touring later).</summary>
        public int ElsewhereDevoted;
        public int ElsewhereCasual;
        public int ElsewhereEstablished;
        /// <summary>Elsewhere, dormant.</summary>
        public int ElsewhereDevotedDormant;
        public int ElsewhereEstablishedDormant;
        public int ElsewhereCasualDormant;
        /// <summary>
        /// Alienated fans (S3 "lapsed", FANS "alienated"): drifted away over a change of sound, London and elsewhere. Not fans
        /// any more (in no total), but kept so music closer to what they loved can win them back.
        /// </summary>
        public int Lapsed;
        public int ElsewhereLapsed;
        /// <summary>Lost fans: moved on (in no total). Only discovering the band again brings them back.</summary>
        public int Lost;
        public int ElsewhereLost;
        /// <summary>
        /// Era id -> fans (London and elsewhere) attached to that era. Overlapping: one fan can love several eras, so these are
        /// never added together as people.
        /// </summary>
        public Dictionary<int, int> EraAttachment = new Dictionary<int, int>();
        /// <summary>
        /// T174: of the fans elsewhere, the share living in the home country (outside the home city): won by domestic campaigns,
        /// the home stations and word of mouth from fans at home. The rest are spread over the world by where the scene's
        /// listeners live. 0 in saves from before T174 (all spread, as then).
        /// </summary>
        public double HomeShare;

        /// <summary>T174: adds fans elsewhere, this many of them in the home country, keeping HomeShare right.</summary>
        public void PlaceElsewhere(int added, double home)
        {
            if (added <= 0) return;
            int before = Math.Max(0, ElsewhereTotal - added);
            HomeShare = Math.Max(0, Math.Min(1, (HomeShare * before + Math.Max(0, Math.Min(added, home))) / (before + added)));
        }

        /// <summary>London fans, engaged and dormant: the ones who can come to gigs.</summary>
        [JsonIgnore] public int Total => Devoted + Established + Casual + DevotedDormant + EstablishedDormant + CasualDormant;
        [JsonIgnore] public int ElsewhereTotal =>
            ElsewhereDevoted + ElsewhereEstablished + ElsewhereCasual + ElsewhereDevotedDormant + ElsewhereEstablishedDormant + ElsewhereCasualDormant;
        /// <summary>Every fan, unique people (era attachment never counts here).</summary>
        [JsonIgnore] public int Everywhere => Total + ElsewhereTotal;
        [JsonIgnore] public int AllDevoted => Devoted + DevotedDormant + ElsewhereDevoted + ElsewhereDevotedDormant;
        [JsonIgnore] public int AllEstablished => Established + EstablishedDormant + ElsewhereEstablished + ElsewhereEstablishedDormant;
        [JsonIgnore] public int AllDormant => DevotedDormant + EstablishedDormant + CasualDormant + ElsewhereDevotedDormant + ElsewhereEstablishedDormant + ElsewhereCasualDormant;

        internal SceneFans Copy() => new SceneFans
        {
            Devoted = Devoted, Casual = Casual, Established = Established,
            DevotedDormant = DevotedDormant, EstablishedDormant = EstablishedDormant, CasualDormant = CasualDormant,
            ElsewhereDevoted = ElsewhereDevoted, ElsewhereCasual = ElsewhereCasual, ElsewhereEstablished = ElsewhereEstablished,
            ElsewhereDevotedDormant = ElsewhereDevotedDormant, ElsewhereEstablishedDormant = ElsewhereEstablishedDormant,
            ElsewhereCasualDormant = ElsewhereCasualDormant, HomeShare = HomeShare,
            Lapsed = Lapsed, ElsewhereLapsed = ElsewhereLapsed, Lost = Lost, ElsewhereLost = ElsewhereLost,
            EraAttachment = EraAttachment == null ? new Dictionary<int, int>() : new Dictionary<int, int>(EraAttachment),
        };
    }

    public enum AnnouncementKind { Album, Tour }

    /// <summary>
    /// FANS-devotion T92: an announced album (tied to its project) or tour. Wakes dormant fans in proportion to ordinary and
    /// pent-up anticipation when made; boosts the first weeks of the album, or ticket demand until the tour's first gigs.
    /// Fulfilled when the album comes out or the band plays; expires if nothing comes.
    /// </summary>
    public sealed class Announcement
    {
        public int Id;
        public AnnouncementKind Kind;
        /// <summary>The album project it announces (Album only).</summary>
        public int? ProjectId;
        public GameDate Date;
        public GameDate ExpiresOn;
        public GameDate? FulfilledOn;
        public bool Expired;
        /// <summary>The pent-up anticipation it found (0..pentUpMax, the strongest scene), which drives its boost.</summary>
        public double PentUp;
        /// <summary>Dormant fans it woke.</summary>
        public int Woken;

        internal Announcement Copy() => new Announcement
        {
            Id = Id, Kind = Kind, ProjectId = ProjectId, Date = Date, ExpiresOn = ExpiresOn, FulfilledOn = FulfilledOn, Expired = Expired,
            PentUp = PentUp, Woken = Woken,
        };
    }

    public sealed class ManualResult
    {
        /// <summary>0..1</summary>
        public double Percent;
        public bool FullCombo;
        public GameDate Date;

        internal ManualResult Copy() => new ManualResult { Percent = Percent, FullCombo = FullCombo, Date = Date };
    }

    public sealed class RepertoireEntry
    {
        public LibrarySong Song;
        public GameDate AdoptedOn;
        public int MasteryPoints;
        public GameDate? DebutOn;
        /// <summary>The last counted manual results, newest last (window size in tuning).</summary>
        public List<ManualResult> Recent = new List<ManualResult>();
        public double BestPercent;
        public int FcCount;
        public int TimesPlayed;
        public int TimesSimulated;

        [JsonIgnore] public bool Debuted => DebutOn.HasValue;

        internal RepertoireEntry Copy() => new RepertoireEntry
        {
            Song = StateCopy.Of(Song), AdoptedOn = AdoptedOn, MasteryPoints = MasteryPoints, DebutOn = DebutOn,
            Recent = StateCopy.List(Recent, r => r?.Copy()), BestPercent = BestPercent, FcCount = FcCount,
            TimesPlayed = TimesPlayed, TimesSimulated = TimesSimulated,
        };
    }

    public enum BookingStatus
    {
        Booked,
        Played,
        Cancelled,
    }

    public sealed class Booking
    {
        public int Id;
        public string VenueId;
        public GameDate Date;
        public GameDate BookedOn;
        public BookingStatus Status;
        /// <summary>S4: a special gig from an event (its own crowd, set length, fee). Null for ordinary bookings.</summary>
        public SpecialGig Special;
        /// <summary>S4: a factor on this gig's attendance from an event (bad weather, a strike). Null = none.</summary>
        public double? Turnout;
        /// <summary>MONEY T128: the deal agreed at booking. Null on bookings from older saves and special gigs: the venue's deal on the night.</summary>
        public VenueDeal Deal;
        /// <summary>The other local band on the bill, when the player arranged it. Null = none.</summary>
        public string Guest;
        /// <summary>What the two bands are doing together. Null = no guest, or a booking from before this was kept.</summary>
        public BandAsk? With;
        /// <summary>MONEY T145: pounds the band has spent on promoting this show.</summary>
        public int PromoSpend;
        /// <summary>The set length the band asked for when booking, shorter than the slot. Null = the slot the venue offers.</summary>
        public int? SetMinutes;
        /// <summary>The EP or album this gig is the release show for. Null on any other gig.</summary>
        public int? ReleaseShowFor;
        /// <summary>The tour this date is part of. Null on any other gig.</summary>
        public int? TourId;
        /// <summary>The act the band is opening for on its tour (the act's key). Null on any other gig.</summary>
        public string Supporting;
        /// <summary>The festival this is a set at (its id; the venue is the stage). Null on any other gig.</summary>
        public string Festival;
        /// <summary>A festival set at the top of the main stage's bill: a legendary band's headline set.</summary>
        public bool Headline;

        internal Booking Copy() => new Booking
        {
            Id = Id, VenueId = VenueId, Date = Date, BookedOn = BookedOn, Status = Status, Special = Special?.Copy(), Turnout = Turnout, Deal = Deal?.Copy(), PromoSpend = PromoSpend,
            SetMinutes = SetMinutes, Guest = Guest, With = With, ReleaseShowFor = ReleaseShowFor, TourId = TourId, Supporting = Supporting, Festival = Festival, Headline = Headline,
        };
    }

    public sealed class VenueRelation
    {
        public GameDate? LastPlayed;
        /// <summary>The venue says "not yet" to new requests until this date (cancellations).</summary>
        public GameDate? RefuseUntil;
        public string RefuseReason;
        /// <summary>After a bad show here the venue is less keen until this date.</summary>
        public GameDate? WaryUntil;
        public int TimesPlayed;
        /// <summary>PACKED T97: times the band sold this venue out (the promoter warms to it).</summary>
        public int SoldOuts;
        /// <summary>scene id -> this venue's regulars of that scene who have already seen the band (they don't convert twice).</summary>
        public Dictionary<string, double> Reached = new Dictionary<string, double>();

        internal VenueRelation Copy() => new VenueRelation
        {
            LastPlayed = LastPlayed, RefuseUntil = RefuseUntil, RefuseReason = RefuseReason, WaryUntil = WaryUntil,
            TimesPlayed = TimesPlayed, SoldOuts = SoldOuts, Reached = StateCopy.Dict(Reached, x => x),
        };
    }

    public sealed class SongReputation
    {
        public int TimesPlayedLive;
        public int TimesSimulated;
        public double BestReaction;
        public double LastReaction;
        public int PeakCrowd;
        /// <summary>scene id -> memory. Only scenes whose people have actually heard the song.</summary>
        public Dictionary<string, SceneSongMemory> Scenes = new Dictionary<string, SceneSongMemory>();
        /// <summary>The first gig where a crowd sang the released song back (date and gig id), and how many gigs so far.</summary>
        public GameDate? SungBackOn;
        public int? SungBackGig;
        public int TimesSungBack;

        internal SongReputation Copy() => new SongReputation
        {
            TimesPlayedLive = TimesPlayedLive, TimesSimulated = TimesSimulated, BestReaction = BestReaction,
            LastReaction = LastReaction, PeakCrowd = PeakCrowd, Scenes = StateCopy.Dict(Scenes, m => m?.Copy()),
            SungBackOn = SungBackOn, SungBackGig = SungBackGig, TimesSungBack = TimesSungBack,
        };
    }

    public sealed class SceneSongMemory
    {
        /// <summary>How many of the band's fans in this scene know the song.</summary>
        public double Known;
        /// <summary>-1..+1. Moves toward how this scene's fans react, without the familiarity term.</summary>
        public double Attachment;
        /// <summary>Performances seen by this scene's fans.</summary>
        public int Evidence;

        internal SceneSongMemory Copy() => new SceneSongMemory { Known = Known, Attachment = Attachment, Evidence = Evidence };
    }

    public sealed class Message
    {
        public int Id;
        public GameDate Date;
        public string Kind;
        public string Title;
        public string Body;
        public bool Read;
        public int? GigId;
        /// <summary>The recording a message is about (release messages, sung-back stories), so the inbox can open its song page.</summary>
        public int? RecordingId;
        /// <summary>The EP or album a message is about (album news, reviews, articles), so the inbox can open its album page (S3).</summary>
        public int? ReleaseId;
        /// <summary>S4: the event, the person (cast id) and the venue a message is about, so the inbox can open their histories.</summary>
        public int? EventId;
        /// <summary>The road offer it is about, if any.</summary>
        public int? RoadOfferId;
        /// <summary>The tour it sums up, if any.</summary>
        public int? TourId;
        public int? PersonId;
        public string VenueId;

        internal Message Copy() => new Message
        {
            Id = Id, Date = Date, Kind = Kind, Title = Title, Body = Body, Read = Read, GigId = GigId, RecordingId = RecordingId, ReleaseId = ReleaseId,
            EventId = EventId, PersonId = PersonId, VenueId = VenueId, RoadOfferId = RoadOfferId, TourId = TourId,
        };
    }

    /// <summary>The days of one studio session (S2 singles: today and tomorrow; S3: about a day per track).</summary>
    public enum ApplicationStatus
    {
        Pending,
        Accepted,
        Declined,
    }

    /// <summary>An application to play a small festival's edition.</summary>
    public sealed class FestivalApplication
    {
        public int Id;
        public string FestivalId;
        /// <summary>The edition's calendar year.</summary>
        public int Year;
        public GameDate AppliedOn;
        public GameDate AnswerOn;
        public ApplicationStatus Status;
        /// <summary>Why not, in words, when declined.</summary>
        public string Reason;
        public int? BookingId;
        /// <summary>The festival asked the band (a road offer), rather than the band applying.</summary>
        public bool Invited;

        internal FestivalApplication Copy() => (FestivalApplication) MemberwiseClone();
    }

    /// <summary>One set at a festival, kept for good.</summary>
    public sealed class FestivalAppearance
    {
        public string FestivalId;
        public int Year;
        public string StageId;
        public GameDate Date;
        public int GigId;
        public int Attendance;
        public int Capacity;
        public double Reaction;
        public int NewFans;
        /// <summary>The edition's poster as it was that year (never made again).</summary>
        public FestivalPoster Poster;

        internal FestivalAppearance Copy()
        {
            var c = (FestivalAppearance) MemberwiseClone();
            c.Poster = Poster?.Copy();
            return c;
        }
    }

    /// <summary>A festival edition's lineup: each day, each stage, its acts with the top of the bill first.</summary>
    public sealed class FestivalPoster
    {
        public string FestivalId;
        public int Year;
        public List<PosterDay> Days = new List<PosterDay>();

        internal FestivalPoster Copy() => new FestivalPoster { FestivalId = FestivalId, Year = Year, Days = StateCopy.List(Days, d => d?.Copy()) };
    }

    public sealed class PosterDay
    {
        public GameDate Date;
        public List<PosterStage> Stages = new List<PosterStage>();

        internal PosterDay Copy() => new PosterDay { Date = Date, Stages = StateCopy.List(Stages, s => s?.Copy()) };
    }

    public sealed class PosterStage
    {
        public string StageId;
        /// <summary>The acts' names, top of the bill first.</summary>
        public List<string> Acts = new List<string>();
        /// <summary>Each act's real-artist key, or null for a made-up band (and the player's band).</summary>
        public List<string> Keys = new List<string>();
        /// <summary>The player's band's line on this stage, or -1.</summary>
        public int Band = -1;

        internal PosterStage Copy() => new PosterStage { StageId = StageId, Acts = new List<string>(Acts), Keys = new List<string>(Keys), Band = Band };
    }

    public static class RoadOfferKinds
    {
        /// <summary>A promoter in another city asks the band to headline one night there.</summary>
        public const string Invite = "invite";
        /// <summary>A bigger act asks the band to open on its tour.</summary>
        public const string Support = "support";
        /// <summary>A festival asks the band to play a set.</summary>
        public const string Festival = "festival";
    }

    /// <summary>An offer from the road, waiting for an answer (the road, step three).</summary>
    public sealed class RoadOffer
    {
        public int Id;
        public string Kind;
        /// <summary>The act whose tour it is (support), else null.</summary>
        public string ArtistKey;
        /// <summary>The festival asking (festival), else null.</summary>
        public string FestivalId;
        /// <summary>T176: the recording that brought the offer (hot when it came), else null. The offer says so; the UI can link it.</summary>
        public int? BecauseOf;
        public List<RoadOfferDate> Dates = new List<RoadOfferDate>();
        public GameDate Offered;
        public GameDate Closes;
        public OfferStatus Status;
        public int? TourId;

        public bool IsOpen => Status == OfferStatus.Open;

        internal RoadOffer Copy() => new RoadOffer
        {
            Id = Id, Kind = Kind, ArtistKey = ArtistKey, FestivalId = FestivalId, BecauseOf = BecauseOf, Dates = StateCopy.List(Dates, d => d?.Copy()), Offered = Offered, Closes = Closes, Status = Status, TourId = TourId,
        };
    }

    /// <summary>The band asked a real act for a support slot on its next tour.</summary>
    public sealed class ActAsk
    {
        public string ArtistKey;
        public GameDate Asked;
        public GameDate AnswerBy;
        public bool Answered;
        public bool Yes;

        internal ActAsk Copy() => (ActAsk) MemberwiseClone();
    }

    public sealed class RoadOfferDate
    {
        public GameDate Date;
        public string VenueId;
        /// <summary>What the band pays to get there (the drive and a bed), in the deal's costs.</summary>
        public int Travel;
        /// <summary>What the band is paid for the night (support), else 0.</summary>
        public int Fee;
        /// <summary>A festival's main stage, top of the bill.</summary>
        public bool Headline;

        internal RoadOfferDate Copy() => (RoadOfferDate) MemberwiseClone();
    }

    /// <summary>
    /// T170 (Yaniv 12-21): how a tour travels and stages its shows, chosen once per tour. Van: low costs, intimacy, flexibility.
    /// Crew: consistency, reliability, better sound. Full: atmosphere and spectacle, a stronger night in a big room.
    /// </summary>
    public enum TourProduction
    {
        Van,
        Crew,
        Full,
    }

    /// <summary>A run of away dates booked together. The band is away from its first date to its last, rest days included.</summary>
    public sealed class Tour
    {
        /// <summary>T170: the tour's production (Van on tours booked before it).</summary>
        public TourProduction Production;
        public int Id;
        public string Name;
        public GameDate First;
        public GameDate Last;
        public GameDate BookedOn;
        public List<int> BookingIds = new List<int>();
        /// <summary>The end-of-tour message has been posted.</summary>
        public bool Summed;
        /// <summary>What the planner expected the tour to make, at booking. Null on tours booked before 2026-12-21.</summary>
        public int? Expected;
        /// <summary>Booking id -> the crowd the planner expected that night. Null when there was no forecast (a support tour).</summary>
        public Dictionary<int, int> Forecast;

        public bool Covers(GameDate d) => d >= First && d <= Last;

        internal Tour Copy() => new Tour
        {
            Id = Id, Name = Name, First = First, Last = Last, BookedOn = BookedOn, BookingIds = new List<int>(BookingIds), Summed = Summed, Expected = Expected, Production = Production,
            Forecast = Forecast == null ? null : new Dictionary<int, int>(Forecast),
        };
    }

    public sealed class StudioSession
    {
        public GameDate First;
        public GameDate Last;
        /// <summary>The album project it was for; null for a single.</summary>
        public int? ProjectId;

        public bool Covers(GameDate d) => d >= First && d <= Last;

        internal StudioSession Copy() => new StudioSession { First = First, Last = Last, ProjectId = ProjectId };
    }

    /// <summary>The band's usual (simulated) take of a mastered song, drawn once before a studio session.</summary>
    public sealed class UsualTake
    {
        /// <summary>0..1, never above the band's best.</summary>
        public double Percent;
        public bool FullCombo;
        public GameDate DrawnOn;

        internal UsualTake Copy() => new UsualTake { Percent = Percent, FullCombo = FullCombo, DrawnOn = DrawnOn };
    }

    /// <summary>The permanent record of a gig, for history and reports.</summary>
    public sealed class GigRecord
    {
        public int Id;
        public int BookingId;
        public string VenueId;
        public GameDate Date;
        public int Attendance;
        public int Capacity;
        public bool SoldOut;
        public int Fee;
        public int Costs;
        public int Merch;
        public double Reaction;
        public bool CutShort;
        /// <summary>New fans the gig won (counted since 2026-12-17; older gigs say 0).</summary>
        public int NewFans;
        public List<string> SongKeys = new List<string>();
        public List<SlotOutcome> Outcomes = new List<SlotOutcome>();
        /// <summary>A festival set: how many were watching as the band came on, then after each song. Null for any other gig.</summary>
        public List<int> CrowdFlow;
        /// <summary>How each song went down, in set order (below nought: not heard). Null on gigs before 2026-12-21.</summary>
        public List<double> SongReactions;
        /// <summary>T175: every song played by a human, start to finish, without breaking the combo.</summary>
        public bool FullCombo;

        internal GigRecord Copy() => new GigRecord
        {
            Id = Id, BookingId = BookingId, VenueId = VenueId, Date = Date, Attendance = Attendance, Capacity = Capacity,
            SoldOut = SoldOut, Fee = Fee, Costs = Costs, Merch = Merch, Reaction = Reaction, CutShort = CutShort, NewFans = NewFans,
            SongKeys = StateCopy.List(SongKeys, k => k), Outcomes = StateCopy.List(Outcomes, o => o), CrowdFlow = CrowdFlow == null ? null : StateCopy.List(CrowdFlow, n => n),
            SongReactions = SongReactions == null ? null : StateCopy.List(SongReactions, n => n), FullCombo = FullCombo,
        };
    }
}
