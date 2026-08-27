using System;

namespace Riftborn.Core.Content
{
    public enum EquipmentSlot
    {
        Weapon = 0,
        Helmet = 1,
        Armor = 2,
        Gloves = 3,
        Boots = 4,
        Accessory = 5
    }

    public static class EquipmentSlots
    {
        public const int Count = 6;

        public static readonly EquipmentSlot[] All =
        {
            EquipmentSlot.Weapon,
            EquipmentSlot.Helmet,
            EquipmentSlot.Armor,
            EquipmentSlot.Gloves,
            EquipmentSlot.Boots,
            EquipmentSlot.Accessory
        };

        public static string DisplayName(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.Weapon: return "Weapon";
                case EquipmentSlot.Helmet: return "Helmet";
                case EquipmentSlot.Armor: return "Armor";
                case EquipmentSlot.Gloves: return "Gloves";
                case EquipmentSlot.Boots: return "Boots";
                default: return "Accessory";
            }
        }
    }

    /// <summary>
    /// Authored template for a piece of gear.
    /// </summary>
    /// <remarks>
    /// High rarity must mean more than bigger numbers. <see cref="Triggers"/> and
    /// <see cref="ConditionalAmps"/> let a Legendary weapon *change the build* — the same
    /// mechanisms that power run skills, reused rather than reinvented. That is deliberate:
    /// one system to balance, one system to debug, one system to explain in a tooltip.
    /// </remarks>
    public sealed class EquipmentDefinition
    {
        public EquipmentDefinition(string id, string displayName, EquipmentSlot slot)
        {
            Id = id;
            DisplayName = displayName;
            Slot = slot;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public EquipmentSlot Slot { get; }

        public string Description { get; set; } = string.Empty;

        public Rarity Rarity { get; set; } = Rarity.Common;

        /// <summary>Stats at item level 1.</summary>
        public StatBlock BaseStats { get; set; } = StatBlock.Empty;

        /// <summary>Added per item level above 1.</summary>
        public StatBlock StatsPerLevel { get; set; } = StatBlock.Empty;

        public TriggeredEffectSpec[] Triggers { get; set; } = TriggeredEffectSpec.None;

        public ConditionalAmpSpec[] ConditionalAmps { get; set; } = ConditionalAmpSpec.None;

        /// <summary>Flavour line for the passive, shown in gold on the item card.</summary>
        public string PassiveText { get; set; } = string.Empty;

        /// <summary>Flavour line for the build-defining unique effect.</summary>
        public string UniqueText { get; set; } = string.Empty;

        public string IconId { get; set; } = string.Empty;
    }
}
