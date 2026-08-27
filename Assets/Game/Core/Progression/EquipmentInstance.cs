using Riftborn.Core.Content;

namespace Riftborn.Core.Progression
{
    /// <summary>
    /// A specific item the player owns: which template, what level, what it rolled.
    /// </summary>
    /// <remarks>
    /// Split from <see cref="EquipmentDefinition"/> because thousands of instances share a few
    /// hundred templates. The instance carries only what varies — level and rolled stats — so a
    /// full inventory stays small in memory and in the save file.
    /// </remarks>
    public sealed class EquipmentInstance
    {
        public EquipmentInstance(string instanceId, string definitionId, EquipmentSlot slot, Rarity rarity)
        {
            InstanceId = instanceId;
            DefinitionId = definitionId;
            Slot = slot;
            Rarity = rarity;
            RolledStats = StatBlock.Empty;
        }

        public string InstanceId { get; }

        public string DefinitionId { get; }

        public EquipmentSlot Slot { get; }

        public Rarity Rarity { get; set; }

        public int Level { get; set; } = 1;

        /// <summary>Affixes rolled when the item dropped. Added on top of the template's stats.</summary>
        public StatBlock RolledStats { get; set; }

        /// <summary>
        /// Writes this item's contribution into a stat sheet as flat modifiers owned by the instance,
        /// so unequipping is a single <c>RemoveModifiersFrom(instance)</c> call.
        /// </summary>
        public void ApplyTo(Stats.StatSheet sheet, EquipmentDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            // Authored stats are literal. RarityCatalog.StatMultiplier guides the loot roller
            // when it generates RolledStats; applying it again here would silently double-dip
            // and make hand-authored numbers unreadable.
            definition.BaseStats.AddAsFlatModifiers(sheet, this);

            int levelsAbove = Level - 1;
            if (levelsAbove > 0)
            {
                definition.StatsPerLevel.AddAsFlatModifiers(sheet, this, levelsAbove);
            }

            RolledStats.AddAsFlatModifiers(sheet, this);
        }
    }
}
