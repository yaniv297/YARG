namespace BandCareer.Sim
{
    /// <summary>
    /// PACKED-rooms (T97): how full the room is becomes part of the night. A continuous curve of fill (attendance /
    /// capacity; demand above capacity counts as packed): no effect at Mid, full effect at High and above, the opposite at
    /// Low and below. Small rooms feel it fully, big halls less (SensitivityByTier). A nuance, never a big bonus.
    /// </summary>
    public sealed class AtmosphereTuning
    {
        public double Low = 0.25;
        public double Mid = 0.6;
        public double High = 0.95;
        /// <summary>Venue tier 1..5 -> how much the room's fullness matters there (a sweaty pub most, a seated hall least).</summary>
        public double[] SensitivityByTier = { 1.0, 1.0, 0.85, 0.65, 0.5 };
        /// <summary>Added to every crowd group's reaction at full atmosphere (+) or a dead room (-).</summary>
        public double Reaction = 0.04;
        /// <summary>Every conversion step x (1 + this x atmosphere).</summary>
        public double Conversion = 0.25;
        /// <summary>Extra buzz for a sell-out.</summary>
        public double SoldOutBuzz = 0.05;
        /// <summary>People turned away come to the band's next London gig at this share of them.</summary>
        public double TurnedAwayReturn = 0.5;
        /// <summary>Weeks for half of the turned-away keenness to fade.</summary>
        public double TurnedAwayWeeks = 6;
        /// <summary>A venue the band sold out asks for this much less of its capacity per sell-out, up to SoldOutAcceptCap.</summary>
        public double SoldOutAcceptBonus = 0.03;
        public double SoldOutAcceptCap = 0.1;
    }
}
