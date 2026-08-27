namespace Riftborn.Core.Stats
{
    /// <summary>How a modifier combines with others targeting the same stat.</summary>
    public enum ModifierOp
    {
        /// <summary>Added to the base value before any multiplication. "+40 Attack".</summary>
        Flat = 0,

        /// <summary>Summed with every other PercentAdd on that stat, then applied once. "+25% Attack".</summary>
        PercentAdd = 1,

        /// <summary>Multiplied separately. Rare and powerful — reserved for Legendary+ effects.</summary>
        PercentMul = 2
    }

    /// <summary>
    /// A single stat change from a single source.
    /// </summary>
    /// <remarks>
    /// Convention (see ARCHITECTURE.md §9): percent-type stats such as CritChance and Lifesteal
    /// are stored 0..1 and modified with <see cref="ModifierOp.Flat"/>. Magnitude stats such as
    /// Attack and MaxHealth are modified with <see cref="ModifierOp.PercentAdd"/> where
    /// 0.25 means +25%. Mixing these up is the easiest balance bug to write, so keep to it.
    /// </remarks>
    public readonly struct StatModifier
    {
        public StatModifier(StatType stat, ModifierOp op, float value)
        {
            Stat = stat;
            Op = op;
            Value = value;
        }

        public StatType Stat { get; }

        public ModifierOp Op { get; }

        public float Value { get; }

        public static StatModifier Flat(StatType stat, float value)
        {
            return new StatModifier(stat, ModifierOp.Flat, value);
        }

        public static StatModifier Percent(StatType stat, float value)
        {
            return new StatModifier(stat, ModifierOp.PercentAdd, value);
        }

        public static StatModifier Multiplicative(StatType stat, float value)
        {
            return new StatModifier(stat, ModifierOp.PercentMul, value);
        }

        /// <summary>Human-readable form for tooltips: "+25% Attack", "+12% Crit Chance".</summary>
        public string Describe()
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            string name = StatCatalog.DisplayName(Stat);
            StatDisplayKind kind = StatCatalog.Get(Stat).DisplayKind;

            switch (Op)
            {
                case ModifierOp.Flat:
                    if (kind == StatDisplayKind.Percent)
                    {
                        return Sign(Value) + (Value * 100f).ToString("0.#", culture) + "% " + name;
                    }

                    return Sign(Value) + Foundation.GameMath.FormatCompact(Value) + " " + name;

                case ModifierOp.PercentAdd:
                    return Sign(Value) + (Value * 100f).ToString("0.#", culture) + "% " + name;

                default:
                    return Sign(Value) + (Value * 100f).ToString("0.#", culture) + "% " + name + " (multiplicative)";
            }
        }

        private static string Sign(float value)
        {
            return value >= 0f ? "+" : "-";
        }
    }
}
