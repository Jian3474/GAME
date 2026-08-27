namespace Riftborn.Core.Content
{
    /// <summary>
    /// How much an encounter inflates an enemy above its authored numbers.
    /// </summary>
    /// <remarks>
    /// Health and offence scale on separate curves, and that split is deliberate.
    ///
    /// A single multiplier makes late-run enemies both spongy *and* lethal, so the difficulty
    /// spike lands as "I got deleted" rather than "I needed a better build". Growing health
    /// roughly in step with the player's expected damage keeps encounter length flat across a
    /// run, while growing offence far more slowly keeps the fight readable and survivable —
    /// the player loses to attrition and bad picks, which they can learn from.
    /// </remarks>
    public readonly struct EnemyScaling
    {
        public EnemyScaling(float healthScale, float powerScale)
        {
            HealthScale = healthScale <= 0f ? 1f : healthScale;
            PowerScale = powerScale <= 0f ? 1f : powerScale;
        }

        public static readonly EnemyScaling None = new EnemyScaling(1f, 1f);

        /// <summary>Multiplies Max Health.</summary>
        public float HealthScale { get; }

        /// <summary>Multiplies Attack and Defense. Attack speed and crit are never scaled.</summary>
        public float PowerScale { get; }

        public EnemyScaling Multiplied(float healthFactor, float powerFactor)
        {
            return new EnemyScaling(HealthScale * healthFactor, PowerScale * powerFactor);
        }
    }
}
