namespace Riftborn.Core.Stats
{
    /// <summary>How a stat should be presented and bounded.</summary>
    public enum StatDisplayKind
    {
        /// <summary>A raw magnitude: 1,284.</summary>
        Number,

        /// <summary>Stored 0..1, shown as 22.0%.</summary>
        Percent,

        /// <summary>A multiplier: 1.75x.</summary>
        Multiplier,

        /// <summary>A rate: 1.15/s.</summary>
        Rate
    }

    public readonly struct StatDescriptor
    {
        public StatDescriptor(
            StatType type,
            string displayName,
            StatDisplayKind displayKind,
            float defaultValue,
            float min,
            float max)
        {
            Type = type;
            DisplayName = displayName;
            DisplayKind = displayKind;
            DefaultValue = defaultValue;
            Min = min;
            Max = max;
        }

        public StatType Type { get; }

        public string DisplayName { get; }

        public StatDisplayKind DisplayKind { get; }

        public float DefaultValue { get; }

        public float Min { get; }

        public float Max { get; }
    }

    /// <summary>
    /// Metadata for every <see cref="StatType"/>: display name, formatting and hard bounds.
    /// </summary>
    /// <remarks>
    /// Caps live here rather than being scattered through combat code. Dodge caps at 75% and
    /// damage reduction at 85% so no amount of stacking produces an immortal character —
    /// a very common late-game idle-RPG failure.
    /// </remarks>
    public static class StatCatalog
    {
        /// <summary>Number of entries in <see cref="StatType"/>. Array sizes derive from this.</summary>
        public const int Count = 18;

        private static readonly StatDescriptor[] Descriptors = BuildDescriptors();

        public static StatDescriptor Get(StatType type)
        {
            return Descriptors[(int)type];
        }

        public static float DefaultValue(StatType type)
        {
            return Descriptors[(int)type].DefaultValue;
        }

        public static float Clamp(StatType type, float value)
        {
            StatDescriptor descriptor = Descriptors[(int)type];
            if (value < descriptor.Min)
            {
                return descriptor.Min;
            }

            return value > descriptor.Max ? descriptor.Max : value;
        }

        public static string DisplayName(StatType type)
        {
            return Descriptors[(int)type].DisplayName;
        }

        public static string Format(StatType type, float value)
        {
            StatDescriptor descriptor = Descriptors[(int)type];
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            switch (descriptor.DisplayKind)
            {
                case StatDisplayKind.Percent:
                    return (value * 100f).ToString("0.#", culture) + "%";
                case StatDisplayKind.Multiplier:
                    return value.ToString("0.##", culture) + "x";
                case StatDisplayKind.Rate:
                    return value.ToString("0.##", culture) + "/s";
                default:
                    return Foundation.GameMath.FormatCompact(value);
            }
        }

        private static StatDescriptor[] BuildDescriptors()
        {
            var descriptors = new StatDescriptor[Count];

            void Add(StatType type, string name, StatDisplayKind kind, float defaultValue, float min, float max)
            {
                descriptors[(int)type] = new StatDescriptor(type, name, kind, defaultValue, min, max);
            }

            Add(StatType.MaxHealth, "Health", StatDisplayKind.Number, 100f, 1f, float.MaxValue);
            Add(StatType.HealthRegen, "Health Regen", StatDisplayKind.Rate, 0f, 0f, float.MaxValue);
            Add(StatType.Attack, "Attack", StatDisplayKind.Number, 10f, 0f, float.MaxValue);
            Add(StatType.AttackSpeed, "Attack Speed", StatDisplayKind.Rate, 1f, 0.1f, 10f);
            Add(StatType.Defense, "Defense", StatDisplayKind.Number, 0f, 0f, float.MaxValue);
            Add(StatType.DamageReduction, "Damage Reduction", StatDisplayKind.Percent, 0f, 0f, 0.85f);
            Add(StatType.CritChance, "Crit Chance", StatDisplayKind.Percent, 0.05f, 0f, 1f);
            Add(StatType.CritDamage, "Crit Damage", StatDisplayKind.Multiplier, 1.5f, 1f, 100f);
            Add(StatType.Dodge, "Dodge", StatDisplayKind.Percent, 0f, 0f, 0.75f);
            Add(StatType.Lifesteal, "Lifesteal", StatDisplayKind.Percent, 0f, 0f, 1f);
            Add(StatType.SkillDamage, "Skill Damage", StatDisplayKind.Percent, 0f, -0.9f, float.MaxValue);
            Add(StatType.StatusDamage, "Status Damage", StatDisplayKind.Percent, 0f, -0.9f, float.MaxValue);
            Add(StatType.DamageAmp, "Damage Bonus", StatDisplayKind.Percent, 0f, -0.9f, float.MaxValue);
            Add(StatType.DamageTakenAmp, "Damage Taken", StatDisplayKind.Percent, 0f, -0.9f, float.MaxValue);
            Add(StatType.BossDamage, "Boss Damage", StatDisplayKind.Percent, 0f, -0.9f, float.MaxValue);
            Add(StatType.EliteDamage, "Elite Damage", StatDisplayKind.Percent, 0f, -0.9f, float.MaxValue);
            Add(StatType.CooldownReduction, "Cooldown Reduction", StatDisplayKind.Percent, 0f, 0f, 0.7f);
            Add(StatType.Luck, "Luck", StatDisplayKind.Number, 0f, 0f, float.MaxValue);

            return descriptors;
        }
    }
}
