using System.Collections.Generic;

namespace BandCareer.Sim
{
    /// <summary>
    /// S2 numbers: recording, the weekly listening model, promotion, radio, sparks and popularity
    /// (specs/S2-singles.md). Placeholders, tuned with CareerSim. Mirrored in tuning.json "release".
    /// </summary>
    public sealed class ReleaseTuning
    {
        // ---- Recording ----
        public int StudioDays = 2;
        /// <summary>
        /// A small band's first few singles don't come out to silence (Yaniv's first one had 4 listens, 2026-12-17): its friends
        /// and family hear it, and this share of everybody who was at its gigs lately looks it up.
        /// </summary>
        public double NearbyShare = 0.25;
        public int NearbyDays = 60;
        public int NearbySingles = 3;
        public int MinDaysToRelease = 14;
        /// <summary>A scheduled single can be moved or cancelled, free, until this many days before it comes out; then it's locked.</summary>
        public int ChangeLockDays = 7;
        /// <summary>Appeal points from the best take, by execution tier. Kept small on purpose.</summary>
        public double TakeFc = 0.04;
        public double Take95 = 0.02;
        public double Take90 = 0;
        public double Take80 = -0.02;
        public double TakeBelow = -0.04;
        /// <summary>Correlation between a song's live and recorded resonance.</summary>
        public double ResonanceCorrelation = 0.5;

        // ---- Audience sizes ----
        /// <summary>Worldwide people who could ever hear a song in each scene. Unlisted scenes use DefaultWorldSize.</summary>
        public Dictionary<string, int> WorldSize = new Dictionary<string, int>
        {
            ["pop"] = 1000000, ["rock"] = 600000, ["indie"] = 500000, ["folk"] = 300000,
            ["punk"] = 200000, ["metal"] = 200000, ["prog"] = 100000,
        };
        public int DefaultWorldSize = 300000;
        /// <summary>Share of fans won by releases who live in London (they come to gigs).</summary>
        public double LondonShare = 0.15;

        // ---- Appeal and liking ----
        /// <summary>
        /// Fit saturation for records (appeal = wFit x knee x tanh(fit / knee) + recorded resonance + take quality). Kept
        /// apart from reception.fitKnee (0.65 since the 12-16 accuracy fix) so the live accuracy-vs-choice balance moved
        /// without retuning records. Raised to 0.65 together with LikeMid 0.29 on 12-16 (Yaniv + ChatGPT approved,
        /// reports/single-choice-2026-12-16.md): the best-fitting single beats the band's median song 64% of the time.
        /// </summary>
        public double FitKnee = 0.65;
        /// <summary>
        /// Multiplier on each song's hidden recorded resonance (1 = as drawn). Below 1 the record's fit matters more and
        /// luck less. Live resonance is not affected.
        /// </summary>
        public double ResonanceSpread = 1.0;
        /// <summary>Appeal at which half of new listeners like the recording.</summary>
        public double LikeMid = 0.29;
        /// <summary>Width of the liking S-curve (smaller = sharper).</summary>
        public double LikeWidth = 0.08;
        /// <summary>Band fans start a little warmer toward a new song.</summary>
        public double FanWarmth = 0.08;
        /// <summary>
        /// T78, live familiarity helps reach, not appeal: extra chance each week that a fan who already knows and likes the
        /// song from gigs hears the record (on top of the follow rate and promotion). Front-loads naturally: each fan hears
        /// it once.
        /// </summary>
        public double LiveFamiliarFollow = 0.6;
        /// <summary>T78: extra word of mouth from those live fans in the week they hear it, as a share of normal word of mouth.</summary>
        public double LiveFamiliarWom = 0.5;
        public double AppealNoise = 0.03;

        // ---- Listening and drift ----
        /// <summary>Attachment of the people who like it: clamp((appeal - LikeMid) * AttachSlope + AttachBase, 0, 1).</summary>
        public double AttachBase = 0.3;
        public double AttachSlope = 2.0;
        /// <summary>Plays a week per engaged listener: PlaysBase × (1 + PlaysAttach × attachment).</summary>
        public double PlaysBase = 1.2;
        public double PlaysAttach = 2.0;
        /// <summary>Weekly share of engaged listeners who stay: RetainLow at attachment 0 up to RetainHigh at 1.</summary>
        public double RetainLow = 0.72;
        public double RetainHigh = 0.95;
        /// <summary>Share of the newly engaged who become a lasting core, by attachment (×attachment²).</summary>
        public double CoreShare = 0.25;
        public double CoreRetain = 0.995;
        /// <summary>A core listener's plays a week.</summary>
        public double CorePlays = 0.8;

