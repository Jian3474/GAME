using System.Collections.Generic;

namespace Riftborn.Core.Stats
{
    /// <summary>
    /// Base stats plus every modifier acting on them, with a cached final value per stat.
    /// </summary>
    /// <remarks>
    /// Final value = (base + flat) * (1 + sum of percentAdd) * product of (1 + percentMul), then clamped.
    ///
    /// Recomputation is lazy and whole-sheet: any change flips one dirty flag and the next
    /// <see cref="Get"/> rebuilds all stats in a single pass over the modifier list.
    /// With modifier counts in the tens this is far cheaper than per-stat bookkeeping,
    /// and it never gets out of sync — the failure mode of incremental accumulators.
    /// </remarks>
    public sealed class StatSheet
    {
        private readonly float[] _baseValues = new float[StatCatalog.Count];
        private readonly float[] _cachedValues = new float[StatCatalog.Count];
        private readonly List<ModifierEntry> _modifiers = new List<ModifierEntry>(16);

        private bool _dirty = true;

        public StatSheet()
        {
            for (int i = 0; i < StatCatalog.Count; i++)
            {
                _baseValues[i] = StatCatalog.DefaultValue((StatType)i);
            }
        }

        /// <summary>Raised whenever a value may have changed, so views can refresh without polling.</summary>
        public event System.Action Changed;

        public int ModifierCount => _modifiers.Count;

        public float GetBase(StatType stat)
        {
            return _baseValues[(int)stat];
        }

        public void SetBase(StatType stat, float value)
        {
            _baseValues[(int)stat] = value;
            MarkDirty();
        }

        public void AddBase(StatType stat, float delta)
        {
            _baseValues[(int)stat] += delta;
            MarkDirty();
        }

        public float Get(StatType stat)
        {
            if (_dirty)
            {
                Recalculate();
            }

            return _cachedValues[(int)stat];
        }

        public void AddModifier(StatModifier modifier, object source)
        {
            _modifiers.Add(new ModifierEntry(modifier, source));
            MarkDirty();
        }

        public void AddModifiers(IReadOnlyList<StatModifier> modifiers, object source)
        {
            if (modifiers == null)
            {
                return;
            }

            for (int i = 0; i < modifiers.Count; i++)
            {
                _modifiers.Add(new ModifierEntry(modifiers[i], source));
            }

            MarkDirty();
        }

        /// <summary>
        /// Removes every modifier registered under <paramref name="source"/>.
        /// This is how a status expiring, gear being unequipped or a run ending cleans up:
        /// sources own their modifiers, so nothing can leak.
        /// </summary>
        public int RemoveModifiersFrom(object source)
        {
            if (source == null)
            {
                return 0;
            }

            int removed = 0;
            for (int i = _modifiers.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_modifiers[i].Source, source))
                {
                    _modifiers.RemoveAt(i);
                    removed++;
                }
            }

            if (removed > 0)
            {
                MarkDirty();
            }

            return removed;
        }

        public void ClearModifiers()
        {
            if (_modifiers.Count == 0)
            {
                return;
            }

            _modifiers.Clear();
            MarkDirty();
        }

        /// <summary>Copies base values and modifiers into a fresh sheet. Used for snapshots and previews.</summary>
        public StatSheet Clone()
        {
            var clone = new StatSheet();
            System.Array.Copy(_baseValues, clone._baseValues, StatCatalog.Count);
            clone._modifiers.AddRange(_modifiers);
            clone._dirty = true;
            return clone;
        }

        private void MarkDirty()
        {
            _dirty = true;
            Changed?.Invoke();
        }

        private void Recalculate()
        {
            // Reset accumulators. Stack allocation is avoided; these are small and hot enough
            // that the arrays would be pooled before they showed up in a profile.
            var flat = new float[StatCatalog.Count];
            var percentAdd = new float[StatCatalog.Count];
            var percentMul = new float[StatCatalog.Count];
            for (int i = 0; i < StatCatalog.Count; i++)
            {
                percentMul[i] = 1f;
            }

            for (int i = 0; i < _modifiers.Count; i++)
            {
                StatModifier modifier = _modifiers[i].Modifier;
                int index = (int)modifier.Stat;
                switch (modifier.Op)
                {
                    case ModifierOp.Flat:
                        flat[index] += modifier.Value;
                        break;
                    case ModifierOp.PercentAdd:
                        percentAdd[index] += modifier.Value;
                        break;
                    case ModifierOp.PercentMul:
                        percentMul[index] *= 1f + modifier.Value;
                        break;
                }
            }

            for (int i = 0; i < StatCatalog.Count; i++)
            {
                float value = (_baseValues[i] + flat[i]) * (1f + percentAdd[i]) * percentMul[i];
                _cachedValues[i] = StatCatalog.Clamp((StatType)i, value);
            }

            _dirty = false;
        }

        private readonly struct ModifierEntry
        {
            public ModifierEntry(StatModifier modifier, object source)
            {
                Modifier = modifier;
                Source = source;
            }

            public StatModifier Modifier { get; }

            public object Source { get; }
        }
    }
}
