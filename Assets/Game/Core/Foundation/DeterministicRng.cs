using System;
using System.Collections.Generic;

namespace Riftborn.Core.Foundation
{
    /// <summary>
    /// PCG32 pseudo-random generator.
    /// Deterministic, tiny state, cheap to advance, and — unlike <c>System.Random</c> —
    /// guaranteed to produce identical output on every platform and runtime version.
    /// That guarantee is what makes runs reproducible, replays possible and
    /// offline battle simulation trustworthy.
    /// </summary>
    public sealed class DeterministicRng
    {
        private const ulong Multiplier = 6364136223846793005UL;

        private ulong _state;
        private ulong _increment;

        public DeterministicRng(ulong seed, ulong stream = 1UL)
        {
            Reseed(seed, stream);
        }

        /// <summary>Raw state, exposed so an in-progress run can be saved and resumed bit-exactly.</summary>
        public ulong State => _state;

        public ulong Increment => _increment;

        public void Reseed(ulong seed, ulong stream)
        {
            unchecked
            {
                _state = 0UL;
                _increment = (stream << 1) | 1UL;
                NextUInt();
                _state += seed;
                NextUInt();
            }
        }

        public void RestoreState(ulong state, ulong increment)
        {
            _state = state;
            _increment = increment | 1UL;
        }

        public uint NextUInt()
        {
            unchecked
            {
                ulong old = _state;
                _state = old * Multiplier + _increment;
                uint xorShifted = (uint)(((old >> 18) ^ old) >> 27);
                int rotation = (int)(old >> 59);
                return (xorShifted >> rotation) | (xorShifted << ((-rotation) & 31));
            }
        }

        /// <summary>Uniform float in [0, 1).</summary>
        public float NextFloat()
        {
            // 24 bits of mantissa: the largest range that maps to float without bias.
            return (NextUInt() >> 8) * (1.0f / 16777216.0f);
        }

        /// <summary>Uniform float in [min, max).</summary>
        public float NextFloat(float min, float max)
        {
            return min + NextFloat() * (max - min);
        }

        /// <summary>Uniform int in [minInclusive, maxExclusive).</summary>
        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                return minInclusive;
            }

            uint range = (uint)(maxExclusive - minInclusive);

            // Rejection sampling removes modulo bias. Loops are vanishingly rare.
            uint threshold = (uint)(-(int)range) % range;
            while (true)
            {
                uint value = NextUInt();
                if (value >= threshold)
                {
                    return minInclusive + (int)(value % range);
                }
            }
        }

        public int NextInt(int maxExclusive)
        {
            return NextInt(0, maxExclusive);
        }

        /// <summary>Returns true with the given probability. <paramref name="probability"/> is 0..1.</summary>
        public bool Chance(float probability)
        {
            if (probability <= 0f)
            {
                return false;
            }

            if (probability >= 1f)
            {
                return true;
            }

            return NextFloat() < probability;
        }

        public T Pick<T>(IReadOnlyList<T> items)
        {
            if (items == null || items.Count == 0)
            {
                throw new ArgumentException("Cannot pick from an empty collection.", nameof(items));
            }

            return items[NextInt(items.Count)];
        }

        /// <summary>In-place Fisher-Yates shuffle.</summary>
        public void Shuffle<T>(IList<T> items)
        {
            if (items == null)
            {
                return;
            }

            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = NextInt(i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }

        /// <summary>
        /// Picks an index from a weight table. Non-positive weights are skipped.
        /// Returns -1 when every weight is non-positive.
        /// </summary>
        public int PickWeighted(IReadOnlyList<float> weights)
        {
            if (weights == null || weights.Count == 0)
            {
                return -1;
            }

            float total = 0f;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] > 0f)
                {
                    total += weights[i];
                }
            }

            if (total <= 0f)
            {
                return -1;
            }

            float roll = NextFloat() * total;
            for (int i = 0; i < weights.Count; i++)
            {
                float weight = weights[i];
                if (weight <= 0f)
                {
                    continue;
                }

                roll -= weight;
                if (roll < 0f)
                {
                    return i;
                }
            }

            // Floating point drift only; fall back to the last positive weight.
            for (int i = weights.Count - 1; i >= 0; i--)
            {
                if (weights[i] > 0f)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