        // ---- Word of mouth ----
        /// <summary>Contacts next week per newly engaged listener: Wom × attachment.</summary>
        public double Wom = 1.55;
        /// <summary>Share of word of mouth that reaches other scenes (spread by world size).</summary>
        public double WomSpill = 0.12;
        /// <summary>
        /// 12-16 hits: word of mouth slows as a record leaves the band's own circle. Talk carries at full among the first
        /// WomCircleBase + WomCirclePerFan x (the band's fans in the scene) people who heard it, then fades toward WomBeyond of
        /// full: x(WomBeyond + (1 - WomBeyond) x circle / (circle + public who heard it)). Far from the band's circle a record
        /// people love still travels a long way, but it needs luck, radio, press, campaigns or sparks (none of them slowed) to
        /// break out; a bigger band's circle is bigger. 1 = no slowing, the ruling since T142 fixed
        /// the double counting it was covering for (was 0.6; reports/hits-2026-12-16.md).
        /// </summary>
        public double WomBeyond = 0.4;
        public double WomCircleBase = 1000;
        public double WomCirclePerFan = 3;

        // ---- Fans ----
        /// <summary>Share of newly engaged non-fans who become casual fans: FanConv × attachment.</summary>
        public double FanConv = 0.08;
        /// <summary>
        /// Conversion for a listener who already heard the band's other records without becoming a fan, as a share of FanConv.
        /// The share of a record's listeners who are new to the band is estimated from the other records' audiences in the scene.
        /// </summary>
        public double RepeatConversion = 0.3;

        // ---- Following (the band's own fans) ----
        /// <summary>
        /// Weekly share of fans not yet reached who hear a brand-new A-side. Its pull fades with age
        /// (×e^(−weeks/AttentionWeeks), squared) and is split with other fresh releases (÷ the sum of their pulls, at least 1, ^AttentionSplit),
        /// so singles released close together each reach fewer of the fans.
        /// </summary>
        public double FollowNewest = 0.5;
        public double AttentionWeeks = 4;
        /// <summary>How hard fresh releases compete: the pull is divided by (sum of fresh pulls)^AttentionSplit.</summary>
        public double AttentionSplit = 2;
        /// <summary>A B-side's fan rate as a share of its A-side's (most fans play the A-side).</summary>
        public double BSideFollow = 0.25;
        /// <summary>
        /// A B-side's share of the catalogue rate (fans exploring the back catalogue find the B-sides less often). Only its
        /// exposure changes: appeal, resonance and word of mouth from the people who do find it are the same as any record's.
        /// </summary>
        public double BSideCatalogue = 0.5;
        /// <summary>The weekly rate for older releases (the catalogue): new fans exploring, old ones coming back.</summary>
        public double FollowCatalogue = 0.04;
        /// <summary>With more A-sides out than this, the catalogue rate is shared: ×CatalogueSplit/(A-sides out).</summary>
        public double CatalogueSplit = 6;

        // ---- Promotion ----
        public int CampaignSmallCost = 150;
        public int CampaignBigCost = 600;
        public int VideoCost = 500;
        public int RadioPitchCost = 100;
        /// <summary>Week-one contacts; each later week is multiplied by the decay.</summary>
        public double CampaignSmallReach = 1500;
        public double CampaignBigReach = 6000;
        public double CampaignDecay = 0.55;
        public double VideoReach = 1200;
        public double VideoDecay = 0.93;
        /// <summary>Of campaign reach: shares going to the band's own following, to compatible scenes (by song fit) and general (by world size).</summary>
        public double CampaignFollowing = 0.2;
        public double CampaignCompatible = 0.5;
        public double VideoCompatible = 0.3;
        /// <summary>Promotion stops after this many weeks (after what was paid for, T174).</summary>
        public int PromotionWeeks = 26;
        /// <summary>
        /// T174, where new fans away from the home city live. Of each week's new listeners: those reached by a domestic push or a
        /// home station are in the home country (RadioHome of the station's), and word of mouth stays at home by WomHome x the
        /// share of the band's fans who are at home. Everyone else (sparks, videos, multinational pushes) is anywhere in the world.
        /// </summary>
        public double RadioHome = 0.9;
        public double WomHome = 0.7;

