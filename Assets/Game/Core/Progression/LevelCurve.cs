namespace Riftborn.Core.Progression
{
    /// <summary>
    /// Experience required per hero level.
    /// </summary>
    /// <remarks>
    /// A polynomial curve rather than a hand-authored table: it stays smooth to level 500+
    /// without a designer maintaining hundreds of rows, and it is cheap to retune with two
    /// constants. Swap for a table-driven curve when live data says a specific band needs shaping.
    /// </remarks>
    public static class LevelCurve
    {
        public const int MaxLevel = 200;

        private const float BaseCost = 60f;
        private const float Exponent = 1.55f;

        /// <summary>Experience needed to advance from <paramref name="level"/> to the next.</summary>
        public static int ExperienceForNextLevel(int level)
        {
            if (level >= MaxLevel)
            {
                return int.MaxValue;
            }

            if (level < 1)
            {
                level = 1;
            }

            double cost = BaseCost * System.Math.Pow(level, Exponent);
            return (int)System.Math.Round(cost / 5d) * 5;
        }

        /// <summary>Total experience needed to reach <paramref name="level"/> from level 1.</summary>
        public static long TotalExperienceForLevel(int level)
        {
            long total = 0;
            for (int i = 1; i < level && i < MaxLevel; i++)
            {
                total += ExperienceForNextLevel(i);
            }

            return total;
        }
    }
}
