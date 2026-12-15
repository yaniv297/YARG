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
        /// <summary>Door split: the band's share of the venue's costs, pounds per place, on top of tiers.gigCost. Half empty loses.</summary>
        public double[] DoorCostPerPlaceByTier = { 1, 1.5, 2, 3, 4 };
        /// <summary>Ticket prices for a band nobody knows yet.</summary>
        public int[] TicketByTier = { 6, 10, 16, 25, 35 };
        /// <summary>A well-known band's tickets cost up to this much more: from StatureFromFans local fans up to StatureFullFans (log scale).</summary>
        public double StatureTicketMax = 0.3;
        public double StatureFromFans = 100;
        public double StatureFullFans = 10000;

        // ---- Merch (T128): pounds a head after merch costs ----
        public double MerchLocal = 0.25;
        public double MerchCasual = 0.5;
        public double MerchEstablished = 1.5;
        public double MerchDevoted = 3.5;
        /// <summary>Extra in a packed house (x the atmosphere, 0..1).</summary>
        public double MerchPackedLift = 0.2;
    }
}
