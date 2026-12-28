using System.Collections.Generic;
using Newtonsoft.Json;

namespace BandCareer.Sim
{
    /// <summary>
    /// A recording of one song from one studio session. Its listening history belongs here, never to a release,
    /// so the same recording can later sit on a single, an album and a compilation (specs/S2-singles.md).
    /// </summary>
    public sealed class Recording
    {
        public int Id;
        public string SongKey;
        public GameDate RecordedOn;
        /// <summary>The take the recording was made from, 0..1.</summary>
        public double TakePercent;
        public bool TakeFullCombo;
        public bool TakeSimulated;
        /// <summary>Appeal points from the take and the studio (small on purpose).</summary>
        public double Quality;
        /// <summary>The first release it came out on, and that release's date.</summary>
        public int? FirstReleaseId;
        public GameDate? ReleasedOn;
        /// <summary>Was it the B-side of its first release.</summary>
        public bool BSide;
        /// <summary>Every release it is on (single, EP, album), in release-date order. The first is <see cref="FirstReleaseId"/>.</summary>
        public List<int> AppearsOn = new List<int>();
        /// <summary>The album project it was made for, if any. It stays set when the recording isn't used.</summary>
        public int? ProjectId;
        /// <summary>MONEY T130: where it was recorded (older saves: basic).</summary>
        public StudioLevel Studio;
        /// <summary>MONEY T130: what it cost (the last take, for a re-take) and who paid (Payers).</summary>
        public int RecordingCost;
        public string PaidBy;
        /// <summary>S6: the producer beside the studio level. Null = the band produced it; nothing reads it yet.</summary>
        public string Producer;
        /// <summary>MONEY T130: a demanding song on thin resources fell a little short (MoneyTuning.ShortcomingCost of appeal, in Quality).</summary>
        public bool Shortcoming;

        /// <summary>scene id -> who has heard it there. Sparse: no entry = nobody in that scene has.</summary>
        public Dictionary<string, RecordingAudience> Scenes = new Dictionary<string, RecordingAudience>();
        /// <summary>Weekly listens, one entry per Monday since release.</summary>
        public List<int> WeeklyListens = new List<int>();
        public long TotalListens;
        public int FansWon;
        public int Sparks;
        public int PeakListens;
        public int PeakWeek;
        /// <summary>0..100, from the people who currently care about the song.</summary>
        public double Popularity;
        /// <summary>The highest popularity it has had, so a faded hit reads differently from a song that was always obscure.</summary>
        public double PeakPopularity;
        /// <summary>What happened to it, for the numbered markers on its chart (sparks, radio, a new peak, gigs), oldest first.</summary>
        public List<RecordingMoment> Moments = new List<RecordingMoment>();
        /// <summary>
        /// T176: how hot the recording is in each channel ("playlists", "radio", "press", "live"), fading every Monday. A pickup
        /// in one channel lifts word of mouth and the chances in the others; the same channel again is less likely. Hidden.
        /// </summary>
        public Dictionary<string, double> Heat = new Dictionary<string, double>();

        [JsonIgnore] public int LastListens => WeeklyListens.Count == 0 ? 0 : WeeklyListens[WeeklyListens.Count - 1];

        public bool IsOut(GameDate today) => ReleasedOn.HasValue && ReleasedOn.Value <= today;

        public RecordingAudience In(string sceneId)
        {
            if (!Scenes.TryGetValue(sceneId, out var a))
            {
                a = new RecordingAudience();
                Scenes[sceneId] = a;
            }

            return a;
        }

