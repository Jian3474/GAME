using System;

namespace Riftborn.Core.Content
{
    /// <summary>When a <see cref="TriggeredEffectSpec"/> fires.</summary>
    public enum TriggerKind
    {
        OnBattleStart = 0,

        /// <summary>A basic attack landed. The victim is the trigger target.</summary>
        OnBasicAttackHit = 1,

        /// <summary>Any damage landed, from any source.</summary>
        OnAnyHit = 2,

        OnCrit = 3,

        /// <summary>Killed an enemy. The victim is the trigger target.</summary>
        OnKill = 4,

        /// <summary>Took damage. The attacker is the trigger target.</summary>
        OnTakeDamage = 5,

        OnDodge = 6,

        OnAbilityCast = 7,

        /// <summary>Own health fell below <see cref="TriggeredEffectSpec.HealthThreshold"/>.</summary>
        OnHealthBelow = 8,

        /// <summary>Fires every <see cref="TriggeredEffectSpec.Interval"/> seconds.</summary>
        Periodic = 9
    }

    /// <summary>
    /// "When X happens, do Y." The backbone of roguelike run skills and item passives.
    /// </summary>
    /// <remarks>
    /// Blood Edge, Shadow Clone, Blood Explosion, Rift Momentum and boss enrage phases are all
    /// this one type with different data — no bespoke classes, no switch statement growing
    /// a case per card.
    /// </remarks>
    public sealed class TriggeredEffectSpec
    {
        public TriggerKind Trigger { get; set; }

        public float Chance { get; set; } = 1f;

        /// <summary>Minimum seconds between fires. Zero means uncapped.</summary>
        public float InternalCooldown { get; set; }

        /// <summary>Fire only every Nth qualifying event. Zero or one means every time.</summary>
        public int EveryNth { get; set; }

        /// <summary>Threshold for <see cref="TriggerKind.OnHealthBelow"/>, 0..1.</summary>
        public float HealthThreshold { get; set; } = 0.3f;

        /// <summary>Seconds between fires for <see cref="TriggerKind.Periodic"/>.</summary>
        public float Interval { get; set; } = 5f;

        public bool OncePerBattle { get; set; }

        /// <summary>Gate: the trigger target must carry this status. Null means no requirement.</summary>
        public string RequiresTargetStatusId { get; set; }

        public EffectSpec[] Effects { get; set; } = EffectSpec.None;

        /// <summary>Shown in tooltips and the battle log.</summary>
        public string Label { get; set; } = string.Empty;

        public static readonly TriggeredEffectSpec[] None = Array.Empty<TriggeredEffectSpec>();
    }
}
