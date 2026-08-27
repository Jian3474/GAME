namespace Riftborn.Core.Combat
{
    public enum BattleState
    {
        NotStarted = 0,
        Running = 1,
        Finished = 2
    }

    public enum BattleOutcome
    {
        Undecided = 0,
        Victory = 1,
        Defeat = 2,

        /// <summary>Neither side could finish the other. Counts as a loss, but reads differently to the player.</summary>
        Timeout = 3
    }

    /// <summary>Summary of a finished battle. What the run layer and the results screen consume.</summary>
    public readonly struct BattleResult
    {
        public BattleResult(
            BattleOutcome outcome,
            float duration,
            int ticks,
            float damageDealt,
            float damageTaken,
            float heroHealthRemaining,
            float heroMaxHealth,
            int kills)
        {
            Outcome = outcome;
            Duration = duration;
            Ticks = ticks;
            DamageDealt = damageDealt;
            DamageTaken = damageTaken;
            HeroHealthRemaining = heroHealthRemaining;
            HeroMaxHealth = heroMaxHealth;
            Kills = kills;
        }

        public BattleOutcome Outcome { get; }

        public float Duration { get; }

        public int Ticks { get; }

        public float DamageDealt { get; }

        public float DamageTaken { get; }

        public float HeroHealthRemaining { get; }

        public float HeroMaxHealth { get; }

        public int Kills { get; }

        public bool IsVictory => Outcome == BattleOutcome.Victory;

        /// <summary>Damage per second dealt by the player's side. The number balance passes watch.</summary>
        public float DamagePerSecond => Duration <= 0f ? 0f : DamageDealt / Duration;
    }
}
