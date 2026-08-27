using Riftborn.Core.Stats;

namespace Riftborn.Core.Progression
{
    /// <summary>
    /// Collapses a full stat sheet into the single number the player watches go up.
    /// </summary>
    /// <remarks>
    /// Power is the most-read number in the game, so it has to behave: monotonic (no upgrade
    /// ever lowers it), roughly proportional to real combat strength, and stable across
    /// balance passes. The weights below are a first pass to be validated against simulated
    /// clear times — not sacred.
    ///
    /// It is presentation, never an input to combat. Nothing in the damage pipeline reads it.
    /// </remarks>
    public static class PowerRating
    {
        public static double Compute(StatSheet stats)
        {
            if (stats == null)
            {
                return 0d;
            }

            double power = 0d;

            power += stats.Get(StatType.MaxHealth) * 0.45d;
            power += stats.Get(StatType.Attack) * 9.0d;
            power += stats.Get(StatType.Defense) * 5.0d;

            // Attack speed is multiplicative with everything else, so it is priced against a 1.0 baseline.
            power += (stats.Get(StatType.AttackSpeed) - 1f) * 420d;

            power += stats.Get(StatType.CritChance) * 700d;
            power += (stats.Get(StatType.CritDamage) - 1.5f) * 420d;

            power += stats.Get(StatType.Dodge) * 520d;
            power += stats.Get(StatType.DamageReduction) * 640d;
            power += stats.Get(StatType.Lifesteal) * 480d;

            power += stats.Get(StatType.SkillDamage) * 330d;
            power += stats.Get(StatType.StatusDamage) * 260d;
            power += stats.Get(StatType.DamageAmp) * 640d;
            power += stats.Get(StatType.BossDamage) * 180d;
            power += stats.Get(StatType.EliteDamage) * 140d;
            power += stats.Get(StatType.CooldownReduction) * 300d;

            return power < 0d ? 0d : power;
        }

        public static string Format(double power)
        {
            return Foundation.GameMath.FormatCompact(power);
        }
    }
}
