using System.Collections.Generic;

namespace BandCareer.Sim
{
    /// <summary>
    /// T175: what the band has earned, and the few facts that can't be read off the rest of the save (the best chart place,
    /// weeks at number one, the best week's listens, the lowest the money went). Nothing here changes how a career plays.
    /// </summary>
    public sealed class AchievementState
    {
        public List<EarnedAchievement> Earned = new List<EarnedAchievement>();
        /// <summary>Fact name -> its value kept over time.</summary>
        public Dictionary<string, double> Kept = new Dictionary<string, double>();
        /// <summary>Own tours already counted into the best and worst tour money.</summary>
        public List<int> ToursCounted = new List<int>();
        /// <summary>Ledger entries already run through for the lowest balance, and the balance after them.</summary>
        public int LedgerSeen;
        public long LedgerBalance;

        internal AchievementState Copy() => new AchievementState
        {
            Earned = StateCopy.List(Earned, e => e.Copy()),
            Kept = StateCopy.Dict(Kept, v => v),
            ToursCounted = StateCopy.List(ToursCounted, x => x),
            LedgerSeen = LedgerSeen,
            LedgerBalance = LedgerBalance,
        };
    }

    public sealed class EarnedAchievement
    {
        public string Id;
        public GameDate Date;
        /// <summary>The player has seen it come up.</summary>
        public bool Seen;

        internal EarnedAchievement Copy() => new EarnedAchievement { Id = Id, Date = Date, Seen = Seen };
    }
}
