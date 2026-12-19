using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>What the band is called for the fans it has: a ladder that runs from a new band to the whole world.</summary>
    public static class BandStatus
    {
        public static readonly (int Fans, string Name)[] Ladder =
        {
            (0, "New band"), (250, "Local band"), (1000, "Local favourites"), (5000, "Local sensation"), (25000, "Headliners"),
            (100000, "National act"), (500000, "Arena band"), (2000000, "Festival headliners"), (10000000, "World famous"),
        };

        public static int Fans(CareerState s) => s.Fans.Values.Sum(f => f.Everywhere);

        /// <summary>The highest rung this many fans reaches.</summary>
        public static int Rung(int fans) => Ladder.Count(r => fans >= r.Fans) - 1;
    }
}
