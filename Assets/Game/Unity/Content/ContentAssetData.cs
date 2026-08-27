using System;
using System.Collections.Generic;
using Riftborn.Core.Content;
using Riftborn.Core.Stats;
using UnityEngine;

namespace Riftborn.Unity.Content
{
    /// <summary>
    /// Inspector-friendly mirrors of the Core content types, plus the conversions to them.
    /// </summary>
    /// <remarks>
    /// Core cannot reference UnityEngine, so it cannot carry <c>[SerializeField]</c> or derive
    /// from ScriptableObject. Rather than compromise the rules layer, authoring gets its own
    /// serializable shapes here and a one-way conversion into the real definitions.
    ///
    /// The cost is this file. The benefit is that the rules stay testable headlessly, content
    /// can later arrive from a downloaded JSON catalog through the same <see cref="IContentCatalog"/>,
    /// and no gameplay code ever holds a reference to an asset.
    /// </remarks>
    [Serializable]
    public struct StatEntry
    {
        public StatType Stat;
        public float Value;
    }

    [Serializable]
    public struct ModifierEntry
    {
        public StatType Stat;

        [Tooltip("Flat for percent-type stats (Crit Chance, Lifesteal). PercentAdd for magnitudes (Attack, Max Health).")]
        public ModifierOp Op;

        [Tooltip("PercentAdd uses 0.25 to mean +25%.")]
        public float Value;
    }

    [Serializable]
    public sealed class EffectSpecData
    {
        public EffectKind Kind = EffectKind.Damage;
        public EffectTarget Target = EffectTarget.Default;

        [Range(0f, 1f)]
        public float Chance = 1f;

        public string Label;

        [Header("Damage / Heal / Shield")]
        public DamageType DamageType = DamageType.Physical;

        public DamageTag Tags = DamageTag.Ability;

        [Tooltip("Multiple of the source's Attack. 2.4 means 240%.")]
        public float AttackScaling;

        public float SourceMaxHealthScaling;
        public float TargetMaxHealthScaling;
        public float FlatAmount;
        public bool CanCrit = true;
        public float ShieldDuration = 8f;

        [Header("Apply Status")]
        public string StatusId;

        public int StatusStacks = 1;

        [Tooltip("Negative uses the status definition's own duration.")]
        public float StatusDurationOverride = -1f;

        [Header("Summon")]
        public string SummonEnemyId;

        public int SummonCount = 1;
        public float SummonLifetime = 8f;

        [Range(0f, 2f)]
        public float SummonStatScale = 0.5f;

        public EffectSpec ToSpec()
        {
            return new EffectSpec
            {
                Kind = Kind,
                Target = Target,
                Chance = Chance,
                Label = string.IsNullOrEmpty(Label) ? null : Label,
                DamageType = DamageType,
                Tags = Tags,
                AttackScaling = AttackScaling,
                SourceMaxHealthScaling = SourceMaxHealthScaling,
                TargetMaxHealthScaling = TargetMaxHealthScaling,
                FlatAmount = FlatAmount,
                CanCrit = CanCrit,
                ShieldDuration = ShieldDuration,
                StatusId = StatusId,
                StatusStacks = StatusStacks,
                StatusDurationOverride = StatusDurationOverride,
                SummonEnemyId = SummonEnemyId,
                SummonCount = SummonCount,
                SummonLifetime = SummonLifetime,
                SummonStatScale = SummonStatScale
            };
        }
    }

    [Serializable]
    public sealed class TriggerData
    {
        public TriggerKind Trigger = TriggerKind.OnBasicAttackHit;

        [Tooltip("Shown in the battle log and on floating text.")]
        public string Label;

        [Range(0f, 1f)]
        public float Chance = 1f;

        [Tooltip("Minimum seconds between fires. Zero means uncapped.")]
        public float InternalCooldown;

        [Tooltip("Fire only every Nth qualifying event. Zero or one means every time.")]
        public int EveryNth;

        [Range(0f, 1f)]
        public float HealthThreshold = 0.3f;

        [Tooltip("Seconds between fires, for Periodic triggers.")]
        public float Interval = 5f;

        public bool OncePerBattle;

        [Tooltip("The trigger target must carry this status. Leave empty for no requirement.")]
        public string RequiresTargetStatusId;

        public EffectSpecData[] Effects = Array.Empty<EffectSpecData>();

        public TriggeredEffectSpec ToSpec()
        {
            return new TriggeredEffectSpec
            {
                Trigger = Trigger,
                Label = Label ?? string.Empty,
                Chance = Chance,
                InternalCooldown = InternalCooldown,
                EveryNth = EveryNth,
                HealthThreshold = HealthThreshold,
                Interval = Interval,
                OncePerBattle = OncePerBattle,
                RequiresTargetStatusId = string.IsNullOrEmpty(RequiresTargetStatusId) ? null : RequiresTargetStatusId,
                Effects = ContentAssetUtility.ToSpecs(Effects)
            };
        }
    }

    [Serializable]
    public sealed class AmpData
    {
        public AmpCondition Condition = AmpCondition.Always;
        public string Label;

        [Tooltip("Health fraction for the health conditions, 0..1.")]
        public float Threshold;

        public string StatusId;

        [Tooltip("None means the amp applies to any damage.")]
        public DamageTag RequiredTags = DamageTag.None;

        [Tooltip("0.5 means +50% damage.")]
        public float AmpPercent;

        public ConditionalAmpSpec ToSpec()
        {
            return new ConditionalAmpSpec
            {
                Condition = Condition,
                Label = Label ?? string.Empty,
                Threshold = Threshold,
                StatusId = StatusId,
                RequiredTags = RequiredTags,
                AmpPercent = AmpPercent
            };
        }
    }

    public static class ContentAssetUtility
    {
        public static StatBlock ToStatBlock(StatEntry[] entries)
        {
            var block = new StatBlock();
            if (entries == null)
            {
                return block;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                block.With(entries[i].Stat, entries[i].Value);
            }

            return block;
        }

        public static StatModifier[] ToModifiers(ModifierEntry[] entries)
        {
            if (entries == null || entries.Length == 0)
            {
                return Array.Empty<StatModifier>();
            }

            var modifiers = new StatModifier[entries.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                modifiers[i] = new StatModifier(entries[i].Stat, entries[i].Op, entries[i].Value);
            }

            return modifiers;
        }

        public static EffectSpec[] ToSpecs(EffectSpecData[] data)
        {
            if (data == null || data.Length == 0)
            {
                return EffectSpec.None;
            }

            var specs = new EffectSpec[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                specs[i] = data[i].ToSpec();
            }

            return specs;
        }

        public static TriggeredEffectSpec[] ToSpecs(TriggerData[] data)
        {
            if (data == null || data.Length == 0)
            {
                return TriggeredEffectSpec.None;
            }

            var specs = new TriggeredEffectSpec[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                specs[i] = data[i].ToSpec();
            }

            return specs;
        }

        public static ConditionalAmpSpec[] ToSpecs(AmpData[] data)
        {
            if (data == null || data.Length == 0)
            {
                return ConditionalAmpSpec.None;
            }

            var specs = new ConditionalAmpSpec[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                specs[i] = data[i].ToSpec();
            }

            return specs;
        }

        public static string[] Clean(string[] values)
        {
            if (values == null || values.Length == 0)
            {
                return Array.Empty<string>();
            }

            var cleaned = new List<string>(values.Length);
            for (int i = 0; i < values.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(values[i]))
                {
                    cleaned.Add(values[i].Trim());
                }
            }

            return cleaned.ToArray();
        }
    }
}
