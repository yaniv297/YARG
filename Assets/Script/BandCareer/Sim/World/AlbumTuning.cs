namespace BandCareer.Sim
{
    /// <summary>
    /// S3 numbers: album projects, formats, the album profile and track suggestions (specs/S3-albums.md).
    /// Placeholders, tuned with CareerSim. Mirrored in tuning.json "album". Later S3 tickets add their own fields here.
    /// </summary>
    public sealed class AlbumTuning
    {
        // ---- Formats (guidelines, checked on track count and duration together) ----
        public AlbumFormats Formats = new AlbumFormats();
        /// <summary>Minutes counted for a track whose song length is unknown. Placeholder.</summary>
        public double DefaultTrackMinutes = 4;

        // ---- Album projects and the studio ----
        /// <summary>Studio days per track recorded for a project. A session starts today and runs on consecutive days.</summary>
        public double StudioDaysPerTrack = 1;
        /// <summary>Fixed price per track recorded (a re-take is a track too).</summary>
        public int TrackCost = 200;

        // ---- Track picking ----
        /// <summary>At most this many tracks by one original artist: suggestions never go past it.</summary>
        public int MaxTracksPerArtist = 3;
        /// <summary>
        /// When true the tracklist itself refuses a track past MaxTracksPerArtist. False (Yaniv, 12-15): the cap only shapes
        /// suggestions, and a tracklist past it just gets a note.
        /// </summary>
        public bool EnforceArtistCap = false;
        /// <summary>Suggestions start once the tracklist has this many songs.</summary>
        public int SuggestAfterTracks = 3;
        public int SuggestCount = 10;
        public SuggestTuning Suggest = new SuggestTuning();

        // ---- Album profile ----
        /// <summary>Extra weight on the opener, the singles and the closer in the profile's averages.</summary>
        public double FaceWeight = 1.5;
        public AlbumProfileTuning Profile = new AlbumProfileTuning();

        // ---- Whole-album appeal (T42). Placeholders, all of them. ----
        /// <summary>The album's tracks term: a soft mix of its best PeakTracks tracks, weight PeakWeight^rank x length. Weaker tracks outside them don't count.</summary>
        public int PeakTracks = 4;
        public double PeakWeight = 0.6;
        /// <summary>A scene's taste for album shape (scenes.json albumShape): at most this many appeal points either way.</summary>
        public ShapeTasteTuning ShapeTaste = new ShapeTasteTuning();
        /// <summary>Closer: CloserWeight x (closer's appeal - the tracks term), capped at +-CloserMax.</summary>
        public double CloserWeight = 0.1;
        public double CloserMax = 0.02;
        public AlbumOrderTuning Order = new AlbumOrderTuning();
        /// <summary>Hidden album resonance, drawn once per release: +-0.03 for 70%, +-0.08 for 25%, +-0.15 for 5% (narrower than a song's).</summary>
        public ResonanceTuning Resonance = new ResonanceTuning { SmallShare = 0.70, Small = 0.03, MediumShare = 0.25, Medium = 0.08, Large = 0.15 };
        /// <summary>Fixed per album and scene.</summary>
        public double AppealNoise = 0.02;
        /// <summary>
        /// The album liking curve: the share of new listeners who become committed. Its midpoint sits above a single's
        /// (release.likeMid) and above most records' tracks term, so whole-record listeners are a smaller, more devoted group.
        /// </summary>
        public double LikeMid = 0.3;
        public double LikeWidth = 0.08;

        // ---- The weekly album model (T42). Placeholders. ----
        /// <summary>A new album's pull on the following against a single's: its fan rate is release.followNewest x this (an album is a bigger event).</summary>
        public double FollowWeight = 1.6;
        /// <summary>An older album's share of the catalogue rate against a single's (new fans exploring the back catalogue go to the albums).</summary>
        public double CatalogueWeight = 1.5;
        /// <summary>Samplers carrying on past the opener: Min..Max by how much the opener's own listeners like it (release liking curve). Strong.</summary>
        public HoldRange OpenerHold = new HoldRange { Min = 0.2, Max = 0.85 };
        /// <summary>Samplers carrying on past each later track, by that track's appeal. Narrower than the opener's.</summary>
        public HoldRange TrackHold = new HoldRange { Min = 0.55, Max = 0.85 };
        /// <summary>Whole-record plays a week per committed listener: PlaysBase x (1 + PlaysAttach x attachment); a core listener's CorePlays.</summary>
        public double PlaysBase = 0.5;
        public double PlaysAttach = 1.0;
        public double CorePlays = 0.4;
        /// <summary>Committed listeners who stay each week: RetainLow at attachment 0 to RetainHigh at 1 (slower drift than a single's).</summary>
        public double RetainLow = 0.85;
        public double RetainHigh = 0.98;
        /// <summary>Share of the newly committed who become a lasting core (x attachment squared), and how slowly the core drifts.</summary>
        public double CoreShare = 0.35;
        public double CoreRetain = 0.997;
        /// <summary>Contacts next week per newly committed listener: Wom x attachment. Spills over like release.womSpill.</summary>
        public double Wom = 1.2;
        /// <summary>Share of a single's newly engaged listeners who look up the album it's on (and in the album's first week, of everyone engaged with it).</summary>
        public double SingleSpill = 0.25;
        /// <summary>Share of the locals who look up an album track after hearing it live who look up the album too.</summary>
        public double LiveSpill = 0.3;
        /// <summary>Share of newly committed non-fans who become fans: FanConv x attachment (S2 repeat rate for people who met the band already).</summary>
        public double FanConv = 0.12;
        /// <summary>Share of an album's new fans who start devoted (a single's start casual).</summary>
        public double DevotedShare = 0.3;
        /// <summary>Album campaigns: fixed prices and week-one contacts (decay, following and compatible shares as release campaigns).</summary>
        public int CampaignSmallCost = 300;
        public int CampaignBigCost = 1000;
        public double CampaignSmallReach = 2500;
        public double CampaignBigReach = 9000;
        /// <summary>A surprise favourite needs at least this many engaged listeners (and more than every single from the album).</summary>
        public double SurpriseMinEngaged = 50;

        // ---- Publications and reviews (T43). Placeholders. ----
        public PressTuning Press = new PressTuning();
    }

    public sealed class HoldRange
    {
        public double Min;
        public double Max;
    }

    /// <summary>Album shape as taste (specs/S3-albums.md "shape[s]"): leanings x the record's shape, capped at +-Max appeal points.</summary>
    public sealed class ShapeTasteTuning
    {
        public double Max = 0.04;
    }

    /// <summary>
    /// The order term: a run of at least Run near-identical tracks (root-mean-square attribute distance below Similar) that a
    /// scene's listeners don't take to (appeal below release.likeMid) costs Cost per track past the run, at most Max.
    /// Contrast is never a cost.
    /// </summary>
    public sealed class AlbumOrderTuning
    {
        public int Run = 4;
        public double Similar = 1.0;
        public double Cost = 0.005;
        public double Max = 0.02;
    }

    /// <summary>Publications and reviews (specs/S3-albums.md "Publications and reviews"). Placeholders, tuned with CareerSim.</summary>
    public sealed class PressTuning
    {
        // ---- Critical attention ----
        /// <summary>Band relevance to a publication = 1 - e^-(fans in its scenes / RelevanceFans + buzz x RelevanceBuzz + best advance single's popularity/100 x RelevanceSingles).</summary>
        public double RelevanceFans = 2000;
        public double RelevanceBuzz = 1.0;
        public double RelevanceSingles = 1.0;
        /// <summary>Review chance = MaxChance / (1 + e^-((relevance + memory + interest - threshold) / AttentionWidth)).</summary>
        public double AttentionWidth = 0.1;
        public double MaxChance = 0.9;
        /// <summary>Interest: InterestWeight x (its taste score - VerdictMid). A record far from its taste is less likely to be picked up.</summary>
        public double InterestWeight = 1.0;
        /// <summary>Memory: a champion notices the next record more; having reviewed the band before helps a little.</summary>
        public double ChampionAttention = 0.3;
        public double MemoryAttention = 0.1;
        /// <summary>Late reviews: for LateWeeks after release, a publication that passed may review a record still growing (listens up by LateGrowth on the week), at LateFactor x its chance.</summary>
        public int LateWeeks = 12;
        public double LateFactor = 0.15;
        public double LateGrowth = 1.1;

        // ---- Acclaim ----
        /// <summary>Its leanings: LeaningWeight x the weighted mean of (profile average - 5)/5 over the attributes it leans on.</summary>
        public double LeaningWeight = 0.1;
        /// <summary>Temperament and history terms, in appeal points.</summary>
        public double GenerosityWeight = 0.05;
        public double ContrarianWeight = 0.06;
        public double FashionWeight = 0.06;
        public double LoyaltyWeight = 0.06;
        public double HistoryWeight = 0.04;
        public double Noise = 0.06;
        /// <summary>Verdict (0..1) = logistic((score - VerdictMid) / VerdictWidth).</summary>
        public double VerdictMid = 0.22;
        public double VerdictWidth = 0.08;
        /// <summary>Word bands for verdicts: rave, warm, mixed, cool (below the last: a pan).</summary>
        public double[] Bands = { 0.85, 0.65, 0.4, 0.2 };

        // ---- Memory of the band ----
        /// <summary>A verdict at or above this champions the band, when the band is still small to it (relevance at most ChampionRelevance) or it is its first review of the band.</summary>
        public double ChampionVerdict = 0.8;
        public double ChampionRelevance = 0.5;
        /// <summary>A champion whose verdict (before loyalty) falls below this sours.</summary>
        public double SourBelow = 0.45;

        // ---- Reviews as exposure ----
        /// <summary>Contacts per review in each scene it reaches: reach x world size x ReadShare x (WarmthMin + (1 - WarmthMin) x verdict).</summary>
        public double ReadShare = 0.05;
        public double WarmthMin = 0.2;
    }

    public sealed class AlbumFormats
    {
        public FormatRange Single = new FormatRange { MinTracks = 1, MaxTracks = 2, MinMinutes = 3, MaxMinutes = 12 };
        public FormatRange Ep = new FormatRange { MinTracks = 3, MaxTracks = 6, MinMinutes = 12, MaxMinutes = 30 };
        public FormatRange Album = new FormatRange { MinTracks = 8, MaxTracks = 14, MinMinutes = 30, MaxMinutes = 65 };
    }

    public sealed class FormatRange
    {
        public int MinTracks;
        public int MaxTracks;
        public double MinMinutes;
        public double MaxMinutes;
    }

    /// <summary>Thresholds that turn the album profile into words (0..10 attribute scale). Placeholders.</summary>
    public sealed class AlbumProfileTuning
    {
        /// <summary>An average at or above this is a trait of the record ("a sad record").</summary>
        public double HighAverage = 6.5;
        /// <summary>An average at or below this is a trait too, for the few attributes whose low end has a sound ("quiet").</summary>
        public double LowAverage = 3.5;
        /// <summary>Spread (length-weighted standard deviation) at or above this counts as varied.</summary>
        public double HighVariation = 2.5;
        /// <summary>Energy spread at or below this, with nothing else varied, is a record that holds one mood.</summary>
        public double LowVariation = 1.0;
        /// <summary>Energy change from the first track to the last (regression slope over the running time) for a build or a wind-down.</summary>
        public double BuildSlope = 4.0;
        /// <summary>Share of the attributes that must be varied for a record to read as eclectic (range as its sound).</summary>
        public double EclecticShare = 0.35;
        /// <summary>For an arc: the peak sits between these points of the running time, and both ends are this far below it.</summary>
        public double ArcFrom = 0.25;
        public double ArcTo = 0.75;
        public double ArcDrop = 3.0;
        /// <summary>Average track length at or below this (with at least ShortSongsMinTracks tracks) reads as short, direct songs.</summary>
        public double ShortTrackMinutes = 3.0;
        public int ShortSongsMinTracks = 6;
        /// <summary>Average track length at or above this reads as long pieces.</summary>
        public double LongTrackMinutes = 7.0;
    }

    /// <summary>How track suggestions measure fit (specs/S3-albums.md "Track picking"). Placeholders.</summary>
    public sealed class SuggestTuning
    {
        /// <summary>Each attribute's allowed distance is max(MinSpread, SpreadAllowance x the album's variation in it).</summary>
        public double MinSpread = 1.5;
        public double SpreadAllowance = 1.0;
        /// <summary>Each attribute's weight is 1 + DistinctWeight x how far the album's average is from the middle (0..1).</summary>
        public double DistinctWeight = 2.0;
        /// <summary>A song fits when its root-mean-square distance (in allowed spreads) is at most this.</summary>
        public double MaxDistance = 1.6;
        /// <summary>The album's best scenes considered, and how much fitting them pulls a song up the list.</summary>
        public int Scenes = 2;
        public double SceneWeight = 0.5;
        /// <summary>A song fitting one of the album's best scenes at least this much can be suggested for that crowd.</summary>
        public double SceneReasonFit = 0.3;
    }
}