        internal Recording Copy() => new Recording
        {
            Id = Id, SongKey = SongKey, RecordedOn = RecordedOn, TakePercent = TakePercent, TakeFullCombo = TakeFullCombo,
            TakeSimulated = TakeSimulated, Quality = Quality, FirstReleaseId = FirstReleaseId, ReleasedOn = ReleasedOn,
            BSide = BSide, AppearsOn = StateCopy.List(AppearsOn, x => x), ProjectId = ProjectId, Studio = Studio, RecordingCost = RecordingCost,
            PaidBy = PaidBy, Producer = Producer, Shortcoming = Shortcoming, Scenes = StateCopy.Dict(Scenes, a => a?.Copy()), WeeklyListens = StateCopy.List(WeeklyListens, x => x),
            TotalListens = TotalListens, FansWon = FansWon, Sparks = Sparks, PeakListens = PeakListens, PeakWeek = PeakWeek,
            Popularity = Popularity, PeakPopularity = PeakPopularity, Moments = StateCopy.List(Moments, m => m?.Copy()),
            Heat = StateCopy.Dict(Heat, x => x),
        };
    }

    /// <summary>MONEY T130: the three studio levels (S6: no fourth level; a producer sits beside them). Basic is 0 so older recordings read as basic.</summary>
    public enum StudioLevel
    {
        Home = -1,
        Basic = 0,
        Professional = 1,
    }

    public enum RecordingMomentKind
    {
        Spark,
        RadioAdded,
        RadioDropped,
        NewPeak,
        /// <summary>Played live for the first time since it came out.</summary>
        FirstLivePlay,
        /// <summary>The first gig where a crowd sang it back.</summary>
        SungBack,
        /// <summary>T176: hot in two or more channels at once.</summary>
        CatchingOn,
    }

    /// <summary>One marker on a recording's chart (specs/S2-records-screens.md section 7 item 2).</summary>
    public sealed class RecordingMoment
    {
        /// <summary>The week of <see cref="Recording.WeeklyListens"/> it shows up in, from 1 (gigs: next Monday's figure).</summary>
        public int Week;
        public GameDate Date;
        public RecordingMomentKind Kind;
        /// <summary>The scene for sparks and radio; null otherwise.</summary>
        public string SceneId;
        /// <summary>The gig for live moments; null otherwise.</summary>
        public int? GigId;

        internal RecordingMoment Copy() => new RecordingMoment { Week = Week, Date = Date, Kind = Kind, SceneId = SceneId, GigId = GigId };
    }

    /// <summary>One scene's people and one recording. People, not listens: only new people count as exposure.</summary>
    public sealed class RecordingAudience
    {
        /// <summary>The band's fans (anywhere) who have heard it.</summary>
        public double FansHeard;
        /// <summary>Other people who have heard it.</summary>
        public double PublicAware;
        /// <summary>People who liked it and still come back to it.</summary>
        public double Engaged;
        /// <summary>A lasting core of people who love it; they drift away very slowly.</summary>
        public double Core;
        /// <summary>Contacts waiting for next Monday: word of mouth, live play, sparks, album listeners who aren't fans.</summary>
        public double Pending;
        /// <summary>The band's fans who heard it on an EP or album this week (S3): counted next Monday as fans hearing it.</summary>
        public double PendingFans;
        /// <summary>T141: of <see cref="Pending"/>, the contacts an EP or album handed on (its listeners who aren't fans).</summary>
        public double PendingFromAlbum;
        /// <summary>
        /// T78: the band's fans who already knew and liked the song from gigs when it came out (a snapshot taken in its
        /// first week: known x positive attachment), less those who have heard the record since. Null until the first week.
        /// They are likelier to listen early and talk about it; their liking is the record's own.
        /// </summary>
        public double? LiveFans;
        public int LastListens;
        public int LastNewListeners;
        /// <summary>
        /// T141: of last Monday's new listeners, those who came to it from an EP or album (fans and public). They already
        /// know the record, so they never look it up again as the single's listeners.
        /// </summary>
        public double LastNewFromAlbum;

        internal RecordingAudience Copy() => new RecordingAudience
        {
            FansHeard = FansHeard, PublicAware = PublicAware, Engaged = Engaged, Core = Core, Pending = Pending, PendingFans = PendingFans,
            PendingFromAlbum = PendingFromAlbum, LiveFans = LiveFans, LastListens = LastListens, LastNewListeners = LastNewListeners,
            LastNewFromAlbum = LastNewFromAlbum,
        };
    }

    public enum ReleaseKind
    {
        Single,
        EP,
        Album,
    }

