using System;
using Riftborn.Core.Content;
using UnityEngine;

namespace Riftborn.Unity.Content
{
    [CreateAssetMenu(menuName = "Riftborn/Equipment", fileName = "Equipment", order = 4)]
    public sealed class EquipmentAsset : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public EquipmentSlot Slot = EquipmentSlot.Weapon;

        [TextArea(2, 4)]
        public string Description;

        public Rarity Rarity = Rarity.Common;

        [Header("Stats")]
        [Tooltip("Literal values at item level 1. Rarity does not scale these.")]
        public StatEntry[] BaseStats = Array.Empty<StatEntry>();

        [Tooltip("Added per item level above 1.")]
        public StatEntry[] StatsPerLevel = Array.Empty<StatEntry>();

        [Header("Identity")]
        [Tooltip("High rarity must change the build, not only the numbers.")]
        public TriggerData[] Triggers = Array.Empty<TriggerData>();

        public AmpData[] ConditionalAmps = Array.Empty<AmpData>();

        [Tooltip("Flavour line for the passive, shown in gold on the item card.")]
        public string PassiveText;

        [Tooltip("Flavour line for the build-defining unique effect.")]
        public string UniqueText;

        public string IconId;

        public EquipmentDefinition Build()
        {
            return new EquipmentDefinition(Id, DisplayName, Slot)
            {
                Description = Description ?? string.Empty,
                Rarity = Rarity,
                BaseStats = ContentAssetUtility.ToStatBlock(BaseStats),
                StatsPerLevel = ContentAssetUtility.ToStatBlock(StatsPerLevel),
                Triggers = ContentAssetUtility.ToSpecs(Triggers),
                ConditionalAmps = ContentAssetUtility.ToSpecs(ConditionalAmps),
                PassiveText = PassiveText ?? string.Empty,
                UniqueText = UniqueText ?? string.Empty,
                IconId = IconId ?? string.Empty
            };
        }
    }
}
