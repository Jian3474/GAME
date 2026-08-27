namespace Riftborn.Core.Stats
{
    /// <summary>
    /// Every numeric property a combatant can have.
    /// </summary>
    /// <remarks>
    /// Values are explicit and must never be reordered or reused — they are written into save files.
    /// Append new stats at the end and bump <see cref="StatCatalog"/> alongside.
    /// </remarks>
    public enum StatType
    {
        MaxHealth = 0,
        HealthRegen = 1,

        Attack = 2,
        AttackSpeed = 3,

        Defense = 4,
        DamageReduction = 5,

        CritChance = 6,
        CritDamage = 7,

        Dodge = 8,
        Lifesteal = 9,

        /// <summary>Amplifies damage tagged <see cref="Content.DamageTag.Ability"/>.</summary>
        SkillDamage = 10,

        /// <summary>Amplifies damage tagged <see cref="Content.DamageTag.DamageOverTime"/>.</summary>
        StatusDamage = 11,

        /// <summary>Amplifies all outgoing damage.</summary>
        DamageAmp = 12,

        /// <summary>Amplifies incoming damage. Debuffs such as Void Mark raise this on their target.</summary>
        DamageTakenAmp = 13,

        BossDamage = 14,
        EliteDamage = 15,

        CooldownReduction = 16,

        /// <summary>Biases loot quality and card rarity rolls.</summary>
        Luck = 17
    }
}
