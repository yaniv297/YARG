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
        /// <summary>
        /// FANS T88: an album's new fans start deeper the more that audience took to it (attachment 0..1): devoted share =
        /// instantDevoted x attachment², established share = instantEstablished x attachment, the rest casual. A small
        /// audience that adores a record makes devoted fans at once; a broad hit converts a smaller share. (Replaces the
        /// fixed devotedShare.) A single's new fans start casual.
        /// </summary>
        public double InstantDevoted = 0.3;
        public double InstantEstablished = 0.45;
        /// <summary>Album campaigns: fixed prices and week-one contacts (decay, following and compatible shares as release campaigns).</summary>
        public int CampaignSmallCost = 300;
        public int CampaignBigCost = 1000;
        public double CampaignSmallReach = 2500;
        public double CampaignBigReach = 9000;
        /// <summary>A surprise favourite needs at least this many engaged listeners (and more than every single from the album).</summary>
        public double SurpriseMinEngaged = 50;
        /// <summary>T49: a surprise favourite is clearly ahead: SurpriseMargin x the best single's engaged listeners ...</summary>
        public double SurpriseMargin = 4.0;
        /// <summary>... within the record's first SurpriseWeeks weeks (overtaking singles that faded years on is no surprise).</summary>
        public int SurpriseWeeks = 26;

        // ---- Publications and reviews (T43). Placeholders. ----
        public PressTuning Press = new PressTuning();

        // ---- Artistic reputation and retrospective reassessment (T44). Placeholders. ----
        public ReputationTuning Reputation = new ReputationTuning();
        /// <summary>Reassessment checkpoints, in years after release.</summary>
        public int[] ReassessYears = { 3, 5, 10 };
        /// <summary>
        /// A retrospective article only when the standing moved at least this far from where it stood (the original reception,
        /// or the last article), or the record has become the band's defining work. Never on a mechanical anniversary.
        /// </summary>
        public double ReassessStory = 0.12;
        public ReassessTuning Reassess = new ReassessTuning();

        // ---- Identities and eras (T45). Placeholders. ----
        /// <summary>Public identity moves this share of the way to what people currently care about, each week.</summary>
        public double IdentityDrift = 0.05;
        /// <summary>A release this far from the current era's sound (root-mean-square attribute distance, 0..10 scale, plus variation) is a change.</summary>
        public double EraDistance = 1.7;
        /// <summary>A new era once the changed releases add up to this weight (an album 1, an EP and a single less: IdentityTuning).</summary>
        public double EraSustain = 2.0;
        public IdentityTuning Identity = new IdentityTuning();

        // ---- Fans and change (T46). Placeholders. ----
        public ChangeTuning Change = new ChangeTuning();
        /// <summary>For this many months after an album, fans who heard it take its songs live a little warmer (RecentLiveBonus, fading to nothing).</summary>
        public int RecentLiveMonths = 6;
        public double RecentLiveBonus = 0.03;

        // ---- Album words, the inbox and the album story (T47). Placeholders. ----
        public AlbumWordsTuning Words = new AlbumWordsTuning();
    }

    /// <summary>
    /// When album news is worth a message and which words a record's story uses (specs/S3-albums.md "Words and inbox",
    /// "The album story and page data"). Thresholds for words only: nothing here changes what happens.
    /// </summary>
    public sealed class AlbumWordsTuning
    {
        /// <summary>Album listens a week worth a message when a record first rises past one (after its release week), and when it settles below the highest one it reached.</summary>
        public int[] SetPoints = { 1000, 5000, 25000, 100000, 500000 };
        /// <summary>Settling below its highest set point is news only after it held above it this many weeks.</summary>
        public int SetPointHoldWeeks = 4;
        /// <summary>An advance single is news once its popularity first reaches this before the record is out ("getting around").</summary>
        public double AdvancePopularity = 45;
        /// <summary>Fans drifting away (or coming back) in one week before it's worth a message; one message per release each.</summary>
        public int LapsedMin = 10;
        public int ReturnedMin = 5;
        /// <summary>Release-week report: the share of the people who tried it who played it right through (many / some); fewer than TriedMin people is a quiet week.</summary>
        public double CommitMany = 0.4;
        public double CommitSome = 0.2;
        public int TriedMin = 50;
        /// <summary>Release-week report: the share of samplers who got past the opener, above Strong or below Weak, is worth a line.</summary>
        public double OpenerStrong = 0.6;
        public double OpenerWeak = 0.35;
        /// <summary>The difficult follow-up: after a record at least this loved (share who committed), a first week committing under FollowUpDrop x that share gets a line.</summary>
        public double FollowUpLoved = 0.3;
        public double FollowUpDrop = 0.7;
        /// <summary>Critical attention in words: one review, a few (from AttentionFew), widely (from AttentionWide), almost everywhere (from AttentionEverywhere).</summary>
        public int AttentionFew = 2;
        public int AttentionWide = 4;
        public int AttentionEverywhere = 8;
        /// <summary>Reviews this far apart (highest verdict minus lowest) read as the critics not agreeing.</summary>
        public double SplitSpread = 0.45;
        /// <summary>A record's standing now this far from its reception (either way) reads as risen or fallen.</summary>
        public double SeenMoved = 0.1;
        /// <summary>Artistic reputation in words: a name among one scene's writers from ReputationSome, respected from Respected, widely respected from Wide.</summary>
        public double ReputationSome = 0.1;
        public double ReputationRespected = 0.35;
        public double ReputationWide = 0.65;
        /// <summary>Known for old material: public identity this far (root-mean-square, 0..10) from the current direction.</summary>
        public double KnownForOldGap = 2.0;
        /// <summary>The story's rediscovery: after RediscoverAfterWeeks, the first week listens reach RediscoverRise x the lowest of the last RediscoverWindow weeks and RediscoverPeakShare of the peak.</summary>
        public int RediscoverAfterWeeks = 52;
        public int RediscoverWindow = 13;
        public double RediscoverRise = 2.0;
        public double RediscoverPeakShare = 0.25;
    }

    /// <summary>
    /// Artistic reputation (specs/S3-albums.md "Artistic reputation"): from reviews, weighted by each publication's standing
    /// and readers, and from records' retrospective standing. Never from fans, listens or popularity.
    /// </summary>
    public sealed class ReputationTuning
    {
        /// <summary>A review adds reputation above this verdict and takes it away below.</summary>
        public double Mid = 0.5;
        /// <summary>Reputation = 1 - e^-(evidence / Scale), where each review adds standing x readers/(readers + ReaderHalf) x 2 x (verdict - Mid).</summary>
        public double Scale = 2.0;
        public double ReaderHalf = 5000;
        /// <summary>Once a record has a retrospective standing, it counts this much against its original reception.</summary>
        public double RetrospectiveWeight = 0.6;
        /// <summary>A record nobody reviewed but that was reassessed counts as this much attention.</summary>
        public double RetrospectiveAttention = 0.3;
    }

    /// <summary>
    /// Retrospective reassessment (specs/S3-albums.md): standing after = before + ReconsiderWeight x (the press now - before) +
    /// caring, attachment, rediscovery and development terms + noise, kept 0..1. Inputs are shares, never sales.
    /// </summary>
    public sealed class ReassessTuning
    {
        public double ReconsiderWeight = 0.4;
        /// <summary>Retrospective publications count 1 + RetrospectiveBoost x their retrospective value in the reconsideration.</summary>
        public double RetrospectiveBoost = 2.0;
        /// <summary>CaringWeight x clamp((share still with it - CaringMid) / CaringMid, -1, 1). Both directions.</summary>
        public double CaringWeight = 0.08;
        public double CaringMid = 0.05;
        /// <summary>AttachmentWeight x (fans' attachment to its tracks - AttachmentMid). Both directions.</summary>
        public double AttachmentWeight = 0.1;
        public double AttachmentMid = 0.2;
        /// <summary>
        /// RediscoveryWeight x clamp((share of its committed listeners who came since the last look - RediscoveryMid) / RediscoveryFull, -1, 1).
        /// Both directions (T49): the usual trickle of new listeners moves nothing; fewer and it fades, more and it rises.
        /// </summary>
        public double RediscoveryWeight = 0.15;
        public double RediscoveryFull = 0.25;
        /// <summary>The share of a record's committed listeners who usually arrive between two looks (CareerSim median, T49).</summary>
        public double RediscoveryMid = 0.42;
        /// <summary>DevelopmentWeight x how it relates to later work (0..1).</summary>
        public double DevelopmentWeight = 0.08;
        /// <summary>A record peaks over later ones when its standing beats all of theirs by this.</summary>
        public double PeakMargin = 0.05;
        public double Noise = 0.02;
        /// <summary>A record nobody reviewed is taken as standing here, for the story test only.</summary>
        public double NoReception = 0.4;
        /// <summary>The band's defining work: the highest standing of its records by at least this.</summary>
        public double DefiningMargin = 0.05;
    }

    /// <summary>Identities and eras (specs/S3-albums.md "Identities and eras"). Placeholders.</summary>
    public sealed class IdentityTuning
    {
        /// <summary>How much each kind of release weighs toward an era (and EraSustain): albums most, singles least.</summary>
        public double AlbumWeight = 1.0;
        public double EpWeight = 0.5;
        public double SingleWeight = 0.25;
        /// <summary>Distance between two records adds VariationWeight x the difference in their variation (EPs and albums only).</summary>
        public double VariationWeight = 0.5;
        /// <summary>Recent live material: the last LiveGigs gigs. In public identity each play counts LiveWeight x London fans / plays.</summary>
        public int LiveGigs = 8;
        public double LiveWeight = 0.5;
        /// <summary>An album's committed listeners and core count this much toward its sound (its tracks' listeners count already).</summary>
        public double AlbumListenerWeight = 1.0;
        /// <summary>T49: a single is compared to an era with this much more room than album.eraDistance (one song strays further than a record).</summary>
        public double SingleSlack = 0.6;
    }

    /// <summary>
    /// Fans and change (specs/S3-albums.md "Fans, change and the next album"). A release's distance from the public identity
    /// past Free is felt as change (0..1 at Free + Scale; a new song in a band's own style sits about 1.7 from its identity, live data 12-15). Within a scene fans split into low, middle and high tolerance of
    /// change (scene changeTolerance shifts the split); each group's appeal moves by its response x felt change.
    /// </summary>
    public sealed class ChangeTuning
    {
        /// <summary>Shares of low- and high-tolerance fans at changeTolerance 1 (low / tolerance, high x tolerance; the rest are in the middle).</summary>
        public double LowShare = 0.25;
        public double HighShare = 0.2;
        /// <summary>A record's distance from the public identity past Free is felt as change, fully at Free + Scale.</summary>
        public double Free = 2.0;
        public double Scale = 1.5;
        /// <summary>
        /// A song on its own (a single not from an EP or album) is felt only past SongFree: one song strays further from what
        /// the band is known for than a record's average does, and that is ordinary variety (T49). Tracks of an EP or album,
        /// advance singles included, are felt as their record.
        /// </summary>
        public double SongFree = 2.6;
        /// <summary>Appeal points at full change: low-tolerance fans like it less, the middle a little less, high-tolerance fans more.</summary>
        public double LowPenalty = 0.12;
        public double MidPenalty = 0.03;
        public double HighBonus = 0.05;
        /// <summary>Low-tolerance fans who heard it and didn't take to it lapse at LapseRate x felt change.</summary>
        public double LapseRate = 0.3;
        /// <summary>
        /// FANS T91, who drifts over a change: engaged fans by tier, weighted by these (devoted fans are the most resilient:
        /// curious, patient, attached to the artist). After sustained change (several releases away) devoted fans weigh
        /// LapseDevotedSustained instead. Dormant fans haven't heard it, so they never drift over it. Replaces devotedLapse.
        /// </summary>
        public double LapseCasual = 1.0;
        public double LapseEstablished = 0.4;
        public double LapseDevoted = 0.05;
        public double LapseDevotedSustained = 0.3;
        /// <summary>Change counts as sustained within this many weeks of a new era, or while changed releases already weigh half of album.eraSustain.</summary>
        public int SustainedWeeks = 52;
        /// <summary>Lapsed fans hear a fresh release at LapsedFollow x its pull on the following; ReturnShare of those who like it come back.</summary>
        public double LapsedFollow = 0.3;
        public double ReturnShare = 0.5;
        /// <summary>After a loved album more of the following tries the next one early: its fan rate x (1 + AnticipationMax x how loved).</summary>
        public double AnticipationMax = 0.5;
        /// <summary>Low-tolerance fans judge the next album against the last: StakesWeight x how far it falls short, in appeal points.</summary>
        public double StakesWeight = 0.1;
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
        public double RelevanceBuzz = 0.3;
        public double RelevanceSingles = 0.5;
        /// <summary>Review chance = MaxChance / (1 + e^-((relevance + memory + interest - threshold) / AttentionWidth)).</summary>
        public double AttentionWidth = 0.1;
        public double MaxChance = 0.9;
        /// <summary>Relevance plus memory at which a publication has fully heard of a band; below it the chance of a review shrinks in proportion.</summary>
        public double HeardOf = 0.4;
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
        /// <summary>
        /// T49: a publication hears the whole record. For each scene whose ears it listens with, the best few tracks (the album's
        /// tracks part) count less FillerWeight x how far the record's average track falls below them, past FillerFree.
        /// </summary>
        public double FillerWeight = 0.3;
        public double FillerFree = 0.2;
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

        // ---- Artistic reputation (T44) ----
        /// <summary>Artistic reputation adds RelevanceReputation x reputation to a band's relevance (more attention for the next record).</summary>
        public double RelevanceReputation = 1.0;
        /// <summary>A publication that liked the band's last record (warm or better) gives RespectPatience x reputation, in appeal points.</summary>
        public double RespectPatience = 0.03;
        /// <summary>The difficult follow-up (T46): a publication that loved the last record docks StakesWeight x how far this one falls short of it.</summary>
        public double StakesWeight = 0.1;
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
