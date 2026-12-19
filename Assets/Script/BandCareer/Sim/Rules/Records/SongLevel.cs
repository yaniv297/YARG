using System;

namespace BandCareer.Sim
{
    /// <summary>
    /// How big a song is, as it's shown (Yaniv, 2026-12-19: "this scale should be more clear"): the number of people who care
    /// about it, a name for that, and what comes next. The rules still work on their own 0..100 score.
    /// </summary>
    public static class SongLevel
    {
        public static readonly (string Name, int People)[] Ladder =
        {
            ("Barely heard", 1), ("A few fans", 25), ("Local favourite", 250), ("Caught on", 1000), ("Popular", 10000),
            ("Hit", 100000), ("Huge hit", 1000000), ("All-time classic", 10000000),
        };

        /// <summary>The rung this many people is on, or -1 for nobody.</summary>
        public static int Rung(double people)
        {
            int rung = -1;
            for (int i = 0; i < Ladder.Length && people >= Ladder[i].People; i++) rung = i;
            return rung;
        }

        /// <summary>A count said roughly: two figures of it (837 is 840, 12,345 is 12,000).</summary>
        public static int Roughly(double people)
        {
            if (people < 100) return (int) Math.Round(people);
            double unit = Math.Pow(10, Math.Floor(Math.Log10(people)) - 1);
            return (int) (Math.Round(people / unit) * unit);
        }
    }

    public sealed partial class Career
    {
        /// <summary>The people who care about a song now: the count the popularity score is worked from, without its ceiling.</summary>
        public double PeopleWhoCare(CareerState state, string songKey)
        {
            double live = Listening.LiveCare(state, songKey);
            var rec = Reception.ReleasedRecording(state, songKey);
            return rec == null ? live : Math.Max(Listening.Care(World, state, rec), live);
        }
    }
}
