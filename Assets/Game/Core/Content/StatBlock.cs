using System.Collections.Generic;
using Riftborn.Core.Stats;

namespace Riftborn.Core.Content
{
    public readonly struct StatValue
    {
        public StatValue(StatType stat, float value)
        {
            Stat = stat;
            Value = value;
        }

        public StatType Stat { get; }

        public float Value { get; }
    }

    /// <summary>
    /// A sparse set of stat values — used for base stats, per-level growth and item stats.
    /// </summary>
    /// <remarks>
    /// Sparse rather than a dense 18-float array because most content touches three or four
    /// stats, and a sparse list is what a designer sees in the Inspector: only the rows that matter.
    /// </remarks>
    public sealed class StatBlock
    {
        private readonly List<StatValue> _values;

        public StatBlock()
        {
            _values = new List<StatValue>();
        }

        public StatBlock(IEnumerable<StatValue> values)
        {
            _values = new List<StatValue>(values);
        }

        public static StatBlock Empty => new StatBlock();

        public IReadOnlyList<StatValue> Values => _values;

        public int Count => _values.Count;

        public StatBlock With(StatType stat, float value)
        {
            for (int i = 0; i < _values.Count; i++)
            {
                if (_values[i].Stat == stat)
                {
                    _values[i] = new StatValue(stat, value);
                    return this;
                }
            }

            _values.Add(new StatValue(stat, value));
            return this;
        }

        public float Get(StatType stat, float fallback = 0f)
        {
            for (int i = 0; i < _values.Count; i++)
            {
                if (_values[i].Stat == stat)
                {
                    return _values[i].Value;
                }
            }

            return fallback;
        }

        /// <summary>Writes these values into a sheet's base values, scaled by <paramref name="scale"/>.</summary>
        public void ApplyAsBase(StatSheet sheet, float scale = 1f)
        {
            for (int i = 0; i < _values.Count; i++)
            {
                StatValue value = _values[i];
                sheet.SetBase(value.Stat, value.Value * scale);
            }
        }

        /// <summary>Adds these values on top of a sheet's base values, scaled by <paramref name="scale"/>.</summary>
        public void AddToBase(StatSheet sheet, float scale = 1f)
        {
            for (int i = 0; i < _values.Count; i++)
            {
                StatValue value = _values[i];
                sheet.AddBase(value.Stat, value.Value * scale);
            }
        }

        /// <summary>Converts to flat modifiers — how equipment contributes without touching base stats.</summary>
        public void AddAsFlatModifiers(StatSheet sheet, object source, float scale = 1f)
        {
            for (int i = 0; i < _values.Count; i++)
            {
                StatValue value = _values[i];
                sheet.AddModifier(StatModifier.Flat(value.Stat, value.Value * scale), source);
            }
        }
    }
}
