using NUnit.Framework;
using Riftborn.Core.Foundation;

namespace Riftborn.Tests
{
    [TestFixture]
    public class DeterministicRngTests
    {
        [Test]
        public void SameSeedProducesSameSequence()
        {
            var a = new DeterministicRng(42UL);
            var b = new DeterministicRng(42UL);

            for (int i = 0; i < 500; i++)
            {
                Assert.AreEqual((int)a.NextUInt(), (int)b.NextUInt(), "Sequence diverged at index " + i);
            }
        }

        [Test]
        public void DifferentStreamsDiverge()
        {
            var combat = new DeterministicRng(42UL, 1UL);
            var loot = new DeterministicRng(42UL, 2UL);

            bool diverged = false;
            for (int i = 0; i < 16; i++)
            {
                if (combat.NextUInt() != loot.NextUInt())
                {
                    diverged = true;
                    break;
                }
            }

            Assert.IsTrue(diverged, "Streams sharing a seed must not produce identical output.");
        }

        [Test]
        public void NextFloatStaysInRange()
        {
            var rng = new DeterministicRng(7UL);
            for (int i = 0; i < 5000; i++)
            {
                float value = rng.NextFloat();
                Assert.GreaterOrEqual(value, 0f);
                Assert.Less(value, 1f);
            }
        }

        [Test]
        public void NextIntCoversWholeRangeWithoutEscaping()
        {
            var rng = new DeterministicRng(11UL);
            var seen = new bool[5];

            for (int i = 0; i < 4000; i++)
            {
                int value = rng.NextInt(0, 5);
                Assert.GreaterOrEqual(value, 0);
                Assert.Less(value, 5);
                seen[value] = true;
            }

            for (int i = 0; i < seen.Length; i++)
            {
                Assert.IsTrue(seen[i], "Value " + i + " never appeared.");
            }
        }

        [Test]
        public void ChanceApproximatesRequestedProbability()
        {
            var rng = new DeterministicRng(99UL);
            int hits = 0;
            const int trials = 20000;

            for (int i = 0; i < trials; i++)
            {
                if (rng.Chance(0.25f))
                {
                    hits++;
                }
            }

            double rate = (double)hits / trials;
            Assert.AreEqual(0.25d, rate, 0.02d, "25% chance produced " + rate);
        }

        [Test]
        public void PickWeightedRespectsWeights()
        {
            var rng = new DeterministicRng(5UL);
            var weights = new[] { 90f, 10f, 0f };
            var counts = new int[3];

            for (int i = 0; i < 10000; i++)
            {
                counts[rng.PickWeighted(weights)]++;
            }

            Assert.AreEqual(0, counts[2], "A zero weight must never be selected.");
            Assert.AreEqual(0.90d, counts[0] / 10000d, 0.02d);
        }

        [Test]
        public void RestoreStateResumesSequence()
        {
            var rng = new DeterministicRng(1234UL);
            for (int i = 0; i < 20; i++)
            {
                rng.NextUInt();
            }

            ulong state = rng.State;
            ulong increment = rng.Increment;
            uint expected = rng.NextUInt();

            var restored = new DeterministicRng(0UL);
            restored.RestoreState(state, increment);

            Assert.AreEqual((int)expected, (int)restored.NextUInt(), "A saved run must resume bit-exactly.");
        }
    }

    [TestFixture]
    public class GameMathTests
    {
        [Test]
        public void DefenseNeverFullyNegatesDamage()
        {
            float multiplier = GameMath.DefenseMultiplier(1_000_000f, 220f);
            Assert.Greater(multiplier, 0f, "Defence must never reach total immunity.");
            Assert.Less(multiplier, 0.01f);
        }

        [Test]
        public void DefenseMultiplierDiminishes()
        {
            float first = GameMath.DefenseMultiplier(0f, 220f) - GameMath.DefenseMultiplier(100f, 220f);
            float second = GameMath.DefenseMultiplier(400f, 220f) - GameMath.DefenseMultiplier(500f, 220f);
            Assert.Greater(first, second, "Each point of defence must be worth less than the last.");
        }

        [Test]
        public void CompactFormattingMatchesHudExpectations()
        {
            Assert.AreEqual("1,284", GameMath.FormatCompact(1284d));
            Assert.AreEqual("18.4K", GameMath.FormatCompact(18400d));
            Assert.AreEqual("2.8M", GameMath.FormatCompact(2_800_000d));
            Assert.AreEqual("0", GameMath.FormatCompact(0d));
            Assert.AreEqual("-500", GameMath.FormatCompact(-500d));
        }
    }
}
