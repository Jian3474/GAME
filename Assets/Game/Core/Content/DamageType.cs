using System;

namespace Riftborn.Core.Content
{
    /// <summary>
    /// Damage schools. Resistances and affinities key off these.
    /// </summary>
    /// <remarks>
    /// MVP content only uses Physical and Shadow, but the pipeline reads the type from the
    /// packet everywhere, so adding Fire/Holy resistance later is data plus one lookup —
    /// never a change to call sites.
    /// </remarks>
    public enum DamageType
    {
        Physical = 0,
        Shadow = 1,
        Fire = 2,
        Holy = 3,
        Poison = 4,
        Arcane = 5,

        /// <summary>Ignores defence and reduction. Use sparingly.</summary>
        True = 6
    }

    /// <summary>
    /// Classifies a damage instance so amps can target it precisely.
    /// "+40% Skill Damage" and "+50% Damage Over Time" are the same mechanism reading these bits.
    /// </summary>
    [Flags]
    public enum DamageTag
    {
        None = 0,
        BasicAttack = 1 << 0,
        Ability = 1 << 1,
        DamageOverTime = 1 << 2,
        Summon = 1 << 3,
        AreaOfEffect = 1 << 4,
        Reflect = 1 << 5,

        /// <summary>Damage produced by a triggered effect rather than a deliberate action.</summary>
        Triggered = 1 << 6
    }
}
