using Riftborn.Core.Content;
using Riftborn.Core.Progression;
using Riftborn.Core.Stats;

namespace Riftborn.Core.Combat
{
    /// <summary>
    /// Builds battle-ready <see cref="Combatant"/>s from authored definitions and saved state.
    /// </summary>
    /// <remarks>
    /// Construction lives here rather than in constructors because a combatant is assembled from
    /// several sources — definition, level, stars, equipment, run skills — and the assembly order
    /// matters: base stats must be final before health is filled, or a hero spawns at the wrong HP.
    /// </remarks>
    public static class CombatantFactory
    {
        /// <summary>Builds the player's hero. Run skills are layered on afterwards by RunLoadout.</summary>
        public static Combatant CreateHero(int id, HeroState state, IContentCatalog catalog)
        {
            HeroDefinition definition = catalog.GetHero(state.DefinitionId);

            var combatant = new Combatant(id, definition.Id, definition.DisplayName, Team.Player, CombatantRank.Hero)
            {
                ColorHex = definition.ColorHex,
                BasicAttackDamageType = DamageType.Physical
            };

            float starScale = state.StarMultiplier;
            definition.BaseStats.ApplyAsBase(combatant.Stats, starScale);

            int levelsAbove = state.Level - 1;
            if (levelsAbove > 0)
            {
                definition.GrowthPerLevel.AddToBase(combatant.Stats, starScale * levelsAbove);
            }

            ApplyEquipment(combatant, state, catalog);

            for (int i = 0; i < definition.AbilityIds.Length; i++)
            {
                combatant.AddAbility(catalog.GetAbility(definition.AbilityIds[i]));
            }

            combatant.AddTriggers(definition.Passives, definition);
            combatant.AddConditionalAmps(definition.ConditionalAmps);

            combatant.RestoreToFull();
            return combatant;
        }

        public static Combatant CreateEnemy(
            int id,
            EnemyDefinition definition,
            int level,
            IContentCatalog catalog)
        {
            return CreateEnemy(id, definition, level, catalog, EnemyScaling.None);
        }

        public static Combatant CreateEnemy(
            int id,
            EnemyDefinition definition,
            int level,
            IContentCatalog catalog,
            EnemyScaling scaling)
        {
            var combatant = new Combatant(id, definition.Id, definition.DisplayName, Team.Enemy, definition.Rank)
            {
                ColorHex = definition.ColorHex
            };

            definition.BaseStats.ApplyAsBase(combatant.Stats);

            int levelsAbove = level - 1;
            if (levelsAbove > 0)
            {
                definition.GrowthPerLevel.AddToBase(combatant.Stats, levelsAbove);
            }

            ApplyScaling(combatant.Stats, scaling);

            for (int i = 0; i < definition.AbilityIds.Length; i++)
            {
                combatant.AddAbility(catalog.GetAbility(definition.AbilityIds[i]));
            }

            combatant.AddTriggers(definition.Triggers, definition);
            combatant.AddConditionalAmps(definition.ConditionalAmps);

            combatant.RestoreToFull();
            return combatant;
        }

        /// <summary>
        /// Builds a summon whose stats derive from its summoner rather than from a fixed table.
        /// </summary>
        /// <remarks>
        /// Deriving from the owner is what keeps summons relevant at every power level. A flat
        /// stat block would make Morrigan's minions irrelevant twenty levels after she unlocks them.
        /// </remarks>
        public static Combatant CreateSummon(
            int id,
            EnemyDefinition definition,
            Combatant owner,
            float statScale,
            float lifetime,
            IContentCatalog catalog)
        {
            var combatant = new Combatant(id, definition.Id, definition.DisplayName, owner.Team, CombatantRank.Summon)
            {
                ColorHex = definition.ColorHex,
                OwnerId = owner.Id,
                Lifetime = lifetime
            };

            combatant.Stats.SetBase(StatType.MaxHealth, owner.MaxHealth * statScale);
            combatant.Stats.SetBase(StatType.Attack, owner.Stats.Get(StatType.Attack) * statScale);
            combatant.Stats.SetBase(StatType.Defense, owner.Stats.Get(StatType.Defense) * statScale);
            combatant.Stats.SetBase(StatType.AttackSpeed, owner.Stats.Get(StatType.AttackSpeed));
            combatant.Stats.SetBase(StatType.CritChance, owner.Stats.Get(StatType.CritChance));
            combatant.Stats.SetBase(StatType.CritDamage, owner.Stats.Get(StatType.CritDamage));

            // A summon's own definition can still override or add flavour stats.
            definition.BaseStats.AddAsFlatModifiers(combatant.Stats, definition);

            for (int i = 0; i < definition.AbilityIds.Length; i++)
            {
                combatant.AddAbility(catalog.GetAbility(definition.AbilityIds[i]));
            }

            combatant.AddTriggers(definition.Triggers, definition);
            combatant.AddConditionalAmps(definition.ConditionalAmps);

            combatant.RestoreToFull();
            return combatant;
        }

        /// <summary>
        /// Applies encounter scaling to an enemy's finished base stats.
        /// Attack speed and crit are left alone on purpose: inflating them makes enemies
        /// unreadable rather than harder, and it interacts badly with stun and dodge budgets.
        /// </summary>
        private static void ApplyScaling(StatSheet stats, EnemyScaling scaling)
        {
            stats.SetBase(StatType.MaxHealth, stats.GetBase(StatType.MaxHealth) * scaling.HealthScale);
            stats.SetBase(StatType.Attack, stats.GetBase(StatType.Attack) * scaling.PowerScale);
            stats.SetBase(StatType.Defense, stats.GetBase(StatType.Defense) * scaling.PowerScale);
        }

        /// <summary>Re-applies every equipped item's stats. Called on build and after a gear change.</summary>
        public static void ApplyEquipment(Combatant combatant, HeroState state, IContentCatalog catalog)
        {
            for (int i = 0; i < EquipmentSlots.All.Length; i++)
            {
                EquipmentInstance item = state.GetEquipped(EquipmentSlots.All[i]);
                if (item == null)
                {
                    continue;
                }

                EquipmentDefinition definition = catalog.GetEquipment(item.DefinitionId);
                item.ApplyTo(combatant.Stats, definition);
                combatant.AddTriggers(definition.Triggers, item);
                combatant.AddConditionalAmps(definition.ConditionalAmps);
            }
        }

        /// <summary>
        /// Builds a stat sheet for a hero without creating a combatant.
        /// Used by the meta UI to show Power and stat previews outside battle.
        /// </summary>
        public static StatSheet BuildHeroStatSheet(HeroState state, IContentCatalog catalog)
        {
            HeroDefinition definition = catalog.GetHero(state.DefinitionId);
            var sheet = new StatSheet();

            float starScale = state.StarMultiplier;
            definition.BaseStats.ApplyAsBase(sheet, starScale);

            int levelsAbove = state.Level - 1;
            if (levelsAbove > 0)
            {
                definition.GrowthPerLevel.AddToBase(sheet, starScale * levelsAbove);
            }

            for (int i = 0; i < EquipmentSlots.All.Length; i++)
            {
                EquipmentInstance item = state.GetEquipped(EquipmentSlots.All[i]);
                if (item == null)
                {
                    continue;
                }

                item.ApplyTo(sheet, catalog.GetEquipment(item.DefinitionId));
            }

            return sheet;
        }
    }
}