        // ---- Radio ----
        /// <summary>Weekly contacts while on a station's playlist, as a share of its scene's world size.</summary>
        public double RadioReach = 0.002;
        public double RadioDecay = 0.85;
        /// <summary>Weekly add chance for a pitched song with appeal at LikeMid; unpitched songs get ×UnpitchedFactor.</summary>
        public double RadioAddPitched = 0.08;
        public double RadioUnpitchedFactor = 0.04;
        /// <summary>Add chance ×e^((appeal-LikeMid)/RadioAppealScale).</summary>
        public double RadioAppealScale = 0.15;
        /// <summary>A pitch is open this many weeks.</summary>
        public int RadioPitchWeeks = 8;
        public double RadioDropBase = 0.08;
        public double RadioDropPerWeek = 0.03;
        /// <summary>Unpitched songs are considered only with at least this many weekly listens in the scene.</summary>
        public int RadioUnpitchedMinListens = 200;
        /// <summary>Stations favour bands people know: add chance ×(RadioUnknownFloor + (1 − floor) × fans/(fans + RadioKnownHalf)).</summary>
        public double RadioUnknownFloor = 0.15;
        public double RadioKnownHalf = 1500;

        // ---- Sparks ----
        /// <summary>Weekly spark chance per released recording at LikeMid appeal.</summary>
        public double SparkBase = 0.0015;
        /// <summary>×e^((appeal-LikeMid)/SparkAppealScale).</summary>
        public double SparkAppealScale = 0.15;
        /// <summary>The band's spark chance is shared across its catalogue: ×min(1, SparkCatalogue/recordings out).</summary>
        public double SparkCatalogue = 8;
        /// <summary>Each earlier spark multiplies the chance by this.</summary>
        public double SparkRepeatFactor = 0.25;
        /// <summary>Contacts from a spark, as a share of the scene's world size (log-normal around this).</summary>
        public double SparkSize = 0.012;
        public double SparkSizeSpread = 0.8;
        /// <summary>Chance the spark happens in a scene the band isn't known in.</summary>
        public double SparkElsewhere = 0.3;

        // ---- T176 heat: exposure breeds exposure ----
        /// <summary>Each Monday a recording's heat in every channel is multiplied by this.</summary>
        public double HeatDecay = 0.8;
        /// <summary>Word of mouth beyond the band's circle is lifted back toward full by min(1, HeatLift x the recording's total heat).</summary>
        public double HeatLift = 0.5;
        /// <summary>A spark or radio add is x(1 + HeatCross x heat in the other channels) likelier.</summary>
        public double HeatCross = 1.0;
        /// <summary>Heat a pickup adds to its channel: a spark (playlists), a radio add, a warm or better review (press), a crowd singing it back (live).</summary>
        public double HeatSpark = 1.0, HeatRadio = 1.0, HeatReview = 0.25, HeatLive = 0.5;
        /// <summary>A channel this hot counts toward "catching on" (two channels at once).</summary>
        public double HeatCatchingOn = 1.0;
        /// <summary>
        /// T176: how strongly a song's character steers which channel picks it up: x(1 + ChannelLean x (its channel attributes'
        /// average - 5) / 5), so 0.4..1.6 at 0.6. Catchy songs go to radio and playlists, complex and lyrical ones to the press,
        /// energetic sing-alongs to the live crowd.
        /// </summary>
        public double ChannelLean = 0.6;

        // ---- Popularity ----
        /// <summary>Popularity = PopularityPerDecade × log10(1 + people who care), capped at 100.</summary>
        public double PopularityPerDecade = 20;

        // ---- Moments (chart markers on the song page) ----
        /// <summary>
        /// A new peak is a moment (never a message) when the week beats the old peak by this factor, at least NewPeakGapWeeks
        /// after it, and the old peak had at least NewPeakMinListens: a second wave, not the first weeks' climb.
        /// </summary>
        public double NewPeakMargin = 1.25;
        public int NewPeakGapWeeks = 4;
        public int NewPeakMinListens = 50;
    }
}
