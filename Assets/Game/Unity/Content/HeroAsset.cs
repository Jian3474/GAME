using System;
using Riftborn.Core.Content;
using UnityEngine;

namespace Riftborn.Unity.Content
{
    [CreateAssetMenu(menuName = "Riftborn/Hero", fileName = "Hero", order = 0)]
    public sealed class HeroAsset : ScriptableObject
    {
        [Tooltip("Stable lowercase snake_case id, e.g. varyn.")]
        public string Id;

        public string DisplayName;

        [Tooltip("Archetype line shown under the name, e.g. Void Assassin.")]
        public string Title;

        [TextArea(3, 6)]
        public string Description;

        public Rarity Rarity = Rarity.Rare;

        [Header("Stats")]
        public StatEntry[] BaseStats = Array.Empty<StatEntry>();

        [Tooltip("Added once per level above 1.")]
        public StatEntry[] GrowthPerLevel = Array.Empty<StatEntry>();

        [Header("Kit")]
        public string[] AbilityIds = Array.Empty<string>();

        [Tooltip("Always-on identity passives.")]
        public TriggerData[] Passives = Array.Empty<TriggerData>();

        public AmpData[] ConditionalAmps = Array.Empty<AmpData>();

        [Header("Presentation")]
        public string PortraitId;

        public string ColorHex = "#8B5CF6";

        public HeroDefinition Build()
        {
            return new HeroDefinition(Id, DisplayName)
            {
                Title = Title ?? string.Empty,
                Description = Description ?? string.Empty,
                Rarity = Rarity,
                BaseStats = ContentAssetUtility.ToStatBlock(BaseStats),
                GrowthPerLevel = ContentAssetUtility.ToStatBlock(GrowthPerLevel),
                AbilityIds = ContentAssetUtility.Clean(AbilityIds),
                Passives = ContentAssetUtility.ToSpecs(Passives),
                ConditionalAmps = ContentAssetUtility.ToSpecs(ConditionalAmps),
                PortraitId = PortraitId ?? string.Empty,
                ColorHex = ColorHex
            };
        }
    }
}
