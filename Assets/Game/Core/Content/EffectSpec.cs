using System;

namespace Riftborn.Core.Content
{
    public enum EffectKind
    {
        Damage = 0,
        Heal = 1,
        ApplyStatus = 2,
        Shield = 3,
        Summon = 4,
        ResetCooldowns = 5,
        Cleanse = 6
    }

    /// <summary>Who an effect resolves against.</summary>
    public enum EffectTarget
    {
        /// <summary>Whatever the surrounding context supplies (an ability's target, a trigger's victim).</summary>
        Default = 0,
        Self = 1,
        PrimaryEnemy = 2,
        LowestHealthEnemy = 3,
        HighestHealthEnemy = 4,
        RandomEnemy = 5,
        AllEnemies = 6,
        AllAllies = 7
    }

    /// <summary>
    /// One authored effect. Abilities, statuses, triggers, item passives and run skills
    /// all express what they *do* as a list of these.
    /// </summary>
    /// <remarks>
    /// This is the type that keeps content additions from needing new C# classes.
    /// A designer composes an ability out of EffectSpecs; the same spec runs whether it came
    /// from a ScriptableObject, a code-defined starter definition or a future remote config.
    /// </remarks>
    public sealed class EffectSpec
    {
        public EffectKind Kind { get; set; }

        public EffectTarget Target { get; set; } = EffectTarget.Default;

        /// <summary>Probability this effect resolves at all, 0..1.</summary>
        public float Chance { get; set; } = 1f;

        /// <summary>
        /// What to call this in the battle log and on floating text. When null the surrounding
        /// context supplies one — an ability's name, or a trigger's label.
        /// </summary>
        public string Label { get; set; }

        // ---- Damage / Heal / Shield ----

        public DamageType DamageType { get; set; } = DamageType.Physical;

        public DamageTag Tags { get; set; } = DamageTag.Ability;

        /// <summary>Multiple of the source's Attack stat.</summary>
        public float AttackScaling { get; set; }

        /// <summary>Multiple of the source's MaxHealth. Used by heals and shields.</summary>
        public float SourceMaxHealthScaling { get; set; }

        /// <summary>Multiple of the target's MaxHealth. Used by execute-style effects.</summary>
        public float TargetMaxHealthScaling { get; set; }

        public float FlatAmount { get; set; }

        public bool CanCrit { get; set; } = true;

        public float ShieldDuration { get; set; } = 8f;

        // ---- ApplyStatus ----

        public string StatusId { get; set; }

        public int StatusStacks { get; set; } = 1;

        /// <summary>Negative means "use the status definition's own duration".</summary>
        public float StatusDurationOverride { get; set; } = -1f;

        // ---- Summon ----

        public string SummonEnemyId { get; set; }

        public int SummonCount { get; set; } = 1;

        public float SummonLifetime { get; set; } = 8f;

        /// <summary>Summon stats are derived from the summoner, scaled by this. Keeps summons relevant all game.</summary>
        public float SummonStatScale { get; set; } = 0.5f;

        // ---- Factories ----
        // Content reads far better as Damage(2.4f, DamageType.Shadow) than as a ten-line object initialiser.

        public static EffectSpec Damage(
            float attackScaling,
            DamageType damageType = DamageType.Physical,
            DamageTag tags = DamageTag.Ability,
            EffectTarget target = EffectTarget.Default,
            bool canCrit = true)
        {
            return new EffectSpec
            {
                Kind = EffectKind.Damage,
                AttackScaling = attackScaling,
                DamageType = damageType,
                Tags = tags,
                Target = target,
                CanCrit = canCrit
            };
        }

        public static EffectSpec Status(
            string statusId,
            int stacks = 1,
            EffectTarget target = EffectTarget.Default,
            float chance = 1f)
        {
            return new EffectSpec
            {
                Kind = EffectKind.ApplyStatus,
                StatusId = statusId,
                StatusStacks = stacks,
                Target = target,
                Chance = chance
            };
        }

        public static EffectSpec Heal(float sourceMaxHealthScaling, EffectTarget target = EffectTarget.Self)
        {
            return new EffectSpec
            {
                Kind = EffectKind.Heal,
                SourceMaxHealthScaling = sourceMaxHealthScaling,
                Target = target,
                CanCrit = false
            };
        }

        public static EffectSpec Shield(float sourceMaxHealthScaling, float duration = 8f, EffectTarget target = EffectTarget.Self)
        {
            return new EffectSpec
            {
                Kind = EffectKind.Shield,
                SourceMaxHealthScaling = sourceMaxHealthScaling,
                ShieldDuration = duration,
                Target = target,
                CanCrit = false
            };
        }

        public static EffectSpec Summon(string enemyId, int count = 1, float lifetime = 8f, float statScale = 0.5f)
        {
            return new EffectSpec
            {
                Kind = EffectKind.Summon,
                SummonEnemyId = enemyId,
                SummonCount = count,
                SummonLifetime = lifetime,
                SummonStatScale = statScale,
                Target = EffectTarget.Self,
                CanCrit = false
            };
        }

        public static EffectSpec ResetCooldowns()
        {
            return new EffectSpec
            {
                Kind = EffectKind.ResetCooldowns,
                Target = EffectTarget.Self,
                CanCrit = false
            };
        }

        public static readonly EffectSpec[] None = Array.Empty<EffectSpec>();
    }
}