    public sealed class Release
    {
        public int Id;
        public ReleaseKind Kind;
        public string Title;
        public GameDate Date;
        /// <summary>Singles only (0 on an EP or album).</summary>
        public int ASide;
        public int? BSide;
        public bool Reported;
        /// <summary>EP and album: the running order, recording ids.</summary>
        public List<int> Tracks = new List<int>();
        /// <summary>The album project it came from (an EP or album, or an advance single).</summary>
        public int? ProjectId;
        /// <summary>An image reference; the Sim never reads it.</summary>
        public string Artwork;
        /// <summary>EP and album: the record's own listeners (null on a single).</summary>
        public AlbumListening Album;
        /// <summary>EP and album: how it is seen (critical reception, later its retrospective standing). Null until reviewed.</summary>
        public AlbumStanding Standing;
        /// <summary>S4: a factor on its first week's following (the band's fans who play it that week) from an event. Null = none.</summary>
        public double? FirstWeekReach;
        /// <summary>MONEY T129: what it has earned. Null until its first Monday out.</summary>
        public ReleaseIncome Income;

        internal Release Copy() => new Release
        {
            Id = Id, Kind = Kind, Title = Title, Date = Date, ASide = ASide, BSide = BSide, Reported = Reported,
            Tracks = StateCopy.List(Tracks, x => x), ProjectId = ProjectId, Artwork = Artwork, Album = Album?.Copy(),
            Standing = Standing?.Copy(), FirstWeekReach = FirstWeekReach, Income = Income?.Copy(),
        };
    }

    public enum PromotionKind
    {
        CampaignSmall,
        CampaignBig,
        Video,
        RadioPitch,
        // T131: channels, at any budget (Promotion.Cost). The fixed small and big campaigns above stay for old saves and GigSim only.
        /// <summary>Posters, flyers, local listings: the band's own people and nearby listeners. Cheap, soon used up.</summary>
        Local,
        /// <summary>Specialist press and blogs: the scenes the record suits.</summary>
        Press,
        /// <summary>A plugger working the stations: better odds of a playlist, never a promise. Songs only.</summary>
        Radio,
        /// <summary>National publicity: everyone, whether it's for them or not.</summary>
        National,
    }

    public sealed class Promotion
    {
        public int Id;
        /// <summary>The recording pushed; 0 for an album campaign.</summary>
        public int RecordingId;
        /// <summary>An album campaign (S3): the EP or album release pushed as a whole. Null for a recording's promotion.</summary>
        public int? ReleaseId;
        public PromotionKind Kind;
        /// <summary>The first day it works: the booking day, or the release day if that's later.</summary>
        public GameDate Start;
        public int Cost;
        /// <summary>How long it was bought to run. 0 = from before lengths were chosen: one burst that fades.</summary>
        public int Weeks;
        /// <summary>
        /// T174: multinational: dearer, its contacts and the fans they win spread over the world. Otherwise domestic: the fans it
        /// wins live in the home country. Local promotion is always domestic.
        /// </summary>
        public bool Abroad;
        /// <summary>T174: a standing monthly budget: when it ends, the same push is bought again for another month, until stopped or the money runs out.</summary>
        public bool Renews;

        internal Promotion Copy() => new Promotion { Id = Id, RecordingId = RecordingId, ReleaseId = ReleaseId, Kind = Kind, Start = Start, Cost = Cost, Weeks = Weeks, Abroad = Abroad, Renews = Renews };
    }

    /// <summary>A recording on a scene station's playlist.</summary>
    public sealed class Airplay
    {
        public string SceneId;
        public int RecordingId;
        public GameDate AddedOn;
        public int Weeks;
        public bool Pitched;
        public GameDate? DroppedOn;
        [JsonIgnore] public bool OnAir => !DroppedOn.HasValue;

        internal Airplay Copy() => new Airplay
        {
            SceneId = SceneId, RecordingId = RecordingId, AddedOn = AddedOn, Weeks = Weeks, Pitched = Pitched, DroppedOn = DroppedOn,
        };
    }
}
