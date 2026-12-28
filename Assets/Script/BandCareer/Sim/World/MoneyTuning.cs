namespace BandCareer.Sim
{
    /// <summary>MONEY (T127 onward). Placeholders for CareerSim.</summary>
    public sealed class MoneyTuning
    {
        /// <summary>The band members' day jobs: into the band pot every Monday, whatever the band does.</summary>
        public int DayJobsPerWeek = 40;

        // ---- Venue deals (T128). Arrays are indexed by tier - 1. ----
        /// <summary>The usual deal for a venue of each size (DealKinds); a venue's own "deal" wins. Flat fees are tiers.fee.</summary>
        public string[] DealByTier = { "flat", "guarantee", "door", "door", "door" };
        public int[] GuaranteeByTier = { 60, 80, 300, 800, 1800 };
        /// <summary>On top of the guarantee: the band's share of every ticket.</summary>
        public double[] GuaranteeShareByTier = { 0.15, 0.15, 0.1, 0.1, 0.1 };
        /// <summary>Door split: what is left of each ticket for the band after tax, the promoter and the crew.</summary>
        public double[] DoorShareByTier = { 0.25, 0.25, 0.25, 0.25, 0.25 };
        /// <summary>Door split: the band's share of the venue's costs, pounds per place, on top of tiers.gigCost. Half empty loses, even at a known band's prices.</summary>
        public double[] DoorCostPerPlaceByTier = { 1, 1.5, 2.6, 4, 5.4 };
        /// <summary>Ticket prices for a band nobody knows yet.</summary>
        public int[] TicketByTier = { 6, 10, 16, 25, 35 };
        /// <summary>A well-known band's tickets cost up to this much more: from StatureFromFans local fans up to StatureFullFans (log scale).</summary>
        public double StatureTicketMax = 0.3;
        public double StatureFromFans = 100;
        public double StatureFullFans = 10000;

        /// <summary>
        /// T143 promoter-backed gigs: the promoter carries every cost (nothing reserved, the band can't lose) and the band gets
        /// this share of the ticket money. Self-promoted pays more when the room fills and loses when it doesn't.
        /// </summary>
        public double PromoterShare = 0.05;

        /// <summary>
        /// T145: promoting a show. Newcomers who hear of it and want to come = ShowPromoReach x pounds ^ ShowPromoPower x how well
        /// the band fits the people it reaches (1 at ShowPromoFit). No cap, but every pound does a little less, and money spent on
        /// other shows here in the last ShowPromoDays counts as already spent (the same people saw those posters).
        /// </summary>
        public double ShowPromoReach = 2;
        /// <summary>What the band's first T-shirts cost. Until they're made, or a record is out, there's no merch. 0 = always merch.</summary>
        public int ShirtsCost = 100;
        public double ShowPromoPower = 0.7;
        public double ShowPromoFit = 0.35;
        public double ShowPromoDays = 60;
        /// <summary>T145: the casual fans who'd have missed it: up to this much more of them, half of it at ShowPromoFansHalf pounds.</summary>
        public double ShowPromoFans = 0.25;
        public double ShowPromoFansHalf = 400;

        /// <summary>
        /// T131: promoting a record. Week-one contacts = the channel's reach x pounds ^ ChannelPower (so every pound does a little
        /// less, with no cap on the budget), fading each week like any campaign. Local and press run out of people: never more than
        /// their audience. Money spent in the same channel in the last ChannelDays counts as already spent (the same readers).
        /// </summary>
        public double ChannelPower = 0.8;
        public double LocalReach = 30;
        public double PressReach = 24;
        public double NationalReach = 34;
        public double LocalAudience = 40000;
        public double PressAudience = 60000;
        public double ChannelDays = 182;
        /// <summary>
        /// T174: a domestic push runs out of country: national publicity at home never reaches more than NationalAudience new
        /// people. A multinational push reaches MultinationalReach as many a pound, with specialist press abroad holding
        /// MultinationalAudience times as many readers and national publicity abroad no limit.
        /// </summary>
        public double NationalAudience = 150000;
        public double MultinationalReach = 0.6;
        public double MultinationalAudience = 3;
        /// <summary>Of each channel's contacts: the band's own following, the scenes the record suits; the rest goes to everyone.</summary>
        public double[] LocalSplit = { 0.35, 0.5 };
        public double[] PressSplit = { 0.05, 0.9 };
        public double[] NationalSplit = { 0.1, 0.3 };
        /// <summary>A plugger's effect on a station's add chance: (pounds / the old pitch's price) ^ this. The song still has to suit the station.</summary>
        public double RadioPluggerPower = 0.35;

        /// <summary>T132: the milestones. A standard album's songs (for "a year of record money pays for an album"), and how many times the day jobs a year of music must make.</summary>
        public int AlbumSongs = 10;
        public double BeatsJobsBy = 3;

        // ---- Merch (T128): pounds a head after merch costs ----
        public double MerchLocal = 0.25;
        public double MerchCasual = 0.5;
        public double MerchEstablished = 1.5;
        public double MerchDevoted = 3.5;
        /// <summary>Extra in a packed house (x the atmosphere, 0..1).</summary>
        public double MerchPackedLift = 0.2;

        // ---- Recording (T126, T130). Arrays indexed by studio level: home, basic studio, professional. ----
        /// <summary>Price of recording one song (a re-take too), for a standard band's song (recording demands 2).</summary>
        public int[] StudioPricePerSong = { 30, 150, 500 };
        /// <summary>The price x this, by the song's recording demands 1..5 (T126; unrated = 2).</summary>
        public double[] DemandsCost = { 0.7, 1, 1.4, 1.9, 2.5 };
        /// <summary>
        /// Recorded appeal per studio step from basic (home -1, professional +1), x what the song needs (0..1): a better studio
        /// helps a demanding song more and a simple one hardly at all; never the song's character (the same in every scene).
        /// </summary>
        public double StudioLift = 0.04;
        /// <summary>What a song needs from the studio, 0..1: this share from its recording demands ((d-1)/4), the rest from its complexity or dynamics (the higher, /10).</summary>
        public double NeedFromDemands = 0.75;
        /// <summary>A song that needs more than this from the studio can fall short there (by level; 1 = never).</summary>
        public double[] ShortcomingFromNeed = { 0.5, 0.75, 1 };
        /// <summary>Chance of a shortcoming for a song that needs everything (scaled down to 0 at the level's threshold), and what it costs in appeal.</summary>
        public double ShortcomingChance = 0.4;
        public double ShortcomingCost = 0.03;

        // ---- Records (T129) ----
        /// <summary>Pounds per listen of any released recording, for good.</summary>
        public double PerListen = 0.004;
        /// <summary>What the band keeps of one copy.</summary>
        public double SinglePrice = 1;
        public double EpPrice = 4;
        public double AlbumPrice = 7;
        /// <summary>Share of the fans who have heard a beloved record who buy it.</summary>
        public double BuyDevoted = 0.8;
        public double BuyEstablished = 0.4;
        /// <summary>A record nobody loves sells this much of that to the same fans.</summary>
        public double BuyUnloved = 0.3;
        /// <summary>A record is beloved when this share of everyone who heard it is in its lasting core.</summary>
        public double LovedCoreShare = 0.2;
        /// <summary>Share of the people who keep coming back to it who buy it, fans or not.</summary>
        public double BuyKeepers = 0.08;
        /// <summary>Singles sell to this share of the people an album would.</summary>
        public double SingleBuyShare = 0.5;
        /// <summary>Weekly share of the people who would own it but don't yet who buy: in the first weeks, then for good.</summary>
        public int FreshSalesWeeks = 6;
        public double FreshSalesRate = 0.25;
        public double CatalogueSalesRate = 0.03;
        /// <summary>Owners who drift off each week; somebody new takes their place.</summary>
        public double OwnersLostPerWeek = 0.002;
        /// <summary>A release has its own lines in the ledger this long; then it joins the back catalogue's.</summary>
        public int OwnLineWeeks = 52;
    }
}
