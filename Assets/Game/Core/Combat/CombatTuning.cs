namespace Riftborn.Core.Combat
{
    /// <summary>
    /// Global combat constants.
    /// </summary>
    /// <remarks>
    /// Gathered in one place so balance passes are a diff on a single file rather than an
    /// archaeology exercise. These are the numbers a designer will want to move first.
    /// </remarks>
    public static class CombatTuning
    {
        /// <summary>Simulation steps per second. Fixed, so frame rate never changes an outcome.</summary>
        public const float TickRate = 20f;

        public const float TickDelta = 1f / TickRate;

        /// <summary>A battle that runs this long is a stalemate and resolves as a loss.</summary>
        public const float MaxBattleDuration = 120f;

        /// <summary>Softness of the defence curve. Higher means each point of defence is worth less.</summary>
        public const float DefenseCurveConstant = 220f;

        /// <summary>Damage can never be reduced below this fraction of its pre-mitigation value.</summary>
        public const float MinimumDamageFraction = 0.05f;

        /// <summary>Guards against trigger chains driving themselves. Depth 3 is plenty for real content.</summary>
        public const int MaxTriggerDepth = 3;

        /// <summary>An attack charge may bank at most this multiple of the attack interval.</summary>
        public const float MaxBankedAttackCharge = 2f;

        /// <summary>Fraction of max health the hero recovers after clearing a normal encounter.</summary>
        public const float HealAfterNormalEncounter = 0.10f;

        /// <summary>Fraction of max health the hero recovers after clearing an elite encounter.</summary>
        public const float HealAfterEliteEncounter = 0.20f;
    }
}
