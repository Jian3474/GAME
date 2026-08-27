using System.Collections.Generic;
using Riftborn.Core.Content;
using Riftborn.Core.Foundation;

namespace Riftborn.Core.Run
{
    /// <summary>
    /// A generated ladder of encounters: normals, an elite, more normals, a boss.
    /// </summary>
    /// <remarks>
    /// Deliberately the simplest thing that produces the pacing we are trying to prove:
    /// a decision every 20-40 seconds, a difficulty spike in the middle, and a boss that
    /// tests the build the player assembled. The board replaces this later; the shape it
    /// produces is the shape we are tuning against now.
    /// </remarks>
    public sealed class LinearEncounterSource : IEncounterSource
    {
        private readonly List<RunEncounter> _encounters = new List<RunEncounter>();

        /// <summary>Per-encounter health growth. Tracks the damage a typical build gains from cards.</summary>
        public const float HealthGrowthPerEncounter = 0.145f;

        /// <summary>Per-encounter offence growth. Deliberately far below health growth.</summary>
        public const float PowerGrowthPerEncounter = 0.06f;

        public LinearEncounterSource(
            IReadOnlyList<EncounterKind> pattern,
            IReadOnlyList<string> normalEnemyIds,
            IReadOnlyList<string> eliteEnemyIds,
            IReadOnlyList<string> bossEnemyIds,
            DeterministicRng rng,
            int stageLevel = 1)
        {
            for (int i = 0; i < pattern.Count; i++)
            {
                EncounterKind kind = pattern[i];

                // Geometric, not linear: the player's damage compounds as cards stack, so enemy
                // health has to compound too or every encounter after the fourth resolves instantly.
                var scaling = new EnemyScaling(
                    Pow(1f + HealthGrowthPerEncounter, i),
                    Pow(1f + PowerGrowthPerEncounter, i));

                string[] enemies;
                switch (kind)
                {
                    case EncounterKind.EliteBattle:
                        enemies = new[] { rng.Pick(eliteEnemyIds) };
                        break;

                    case EncounterKind.Boss:
                        enemies = new[] { rng.Pick(bossEnemyIds) };
                        break;

                    default:
                        // Later normal encounters send two enemies. The same threat split across
                        // two bodies rewards attack speed and area damage and punishes pure
                        // single-target burst, which is what makes card choices matter.
                        int enemyCount = i >= 3 && rng.Chance(0.5f) ? 2 : 1;
                        enemies = new string[enemyCount];
                        for (int e = 0; e < enemyCount; e++)
                        {
                            enemies[e] = rng.Pick(normalEnemyIds);
                        }

                        if (enemyCount > 1)
                        {
                            scaling = scaling.Multiplied(0.58f, 0.72f);
                        }

                        break;
                }

                var encounter = new RunEncounter(i, kind, enemies, stageLevel, scaling)
                {
                    Title = kind.DisplayName() + " " + (i + 1)
                };

                _encounters.Add(encounter);
            }
        }

        private static float Pow(float value, int exponent)
        {
            float result = 1f;
            for (int i = 0; i < exponent; i++)
            {
                result *= value;
            }

            return result;
        }

        public int Count => _encounters.Count;

        public RunEncounter GetEncounter(int index)
        {
            if (index < 0 || index >= _encounters.Count)
            {
                return null;
            }

            return _encounters[index];
        }

        public bool IsFinalEncounter(int index)
        {
            return index >= _encounters.Count - 1;
        }

        /// <summary>The default eight-encounter shape for the vertical slice.</summary>
        public static readonly EncounterKind[] DefaultPattern =
        {
            EncounterKind.NormalBattle,
            EncounterKind.NormalBattle,
            EncounterKind.NormalBattle,
            EncounterKind.EliteBattle,
            EncounterKind.NormalBattle,
            EncounterKind.NormalBattle,
            EncounterKind.EliteBattle,
            EncounterKind.Boss
        };
    }
}
