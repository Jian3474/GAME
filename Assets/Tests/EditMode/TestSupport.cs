using Riftborn.Core.Combat;
using Riftborn.Core.Content;
using Riftborn.Core.Foundation;
using Riftborn.Core.Progression;
using Riftborn.Core.Run;

namespace Riftborn.Tests
{
    /// <summary>
    /// Shared setup for the Core tests.
    /// </summary>
    /// <remarks>
    /// Every helper takes an explicit seed. Tests that depend on randomness must be able to
    /// reproduce a failure exactly, otherwise a flaky combat test gets muted instead of fixed.
    /// </remarks>
    public static class TestSupport
    {
        public const ulong DefaultSeed = 987654321UL;

        public static ContentCatalog Catalog()
        {
            return StarterContent.Build();
        }

        public static HeroState Varyn(int level = 1)
        {
            var state = new HeroState(StarterContent.HeroVaryn);
            state.SetLevel(level);
            return state;
        }

        /// <summary>Builds a battle of Varyn against one or more enemies at a fixed seed.</summary>
        public static BattleSimulation Battle(
            IContentCatalog catalog,
            HeroState hero,
            string enemyId,
            int enemyLevel = 1,
            ulong seed = DefaultSeed,
            RunLoadout loadout = null,
            IBattleEventSink sink = null,
            int enemyCount = 1)
        {
            var battle = new BattleSimulation(catalog, new DeterministicRng(seed), sink);

            Combatant heroCombatant = CombatantFactory.CreateHero(battle.NextCombatantId(), hero, catalog);
            loadout?.ApplyTo(heroCombatant, catalog);
            heroCombatant.RestoreToFull();
            battle.Add(heroCombatant);

            EnemyDefinition definition = catalog.GetEnemy(enemyId);
            for (int i = 0; i < enemyCount; i++)
            {
                battle.Add(CombatantFactory.CreateEnemy(
                    battle.NextCombatantId(),
                    definition,
                    enemyLevel,
                    catalog));
            }

            return battle;
        }

        public static RunLoadout LoadoutWith(IContentCatalog catalog, params string[] skillIds)
        {
            var loadout = new RunLoadout();
            for (int i = 0; i < skillIds.Length; i++)
            {
                loadout.Add(catalog.GetRunSkill(skillIds[i]), catalog);
            }

            return loadout;
        }

        public static RunController Run(
            IContentCatalog catalog,
            HeroState hero,
            ulong seed = DefaultSeed,
            RunSettings settings = null)
        {
            var random = new RunRandom(seed);

            var source = new LinearEncounterSource(
                LinearEncounterSource.DefaultPattern,
                StarterContent.NormalEnemyIds,
                StarterContent.EliteEnemyIds,
                StarterContent.BossEnemyIds,
                random.Map);

            return new RunController(catalog, hero, source, random, settings);
        }
    }
}
