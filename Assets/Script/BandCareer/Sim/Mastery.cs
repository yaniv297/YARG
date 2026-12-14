namespace BandCareer.Sim
{
    public enum AttemptStatus
    {
        Started = 0,
        Completed = 1,
        Abandoned = 2,
    }

    public static class Mastery
    {
        public const int MasteredAt = 100;

        /// <summary>
        /// Mastery earned by one performance. <paramref name="percent"/> is 0..1.
        /// </summary>
        public static int PointsFor(bool completed, bool failed, bool fullCombo, double percent)
        {
            if (!completed || failed)
            {
                return 0;
            }

            if (fullCombo)
            {
                return 100;
            }

            if (percent >= 0.98) return 65;
            if (percent >= 0.95) return 50;
            if (percent >= 0.90) return 34;
            if (percent >= 0.80) return 20;
            return 10;
        }

        public static bool IsMastered(int points) => points >= MasteredAt;
    }
}
