using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    public sealed class AttributeDef
    {
        public string Id;
        public string Name;
        public string Definition;
    }

    /// <summary>A potential audience with a taste profile. Data, not code.</summary>
    public sealed class SceneDef
    {
        public string Id;
        public string Name;
        public double NewMaterialAppetite;
        /// <summary>
        /// Legacy additive taste: attribute id -> weight (-1..+1). Used only when the scene has no reference songs
        /// (test worlds); the live scenes use <see cref="Branches"/>, <see cref="Traits"/> and <see cref="Genres"/>.
        /// </summary>
        public Dictionary<string, double> Likes = new Dictionary<string, double>();

        /// <summary>The scene's musical branches, each with reference songs it loves. A song fits by resembling one branch.</summary>
        public List<SceneBranch> Branches = new List<SceneBranch>();
        /// <summary>Ranges the scene tolerates. Inside costs nothing; outside counts against a song ("too heavy for us").</summary>
        public Dictionary<string, TraitRange> Traits = new Dictionary<string, TraitRange>();
        /// <summary>Genre -> -1..+1, a modest hint.</summary>
        public Dictionary<string, double> Genres = new Dictionary<string, double>();
        /// <summary>How broad the scene's taste is: positive accepts more of the library, negative is choosier.</summary>
        public double Openness;

        // ---- Audience tendencies (12-16). Tendencies to test, not truths about fans; 1 = no change. Kept apart on purpose:
        //  conversion (how easily listeners become fans): resolution.conversionCurve x convLocal at gigs, release.fanConv for
        //    records. Global; no per-scene field.
        //  devotion (how attached fans get): Devotion below.
        //  retention (how long they stay): release.retainLow / retainHigh / coreRetain for listeners, and
        //    resolution.badGigCasualLoss for fans. Global; no per-scene field yet.
        //  live commitment (how likely fans come to gigs): LiveCommitment below.
        //  tolerance of change (how they take a change of sound): ChangeTolerance below (S3; was stylisticTolerance).
        /// <summary>Multiplies the casual-to-devoted step at gigs for this scene's fans.</summary>
        public double Devotion = 1;
        /// <summary>Multiplies attendance.pDevoted and pCasual for this scene's fans (capped at 1).</summary>
        public double LiveCommitment = 1;
        /// <summary>
        /// Tolerance of change (S3 "Fans, change and the next album"): how this scene's fans take a change in the band's
        /// sound, a tendency like Devotion (1 = typical, higher = more of them enjoy a change). Kept apart from
        /// NewMaterialAppetite. The spread within the scene (some love change, most want something like before, some want
        /// exactly the same) is applied by the fans-and-change rules (T46). One field: it replaces the data-only
        /// stylisticTolerance of 12-16.
        /// </summary>
        public double ChangeTolerance = 1;
        /// <summary>The scene's taste for album shape (S3 "Whole-album appeal"); null = no leaning. A branch can override it.</summary>
        public AlbumShapeTaste AlbumShape;
        /// <summary>V4 set order: how this scene's crowd takes the shape of a set (runs and the closer); null = no leaning.</summary>
        public ScenePacing Pacing;

        [Newtonsoft.Json.JsonIgnore] internal SceneTaste Taste;
    }

    /// <summary>
    /// V4 set order (Yaniv, 2026-12-18): a scene's pacing tastes. Kinds of song are "loud", "quiet" and "catchy"
    /// (reception.setOrder says where each starts). Taste, never a formula: the effects are small and only ask "does this
    /// order suit this crowd".
    /// </summary>
    public sealed class ScenePacing
    {
        /// <summary>A run of these builds this crowd up a little (null = none).</summary>
        public string EnjoysRun;
        /// <summary>A long run of these tires this crowd (null = none)...</summary>
        public string TiresOfRun;
        /// <summary>...from the song after this many in a row.</summary>
        public double TiresAfter = 2;
        /// <summary>What it loves in a closer: attribute id -> weight (null = no leaning).</summary>
        public Dictionary<string, double> Closer;
    }

    public sealed class SceneBranch
    {
        public string Name;
        public List<string> Songs = new List<string>();
        /// <summary>This branch's taste for album shape, over the scene's (null = the scene's).</summary>
        public AlbumShapeTaste AlbumShape;
    }

    /// <summary>
    /// Leanings on a record's shape, each -1..+1, 0 = no leaning (specs/S3-albums.md "shape[s]"): variation (+ likes range,
    /// - likes sustained sameness), development (+ likes a record that builds or moves), length (+ likes long pieces,
    /// - likes short direct songs). Taste, never quality; tiny on purpose (album.shapeTaste.max).
    /// </summary>
    public sealed class AlbumShapeTaste
    {
        public double Variation;
        public double Development;
        public double Length;
    }

    public sealed class TraitRange
    {
        public double Min;
        public double Max = 10;
        public double Weight = 1;
    }

    public sealed class VenueDef
    {
        public string Id;
        public string Name;
        public string Area;
        public int Capacity;
        /// <summary>scene id -> booking weight; sums to 1.</summary>
        public Dictionary<string, double> Scenes = new Dictionary<string, double>();

        // Optional overrides; when null the tier's value from tuning is used.
        public int? Fee;
        public int? SlotMinutes;
        public int? Regulars;
        /// <summary>MONEY T128: flat, guarantee or door (DealKinds). Null = the usual deal for its size.</summary>
        public string Deal;

        /// <summary>1..5, filled from capacity by <see cref="World"/>.</summary>
        public int Tier;

        // ---- Marks (S5 city data, S4 "Venue closures"). Every status is open and bookable in the default world. ----
        /// <summary>"open" (or null), "closed, historic" (really closed in real life), "unconfirmed". Words and later world options only.</summary>
        public string Status;
        /// <summary>The year it really closed, for words.</summary>
        public string Closed;
        /// <summary>One of the best-known venues: it never closes for good in a save.</summary>
        public bool Iconic;
        /// <summary>For a place (not a venue): what it is ("record shop", "gallery", "church", "radio studio"...). Null for venues.</summary>
        public string Kind;

        /// <summary>Really closed in real life: it can hold a farewell night and then close for good in a save (unless iconic).</summary>
        /// <summary>The city it's in (set by World).</summary>
        [Newtonsoft.Json.JsonIgnore] public string CityId;
        /// <summary>A festival stage: the festival's id (set by World). Null for a venue.</summary>
        [Newtonsoft.Json.JsonIgnore] public string FestivalId;
        /// <summary>A festival stage's kind (main, second, specialist, tent, club, discovery).</summary>
        [Newtonsoft.Json.JsonIgnore] public string StageKind;
        [Newtonsoft.Json.JsonIgnore] public bool Historic => Status != null && Status.Split(',').Any(w => w.Trim() == "historic");

        /// <summary>Booking weight of a scene, normalized so the venue's top scene is 1.</summary>
        public double Affinity(string sceneId)
        {
            if (sceneId == null || Scenes.Count == 0) return 0;
            double top = Scenes.Values.Max();
            return top <= 0 ? 0 : (Scenes.TryGetValue(sceneId, out var w) ? w / top : 0);
        }

        public double Share(string sceneId) => sceneId != null && Scenes.TryGetValue(sceneId, out var w) ? w : 0;
    }

    public sealed class CityDef
    {
        public string Id;
        public string Name;
        public string Currency;
        /// <summary>The city's gig-goers per scene. Sets diminishing returns on fan growth.</summary>
        public Dictionary<string, int> SceneAudience = new Dictionary<string, int>();
        public List<VenueDef> Venues = new List<VenueDef>();
        /// <summary>
        /// Places for special gigs that aren't music venues (a record shop, a gallery, a church, a radio studio, a festival field):
        /// the same fields as a venue plus a kind, never bookable from the venue directory (S4).
        /// </summary>
        public List<VenueDef> Places = new List<VenueDef>();

        public string Country;
        public double Lat, Lon;
        /// <summary>The land mass, where the country alone doesn't say (Belfast is in the UK, on the island of Ireland). See World.LandOf.</summary>
        public string Land;

        /// <summary>The other cities, for a home city (set by World). A venue anywhere can be found from home.</summary>
        [Newtonsoft.Json.JsonIgnore] public List<CityDef> Elsewhere = new List<CityDef>();

        /// <summary>A venue here or in any other city, or null.</summary>
        public VenueDef Find(string id) =>
            id == null ? null : Venues.FirstOrDefault(v => v.Id == id) ?? Elsewhere.SelectMany(c => c.Venues).FirstOrDefault(v => v.Id == id)
                ?? (Stages.TryGetValue(id, out var stage) ? stage : null);

        /// <summary>Festival stages by venue id, for a home city (set by World). Never in a city's venue list: not bookable.</summary>
        [Newtonsoft.Json.JsonIgnore] public Dictionary<string, VenueDef> Stages = new Dictionary<string, VenueDef>();

        public VenueDef Venue(string id) => Find(id) ?? throw new KeyNotFoundException("venue " + id);

        public VenueDef Place(string id) =>
            Places.FirstOrDefault(v => v.Id == id) ?? throw new KeyNotFoundException("place " + id);
    }

    /// <summary>Every balancing number. Mirrors tuning.json; all values provisional.</summary>
    public sealed class Tuning
    {
        public TierTuning Tiers = new TierTuning();
        public CalendarTuning Calendar = new CalendarTuning();
        public StartTuning Start = new StartTuning();
        public AttendanceTuning Attendance = new AttendanceTuning();
        public ReceptionTuning Reception = new ReceptionTuning();
        public ResolutionTuning Resolution = new ResolutionTuning();
        public BookingTuning Booking = new BookingTuning();
        public MasteryTuning Mastery = new MasteryTuning();
        public LettersTuning Letters = new LettersTuning();
        public WordsTuning Words = new WordsTuning();
        public TasteTuning Taste = new TasteTuning();
        public ReleaseTuning Release = new ReleaseTuning();
        public LiveReleaseTuning LiveRelease = new LiveReleaseTuning();
        public AlbumTuning Album = new AlbumTuning();
        public StandingTuning Standing = new StandingTuning();
        public VarietyTuning Variety = new VarietyTuning();
        public EventsTuning Events = new EventsTuning();
        public UniverseTuning Universe = new UniverseTuning();
        public FansTuning Fans = new FansTuning();
        public AtmosphereTuning Atmosphere = new AtmosphereTuning();
        public PromoterConfidenceTuning PromoterConfidence = new PromoterConfidenceTuning();
        public TalkTuning Talk = new TalkTuning();
        public MoneyTuning Money = new MoneyTuning();
    }

    /// <summary>How scene taste combines (World/Taste.cs).</summary>
    public sealed class TasteTuning
    {
        /// <summary>Weight of resembling one of the scene's branches.</summary>
        public double WRef = 0.65;
        /// <summary>Weight of trait objections (penalty only).</summary>
        public double WTrait = 0.35;
        public double WGenre = 0.15;
        /// <summary>Soft-max temperature over reference songs: small = the nearest branch decides.</summary>
        public double Tau = 0.15;
        /// <summary>Spread of the normalized reference score before tanh: larger = gentler.</summary>
        public double RefScale = 1.5;
        /// <summary>Points outside a trait range at which the objection is total.</summary>
        public double TraitFalloff = 3;
    }

    /// <summary>Arrays are indexed by tier - 1.</summary>
    public sealed class TierTuning
    {
        public int[] MaxCapacity = { 150, 400, 1000, 2500, 5000 };
        public int[] Fee = { 60, 180, 550, 2000, 6500 };
        public int[] GigCost = { 40, 90, 220, 700, 2200 };
        public int[] SlotMinutes = { 30, 40, 50, 60, 75 };
        /// <summary>A new band's first gigs are short opening sets (Yaniv, 2026-12-17): at most this many minutes...</summary>
        public int NewBandSlotMinutes = 15;
        /// <summary>What the crowd expects of the first band on: two short songs are enough.</summary>
        public int OpeningExpectedMinutes = 10;
        /// <summary>On the early bills the crowd expects no more than this share of the repertoire (at least one song)...</summary>
        public double RepertoireShare = 0.25;
        /// <summary>...at about this many minutes a song.</summary>
        public int MinutesPerSong = 5;
        /// <summary>...for this many gigs, counted in date order with the gigs already booked.</summary>
        public int NewBandGigs = 4;
        /// <summary>Then support sets of at most this many minutes, for this many gigs.</summary>
        public int SupportSlotMinutes = 20;
        public int SupportGigs = 4;
        /// <summary>The other bands on a shared bill bring people too: this share on top of the venue's regulars.</summary>
        public double OpeningBillCrowd = 0.5;
        public double SupportBillCrowd = 0.3;
        public int[] LeadDaysMin = { 5, 7, 14, 21, 35 };
        public int[] LeadDaysMax = { 14, 21, 35, 56, 90 };
        /// <summary>
        /// T144: people who come because it's their venue, whoever plays, by tier. Pubs and small clubs have a crowd of their own;
        /// nobody buys a ticket to a theatre or an arena just to be there. (Was 0.5, 0.45, 0.4, 0.35, 0.3.)
        /// </summary>
        public double[] RegularsShare = { 0.5, 0.45, 0.2, 0.05, 0.01 };
        public double[] AcceptShare = { 0, 0.35, 0.45, 0.55, 0.65 };
        public double[] BusyNightChance = { 0.3, 0.35, 0.4, 0.5, 0.6 };

        public int TierFor(int capacity)
        {
            for (int i = 0; i < MaxCapacity.Length; i++)
            {
                if (capacity <= MaxCapacity[i]) return i + 1;
            }

            return MaxCapacity.Length;
        }
    }

    public sealed class CalendarTuning
    {
        public int ContinueMaxDays = 7;
        public double BuzzWeeklyDecay = 0.85;
    }

    public sealed class StartTuning
    {
        public int Funds = 500;
        public int Friends = 15;
        public double PFriends = 0.7;
        public double FriendsFade = 0.8;
        public int FriendsFadeAfterGigs = 3;
        public double FriendsWarmth = 0.15;
        /// <summary>Friends and family stay fans; they just stop coming to every small gig. In a room this big or bigger they turn out again...</summary>
        public int FriendsBigRoom = 150;
        /// <summary>...at least this share of the way back (the fade never goes below it there).</summary>
        public double FriendsBigRoomFloor = 0.7;
    }

    public sealed class AttendanceTuning
    {
        public double PDevoted = 0.6;
        /// <summary>FANS T88: established fans come more often than casual ones, less than devoted.</summary>
        public double PEstablished = 0.5;
        public double PCasual = 0.35;
        public double DevFloor = 0.7;
        public double CasFloor = 0.25;
        public double LocalBase = 0.4;
        public double LocalBuzz = 0.35;
        public double LocalFit = 0.6;
        public FanFatigueTuning FanFatigue = new FanFatigueTuning();
        public VenueFatigueTuning VenueFatigue = new VenueFatigueTuning();
        public double AttendanceNoise = 0.1;
    }

    /// <summary>
    /// T138: overplaying a city. Every gig there in the last WindowDays counts, recent ones most (1 down to 0); a fan's wish to
    /// buy another ticket is divided by 1 + tier x that sum. It is about the ticket, not the love: nobody stops being a fan.
    /// Fans won lately are exempt (talk.pKeen). Only London exists today; with more cities (S5) it counts nearby venues.
    /// </summary>
    public sealed class FanFatigueTuning
    {
        public double WindowDays = 56;
        public double Casual = 0.35;
        public double Established = 0.25;
        public double Devoted = 0.12;
        /// <summary>A gig this soon after a release is an event: the tiredness counts for LaunchLoad of itself.</summary>
        public int LaunchDays = 21;
        public double LaunchLoad = 0.5;
        /// <summary>
        /// T144: a ticketed headline show wears a city out for longer than a pub night. On top of the load above, every gig in the
        /// last HeadlineDays adds Headline (by venue tier) x the share of the band's fans it reached, recent ones most. Pubs and
        /// small clubs add nothing, so a new band can still play them every week; a small show by a big band barely counts.
        /// Newly won fans tire of these too (they were there).
        /// </summary>
        public double HeadlineDays = 120;
        public double[] Headline = { 0, 0, 4, 8, 8 };
        /// <summary>
        /// RoadSim 12-21: big shows lately tire every fan alike, devoted ones too: nobody sees the same band's theatre show
        /// every fortnight. Each fan's wish is also divided by 1 + BigShows x the big-show part of the load (on top of the above).
        /// </summary>
        public double BigShows = 2.0;
        /// <summary>RoadSim 12-21: only a new EP or album makes a big show an event again; a single halves the pub-night load only.</summary>
        public bool BigShowsLaunchNeedsRecord = true;
    }

    /// <summary>
    /// Promoter confidence (Yaniv, RoadSim 12-21), apart from the fans' own tiredness: a promoter knows a band can't keep filling
    /// the same big room, and wants more proof the sooner it comes back. Every gig the band played in the same city in a room at
    /// least SimilarRoom times this one's size, within this room's rest period, counts (recent ones most, 1 down to 0). The
    /// promoter divides the band's whole demand (the people who'd want in, room or not) by 1 + Wariness x that sum before judging
    /// it, so a band wanting several times the room can still come back soon, and one that only just fills it can't. Soft
    /// tendencies: weekly 50-150, every few weeks 200-500, every few months 500-1,500, a few times a year 1,500-5,000, once or
    /// twice a year above. (First version, the same day: a raised share capped at 95%, which any band that sold out ignored.)
    /// </summary>
    public sealed class PromoterConfidenceTuning
    {
        public int[] UpTo = { 150, 500, 1500, 5000 };
        public double[] RestDays = { 7, 28, 90, 120, 240 };
        public double[] Wariness = { 0, 1.0, 1.5, 2.0, 2.5 };
        public double SimilarRoom = 0.5;

        public int Band(int capacity)
        {
            for (int i = 0; i < UpTo.Length; i++) if (capacity <= UpTo[i]) return i;
            return UpTo.Length;
        }
    }

    public sealed class VenueFatigueTuning
    {
        public double Under14 = 0.5;
        public double Under30 = 0.75;
    }

    public sealed class ReceptionTuning
    {
        public double WFit = 0.6;
        /// <summary>What the match between song and crowd counts for on stage (records keep WFit).</summary>
        public double LiveFit = 0.35;
        /// <summary>What any song gets for being played live, before its fit.</summary>
        public double BaseWarmth = 0.07;
        /// <summary>A song's good or off night, felt by the whole room: up to this much either way.</summary>
        public double NightSwing = 0.1;
        /// <summary>
        /// 12-29: the whole night's, shared by every song (the sound, the band's form, the room's mood), up to this much either
        /// way. The songs' own swings cancel out over a set, so without it every gig landed in the same place ("all my shows
        /// seem to be going amazing, regardless of anything").
        /// </summary>
        public double GigSwing = 0.12;
        /// <summary>How much a venue's own crowd leans for or against a song, up to this much.</summary>
        public double VenueLean = 0.07;
        /// <summary>The most a real hit adds. A song only starts to count as one past the middle of the popularity scale.</summary>
        public double HitPull = 0.18;
        public double WNew = 0.15;
        /// <summary>
        /// T139: how much strangers mind not knowing the songs, by venue tier (times wNew). A pub expects bands it has never
        /// heard of; a big hall expects songs it knows. Fans always count in full: they came for the ones they know.
        /// </summary>
        public double[] StrangersExpect = { 0.3, 0.5, 0.75, 1.0, 1.0 };
        public double WRecog = 0.03;
        public double WAttach = 0.25;
        /// <summary>The most a song can earn by being played, pushed, played well and fitting the crowd.</summary>
        public double WEarned = 0.12;
        /// <summary>A song that suits the crowd is worth this many times its fit; one that doesn't costs what it always did.</summary>
        public double GoodFitLift = 1.2;
        /// <summary>Plays after which a song's first luck is half gone.</summary>
        public double LuckFadePlays = 4;
        public double DevotedWarmth = 0.05;
        /// <summary>FANS T88: established fans' warmth toward the band, half the devoted's.</summary>
        public double EstablishedWarmth = 0.025;
        public double ReactionNoise = 0.05;
        public double SkipReaction = -0.3;
        public double SkipMinutes = 1;
        public double ShortSetShare = 0.75;
        public double ShortSetPenalty = 0.1;
        /// <summary>
        /// Compatibility opens the door, it doesn't guarantee enthusiasm: positive fit saturates as
        /// knee × tanh(fit / knee), so conforming harder adds less and less. Negative fit counts in full.
        /// </summary>
        public double FitKnee = 0.65;
        public ExecutionTuning Execution = new ExecutionTuning();
        public ResonanceTuning Resonance = new ResonanceTuning();
        public SimulatedTuning Simulated = new SimulatedTuning();
        public SetOrderTuning SetOrder = new SetOrderTuning();
    }

    /// <summary>
    /// V4 set order: how the order of a set moves the gig's reaction (SetOrder.cs). Small on purpose: a great set in a bad
    /// order still beats a weak set in a great order. Per-song reactions never change; only the gig's total does.
    /// </summary>
    public sealed class SetOrderTuning
    {
        /// <summary>The opener counts this much extra in the gig (0.5 = one and a half times its length).</summary>
        public double OpenerWeight = 0.5;
        /// <summary>The closer counts this much extra in how the night is remembered.</summary>
        public double CloserWeight = 0.3;
        /// <summary>The crowd's mood before the first song (a reaction, -1..+1).</summary>
        public double MoodStart = 0;
        /// <summary>How far the opener moves the mood towards its reaction: it sets the tone.</summary>
        public double OpenerMood = 0.6;
        /// <summary>How far a later song moves the mood up towards its reaction...</summary>
        public double MoodUp = 0.35;
        /// <summary>...and down: a crowd that has been won over forgives a dip.</summary>
        public double MoodDown = 0.15;
        /// <summary>Momentum: each song after the opener counts this share of (mood before it - the set's mean) on top.</summary>
        public double MoodNudge = 0.25;
        /// <summary>Kinds of song, on the 0..10 attribute scale: loud from this energy...</summary>
        public double LoudAt = 7;
        /// <summary>...quiet up to this energy...</summary>
        public double QuietAt = 3.5;
        /// <summary>...catchy from this mean of catchiness and sing_along.</summary>
        public double CatchyAt = 7;
        /// <summary>A run a crowd enjoys: each song after the first adds this, up to RunLiftMax.</summary>
        public double RunLift = 0.01;
        public double RunLiftMax = 0.03;
        /// <summary>A run that tires a crowd: each song past its tolerance costs this more, up to RunCostMax.</summary>
        public double RunCost = 0.04;
        public double RunCostMax = 0.1;
        /// <summary>A closer the crowd loves (by its scenes' closer tastes) adds up to this to the gig; one it doesn't care for costs as much.</summary>
        public double CloserFitLift = 0.02;
        /// <summary>The gig report mentions the order when one part of it moved the night by at least this.</summary>
        public double WorthSaying = 0.012;
    }

    /// <summary>
    /// How playing well or badly moves a song's reaction (reports/execution-vs-choice-2026-12-15.md, approved 12-15).
    /// A smooth curve, never steps: 94.9% and 95.0% get almost the same reception.
    /// </summary>
    public sealed class ExecutionTuning
    {
        /// <summary>
        /// [percent, execution] points, straight lines between them, flat beyond the ends (held at the first value below
        /// 70%). Respectable 90-94% sits near zero, excellent 95-99% is clearly positive, rough playing costs.
        /// </summary>
        public double[][] Curve =
        {
            new[] { 0.70, -0.15 }, new[] { 0.80, -0.07 }, new[] { 0.90, 0.01 }, new[] { 0.95, 0.05 }, new[] { 1.00, 0.09 },
        };
        /// <summary>A full combo: this value instead of the curve's. The one deliberate step, because an FC is an achievement.</summary>
        public double Fc = 0.12;
        public double RoughOrSlowed = -0.25;
        /// <summary>
        /// A new band's good playing counts for more (Yaniv, 2026-12-17): a positive execution x (1 + newBandBoost) for the
        /// band's first newBandFullGigs gigs, fading to nothing by newBandEndGigs. Mistakes never count extra.
        /// </summary>
        public double NewBandBoost = 1.0;
        public int NewBandFullGigs = 6;
        public int NewBandEndGigs = 12;

        /// <summary>The curve's execution value at a percent.</summary>
        public double At(double percent) => Piecewise.At(Curve, percent);
    }

    /// <summary>Piecewise-linear lookup over [x, y] points sorted by x; flat beyond the ends.</summary>
    public static class Piecewise
    {
        public static double At(double[][] c, double x)
        {
            if (c == null || c.Length == 0) return 0;
            if (x <= c[0][0]) return c[0][1];
            for (int i = 1; i < c.Length; i++)
            {
                if (x <= c[i][0])
                {
                    double f = (x - c[i - 1][0]) / (c[i][0] - c[i - 1][0]);
                    return c[i - 1][1] + f * (c[i][1] - c[i - 1][1]);
                }
            }

            return c[c.Length - 1][1];
        }
    }

    public sealed class ResonanceTuning
    {
        public double SmallShare = 0.70;
        public double Small = 0.06;
        public double MediumShare = 0.25;
        public double Medium = 0.18;
        public double Large = 0.35;
    }

    public sealed class SimulatedTuning
    {
        public int AbilityBestOf = 3;
        public int AbilityWindow = 5;
        public double JitterPoints = 1.5;
        public int FcNeedsOfWindow = 2;
    }

    /// <summary>
    /// The band has become a live act that can play a familiar set without its player: at least MinGigs gigs played, every
    /// song of the set mastered and played live, SeasonedShare of the set's running time in songs played for real at least
    /// SeasonedPlays times, and fewer than MaxInARow whole gigs simulated in a row.
    /// </summary>
    public sealed class FullSimulationTuning
    {
        public int MinGigs = 3;
        /// <summary>0 = off: a mastered, debuted set can be simulated whole (Yaniv, 19 Dec: "if it's mastered, it's mastered").</summary>
        public double SeasonedShare = 0.0;
        public int SeasonedPlays = 2;
        public int MaxInARow = 0;
    }

    public sealed class ResolutionTuning
    {
        /// <summary>
        /// Share of new faces (who haven't seen you) that become casual fans, by the crowd's reaction: [reaction, share]
        /// points, straight lines between them, flat beyond the ends. Ordinary nights win a few; memorable ones a lot.
        /// </summary>
        public double[][] ConversionCurve =
        {
            new[] { 0.0, 0.0 }, new[] { 0.1, 0.02 }, new[] { 0.2, 0.06 }, new[] { 0.3, 0.15 }, new[] { 0.4, 0.38 }, new[] { 0.5, 0.55 }, new[] { 0.7, 0.65 },
        };
        /// <summary>Multiplier on the curve for new faces → casual fans.</summary>
        public double ConvLocal = 1.0;
        /// <summary>
        /// At a festival, the passing festival-goers (the curious) become fans at this share of the gig rate: they are listening
        /// with half an ear between other acts and didn't come for the band (Yaniv 12-26: festivals are exceptional chances, not
        /// routine growth). Fit and the performance still decide it through the reaction.
        /// </summary>
        public double FestivalPassersBy = 0.4;
        /// <summary>Multiplier on the curve for casual fans who were there → established (FANS T88; was → devoted).</summary>
        public double ConvCasual = 1.0;
        /// <summary>FANS T88: multiplier on the curve for established fans who were there → devoted. Each step is harder.</summary>
        public double ConvEstablished = 0.6;
        /// <summary>
        /// FANS T88, meaningful encounters: a gig's pull toward devotion = floor + (1 - floor) x (share of the set that is new
        /// to this crowd or beloved by it), times repeatDecay for each recent gig with nearly the same set. Signature songs
        /// keep counting; only grinding one set wears off.
        /// </summary>
        public double MeaningFloor = 0.35;
        public int MeaningRecentGigs = 4;
        public double MeaningBeloved = 0.5;
        public double MeaningSameSet = 0.8;
        public double MeaningRepeatDecay = 0.75;

        /// <summary>The conversion share for a reaction, from <see cref="ConversionCurve"/>.</summary>
        public double Conversion(double r) => Piecewise.At(ConversionCurve, r);
        public double AttachRate = 0.25;
        public double BadGig = -0.15;
        public double BadGigCasualLoss = 0.3;
        public double BadGigBuzz = 0.1;
        public int BadGigVenueDays = 30;
        public double BadGigAcceptPenalty = 0.1;
        public double BuzzGain = 0.25;
        /// <summary>
        /// The share of a set that must be played for real, rounded up, at least one and never more than the set
        /// (Career.ManualSlotsNeeded: 2-4 songs one, 5-8 two, 9-12 three). The rest may be simulated.
        /// </summary>
        public double ManualShare = 0.25;
        /// <summary>When a whole gig may be simulated, with no song played for real (FullSimulation.cs).</summary>
        public FullSimulationTuning FullSimulation = new FullSimulationTuning();
        /// <summary>One extraordinary song wins people: conversion uses mean + standout × (best song − mean).</summary>
        public double StandoutWeight = 0.5;
        /// <summary>Share of a venue's regulars replaced each week (new people who haven't seen you yet).</summary>
        public double RegularsTurnoverPerWeek = 0.03;
        /// <summary>A venue's catchment (people who ever drop in) as a multiple of the regulars in on a given night.</summary>
        public double CatchmentFactor = 8;
        /// <summary>Repeated bad gigs: this many bad ones among the last RepWindowGigs damage the live reputation.</summary>
        public int RepBadGigs = 3;
        public int RepWindowGigs = 5;
        public int RepDamageDays = 60;
        /// <summary>While damaged: every venue wants this much more of its capacity, and locals come less.</summary>
        public double RepAcceptPenalty = 0.1;
        public double RepLocalFactor = 0.75;
    }

    public sealed class BookingTuning
    {
        public int CancelCooldownDays = 21;
        public double LateCancelShare = 0.5;
        public double LateCancelBuzz = 0.05;
        public int LateCancelCooldownDays = 42;
    }

    /// <summary>Thresholds that turn hidden values into words (S1-rules 4.8). Edit the wording itself in Rules/Words/WordTemplates.cs.</summary>
    public sealed class WordsTuning
    {
        // Reaction bands, from the top: at or above Storm = a storm, Warm = went well, Fine = polite, Flat = flat; below Poor = lost them.
        /// <summary>12-29: 0.5 made nearly every home gig a storm once the crowd knew the songs (16 of 20); a storm is a special night.</summary>
        public double ReactionStorm = 0.6;
        public double ReactionWarm = 0.3;
        public double ReactionFine = 0.1;
        public double ReactionFlat = -0.1;
        public double ReactionPoor = -0.3;
        // Room fullness (attendance / capacity).
        public double FullPacked = 0.9;
        public double FullBusy = 0.6;
        public double FullFair = 0.3;
        public double FullThin = 0.12;
        // New faces after a gig: a couple below Handful, a handful below Good, a good few below Lots.
        public int NewFansHandful = 3;
        public int NewFansGood = 10;
        public int NewFansLots = 30;
        // Song descriptions.
        public int EvidenceMin = 2;
        public int EvidenceMany = 6;
        public double RecognitionHigh = 0.5;
        public double AttachmentLoved = 0.35;
        public double AttachmentWeak = 0.1;
        /// <summary>Share of a song's known fans in the band's main scene above which it is "unknown outside".</summary>
        public double MainSceneShare = 0.8;
        // Popularity words (specs/S2-records-screens.md 6.2), from the bottom: below Barely nobody knows it (shown as -),
        // then barely known, a few people care, a small following, getting around, caught on, popular, huge.
        public double PopularityBarely = 1;
        public double PopularityFew = 10;
        public double PopularitySmall = 25;
        public double PopularityAround = 45;
        public double PopularityCaughtOn = 60;
        public double PopularityPopular = 75;
        public double PopularityHuge = 90;
    }

    public sealed class MasteryTuning
    {
        public int Fc = 100;
        public int P98 = 80;
        public int P95 = 60;
        public int P90 = 40;
        public int P80 = 20;
        public int Below = 10;
        public int MasteredAt = 100;
        /// <summary>Points for YARG's gold stars without a full combo; never less than P98 gives.</summary>
        public int GoldStars = 100;
    }

    /// <summary>Mail from the world around the band (Letters). Words only.</summary>
    public sealed class LettersTuning
    {
        public bool Enabled = true;
        public double ChancePerWeek = 0.6;
    }

    /// <summary>Everything that doesn't change during a career: attributes, scenes, the city, tuning and songs.</summary>
    public sealed partial class World
    {
        public IReadOnlyList<AttributeDef> Attributes;
        public IReadOnlyList<SceneDef> Scenes;
        public CityDef City;
        public Tuning Tuning;
        public SongCatalog Songs;
        /// <summary>The press (publications.json, S3). Empty in worlds without it.</summary>
        public IReadOnlyList<PublicationDef> Publications;
        /// <summary>Reviewers' own words (review_quotes.json), by set and verdict. Null in worlds without it.</summary>
        public Dictionary<string, Dictionary<string, List<string>>> Quotes;
        /// <summary>S4: the event archetypes and the media list (events.json). Empty in worlds without it.</summary>
        public EventsData Events;
        /// <summary>S4: the cast roles and name parts (cast.json). Empty in worlds without it.</summary>
        public CastData Cast;
        /// <summary>S4: the real artists (real_artists.json). Empty without the file: events about real artists then aren't eligible.</summary>
        public IReadOnlyList<RealArtistDef> RealArtists;

        /// <summary>The festivals the band can reach (festivals.json). Empty until <see cref="SetFestivals"/>.</summary>
        public IReadOnlyList<FestivalDef> Festivals { get; private set; } = new List<FestivalDef>();

        public FestivalDef Festival(string id) => Festivals.FirstOrDefault(f => f.Id == id);

        /// <summary>Puts the festivals in the world: each one's nearest city, and each stage as a place to play.</summary>
        public void SetFestivals(IEnumerable<FestivalDef> festivals)
        {
            Festivals = (festivals ?? Enumerable.Empty<FestivalDef>()).ToList();
            City.Stages.Clear();
            foreach (var f in Festivals)
            {
                var near = new CityDef { Lat = f.Lat, Lon = f.Lon };
                // The nearest city in the festival's own country: never one across the sea.
                var home = AllCities.Where(c => f.Country == null || (c.Country ?? City.Country ?? "GB") == f.Country).ToList();
                f.CityId = (home.Count > 0 ? home : AllCities.ToList()).OrderBy(c => RoadKm(near, c)).First().Id;
                f.Site = new CityDef { Id = "fest-" + f.Id, Name = f.Place ?? f.Name, Lat = f.Lat, Lon = f.Lon, Country = f.Country ?? City.Country ?? "GB" };
                foreach (var s in f.Stages)
                {
                    s.Venue = new VenueDef
                    {
                        Id = "fest-" + f.Id + "-" + s.Id, Name = s.Name + ", " + f.Name, Area = f.Place, Capacity = s.Capacity,
                        Scenes = new Dictionary<string, double>(f.SceneMix), Tier = Tuning.Tiers.TierFor(s.Capacity), CityId = f.CityId,
                        FestivalId = f.Id, StageKind = s.Kind, Regulars = 0, Deal = DealKinds.Flat,
                    };
                    City.Stages[s.Venue.Id] = s.Venue;
                }
            }
        }
        /// <summary>The words for road offers; null = the plain built-in lines.</summary>
        public RoadOfferLines RoadLines;
        /// <summary>Real songs the real artists can put out (world_songs.json), less every song in the library. Empty without the file.</summary>
        public IReadOnlyList<WorldSongDef> WorldSongs = new List<WorldSongDef>();
        private readonly Dictionary<string, RealArtistDef> _artists;

        public World(IReadOnlyList<AttributeDef> attributes, IReadOnlyList<SceneDef> scenes, CityDef city, Tuning tuning, SongCatalog songs,
            IReadOnlyList<PublicationDef> publications = null, EventsData events = null, CastData cast = null,
            IReadOnlyList<RealArtistDef> realArtists = null, IReadOnlyList<CityDef> elsewhere = null)
        {
            Attributes = attributes;
            Publications = publications ?? new List<PublicationDef>();
            Events = events ?? EventsData.Empty;
            Cast = cast ?? CastData.Empty;
            RealArtists = realArtists ?? new List<RealArtistDef>();
            _artists = new Dictionary<string, RealArtistDef>();
            foreach (var a in RealArtists) _artists[a.Key] = a;
            Scenes = scenes;
            City = city;
            Tuning = tuning;
            Songs = songs;
            foreach (var v in city.Venues) v.Tier = tuning.Tiers.TierFor(v.Capacity);
            foreach (var v in city.Venues) v.CityId = city.Id;
            if (city.Lat == 0 && city.Lon == 0) (city.Lat, city.Lon) = (51.51, -0.13);
            city.Elsewhere = (elsewhere ?? new List<CityDef>()).Where(c => c.Id != city.Id).ToList();
            foreach (var c in city.Elsewhere)
            foreach (var v in c.Venues)
            {
                v.Tier = tuning.Tiers.TierFor(v.Capacity);
                v.CityId = c.Id;
            }
            foreach (var v in city.Places ?? new List<VenueDef>()) v.Tier = tuning.Tiers.TierFor(v.Capacity);
            MissingReferences = SceneTaste.CompileAll(this);
        }

        /// <summary>The real artist with this key, or null.</summary>
        public RealArtistDef RealArtist(string key) => key != null && _artists.TryGetValue(key, out var a) ? a : null;

        /// <summary>Reference songs named in scenes.json that have no rating (ignored; the loader should warn).</summary>
        public IReadOnlyList<string> MissingReferences { get; }

        public PublicationDef Publication(string id) =>
            Publications.FirstOrDefault(p => p.Id == id) ?? throw new KeyNotFoundException("publication " + id);

        public SceneDef Scene(string id) =>
            Scenes.FirstOrDefault(s => s.Id == id) ?? throw new KeyNotFoundException("scene " + id);

        public int Fee(VenueDef v) => v.Fee ?? Tuning.Tiers.Fee[v.Tier - 1];
        public string DealKind(VenueDef v) => v.Deal ?? Tuning.Money.DealByTier[v.Tier - 1];
        /// <summary>The band's costs for a night there; under a door split its share of the venue's costs too (MONEY T128).</summary>
        public int GigCost(VenueDef v) => Tuning.Tiers.GigCost[v.Tier - 1]
                                          + (DealKind(v) == DealKinds.Door ? (int) Math.Round(Tuning.Money.DoorCostPerPlaceByTier[v.Tier - 1] * v.Capacity, MidpointRounding.AwayFromZero) : 0);
        public int SlotMinutes(VenueDef v) => v.SlotMinutes ?? Tuning.Tiers.SlotMinutes[v.Tier - 1];
        public int Regulars(VenueDef v) => v.Regulars ?? (int) Math.Round(v.Capacity * Tuning.Tiers.RegularsShare[v.Tier - 1]);
        public int LeadDaysMin(VenueDef v) => Tuning.Tiers.LeadDaysMin[v.Tier - 1] + (IsAway(v) ? AwayLeadDays : 0);
        public int LeadDaysMax(VenueDef v) => Tuning.Tiers.LeadDaysMax[v.Tier - 1] + (IsAway(v) ? AwayLeadDays : 0);

        // ---- the road (2026-12-20, first step: gigs in other cities) ----

        /// <summary>Away dates are booked further ahead.</summary>
        public const int AwayLeadDays = 14;
        private const double RoadFactor = 1.25, PoundsPerKm = 0.25, SameDayKm = 300, Night = 120, Crossing = 200;

        public bool IsAway(VenueDef v) => v?.CityId != null && v.CityId != City.Id;

        public CityDef CityOf(VenueDef v) => v?.CityId == null || v.CityId == City.Id ? City : City.Elsewhere.FirstOrDefault(c => c.Id == v.CityId);

        public IEnumerable<CityDef> AllCities => new[] { City }.Concat(City.Elsewhere);

        /// <summary>Touring abroad, step two: the borders and the money (borders.json). Null in worlds without it: no papers anywhere.</summary>
        public BordersData Borders;
        /// <summary>T175: achievements.json. Empty = none.</summary>
        public List<AchievementDef> Achievements = new List<AchievementDef>();

        /// <summary>What papers cost when the fee is a permit nobody could put a figure on (a few pre-EU countries).</summary>
        public const int UnknownPermitCost = 150;

        /// <summary>The paperwork for playing a venue on a date: null at home, or where there's nothing to do.</summary>
        public BorderRule Papers(VenueDef v, GameDate date)
        {
            var c = Where(v);
            if (Borders == null || c == null || !Abroad(c)) return null;
            var rule = Borders.Rule(c.Country, date.Calendar);
            return rule != null && rule.Anything ? rule : null;
        }

        /// <summary>What a rule's papers cost the band, in pounds.</summary>
        public static int PapersCost(BorderRule rule) => rule == null ? 0 : rule.PermitCost ?? (rule.WorkPermit ? UnknownPermitCost : 0);

        /// <summary>The papers for a venue on a date, in pounds.</summary>
        public int PapersCost(VenueDef v, GameDate date) => PapersCost(Papers(v, date));

        /// <summary>The country a venue is in (its code).</summary>
        public string CountryOf(VenueDef v) => Where(v)?.Country ?? City.Country ?? "GB";

        /// <summary>Where a venue is on the map: a festival stage is at the festival's field, anything else in its city.</summary>
        public CityDef Where(VenueDef v) => (v?.FestivalId != null ? Festival(v.FestivalId)?.Site : null) ?? CityOf(v);

        /// <summary>A country's name in English, from its code; the code itself when it isn't one the world knows.</summary>
        public static string CountryName(string code)
        {
            if (code == null) return null;
            return Countries.TryGetValue(code, out var name) ? name : code;
        }

        private static readonly Dictionary<string, string> Countries = new Dictionary<string, string>
        {
            ["GB"] = "the UK", ["IE"] = "Ireland", ["FR"] = "France", ["BE"] = "Belgium", ["NL"] = "the Netherlands", ["LU"] = "Luxembourg",
            ["DE"] = "Germany", ["DK"] = "Denmark", ["SE"] = "Sweden", ["NO"] = "Norway", ["FI"] = "Finland", ["IS"] = "Iceland",
            ["AT"] = "Austria", ["CH"] = "Switzerland", ["ES"] = "Spain", ["PT"] = "Portugal", ["IT"] = "Italy", ["CZ"] = "the Czech Republic",
            ["PL"] = "Poland", ["SK"] = "Slovakia", ["HU"] = "Hungary", ["SI"] = "Slovenia", ["HR"] = "Croatia", ["RS"] = "Serbia",
            ["RO"] = "Romania", ["BG"] = "Bulgaria", ["GR"] = "Greece", ["TR"] = "Turkey", ["EE"] = "Estonia", ["LV"] = "Latvia",
            ["LT"] = "Lithuania", ["IL"] = "Israel", ["US"] = "the United States", ["CA"] = "Canada",
        };

        /// <summary>Road kilometres from home: the straight line, a quarter longer.</summary>
        public double RoadKm(CityDef c) => RoadKm(City, c);

        /// <summary>Road kilometres between two cities.</summary>
        public double RoadKm(CityDef a, CityDef c)
        {
            a = a ?? City;
            c = c ?? City;
            if (a == c) return 0;
            const double r = 6371;
            double la1 = a.Lat * Math.PI / 180, la2 = c.Lat * Math.PI / 180, dl = (c.Lon - a.Lon) * Math.PI / 180;
            double h = Math.Pow(Math.Sin((la2 - la1) / 2), 2) + Math.Cos(la1) * Math.Cos(la2) * Math.Pow(Math.Sin(dl / 2), 2);
            return RoadFactor * 2 * r * Math.Asin(Math.Sqrt(h));
        }

        /// <summary>
        /// There and back for one gig: fuel for the van, a night away when it's far (more when the drive takes days), and the
        /// ferry or the tunnel for every sea on the way.
        /// </summary>
        public int TravelCost(VenueDef v, GameDate? on = null)
        {
            if (!IsAway(v)) return 0;
            var c = Where(v);
            if (AirLand(c)) return FlyingTrip(c, YearOf(on));
            double km = RoadKm(c);
            int nights = km > SameDayKm ? 1 + 2 * (int) (km / DayDriveKm) : 0;
            double cost = 2 * km * PoundsPerKm + Night * nights + Crossing * Seas(City, c);
            return (int) Math.Round(cost / 5) * 5;
        }

        /// <summary>About as far as the van goes in a day.</summary>
        public const double DayDriveKm = 900;

        /// <summary>
        /// Where a city is (touring abroad, step one, 2026-12-20): "britain", "ireland" (Belfast and Dublin), "europe"
        /// (the mainland and Scandinavia), "america", "israel". A city file can say it outright with "land".
        /// </summary>
        public string LandOf(CityDef c)
        {
            c = c ?? City;
            if (!string.IsNullOrEmpty(c.Land)) return c.Land;
            switch (c.Country ?? City.Country ?? "GB")
            {
                case "GB": return "britain";
                case "IE": return "ireland";
                case "US":
                case "CA": return "america";
                case "IL": return "israel";
                case "IS": return "iceland";
                default: return "europe";
            }
        }

        /// <summary>How many seas the van crosses between two cities: the Irish Sea, the Channel, or both.</summary>
        public int Seas(CityDef a, CityDef b)
        {
            string x = LandOf(a), y = LandOf(b);
            if (x == y) return 0;
            if ((x == "ireland" && y == "europe") || (x == "europe" && y == "ireland")) return 2;
            return 1;
        }

        /// <summary>Another country by the van: abroad, where fewer fans from home make the trip.</summary>
        public bool Abroad(CityDef c) => (c?.Country ?? City.Country ?? "GB") != (City.Country ?? "GB") || LandOf(c) != LandOf(City);

        /// <summary>A tour drive further than this takes the next day off.</summary>
        public const double LongDriveKm = 450;

        /// <summary>A bed on tour: cheap rooms and friends' floors, less than a night away for a single date.</summary>
        public const double TourBed = 70;

        /// <summary>
        /// One tour date's travel: the drive from the last city, a bed for every night since the last date, a crossing when the
        /// country changes, and on the last date the drive home.
        /// </summary>
        public int TourLeg(CityDef from, CityDef to, int nights, bool last, GameDate? on = null)
        {
            from = from ?? City;
            int year = YearOf(on);
            double cost;
            if (AirLand(to))
            {
                // Flying (2026-12-21): the flight in, or the drive from the last city there; the van and rooms for every day
                // since the last date (one at least); the gear hired for the show.
                int days = Math.Max(1, nights);
                cost = (FlyBetween(from, to) ? FlightLeg(to, year) : RoadKm(from, to) * FuelPerKm(to, year))
                       + days * (VanDay(to, year) + RoomsPerNight * Room(to, year)) + Backline(to, year);
                if (last) cost += FlightLeg(to, year) + VanDay(to, year);
            }
            else
            {
                cost = FlyBetween(from, to) ? FlightLeg(from, year) + TourBed * Math.Max(0, nights)
                    : RoadKm(from, to) * PoundsPerKm + TourBed * Math.Max(0, nights) + Crossing * Seas(from, to);
                if (last) cost += RoadKm(to, City) * PoundsPerKm + Crossing * Seas(to, City) + TourBed * 2 * (int) (RoadKm(to, City) / DayDriveKm);
            }

            return (int) Math.Round(cost / 5) * 5;
        }

        public double AcceptShare(VenueDef v) => Tuning.Tiers.AcceptShare[v.Tier - 1];
        public int SceneAudience(string sceneId) => City.SceneAudience.TryGetValue(sceneId, out var n) ? n : 0;
    }
}
