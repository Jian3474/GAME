using System;
using Riftborn.Core.Content;
using UnityEngine;

namespace Riftborn.Unity.Content
{
    [CreateAssetMenu(menuName = "Riftborn/Synergy", fileName = "Synergy", order = 3)]
    public sealed class SynergyAsset : ScriptableObject
    {
        public string Id;
        public string DisplayName;

        [TextArea(2, 4)]
        public string Description;

        public Rarity Rarity = Rarity.Legendary;

        [Tooltip("Every listed card must be owned. Leave empty to match on a tag instead.")]
        public string[] RequiredSkillIds = Array.Empty<string>();

        [Tooltip("Alternative match: own at least Required Tag Count distinct cards with this tag.")]
        public string RequiredTag;

        public int RequiredTagCount = 3;

        [Header("Reward")]
        public ModifierEntry[] Modifiers = Array.Empty<ModifierEntry>();

        public TriggerData[] Triggers = Array.Empty<TriggerData>();
        public AmpData[] ConditionalAmps = Array.Empty<AmpData>();

        public string ColorHex = "#F0A93B";

        public SynergyDefinition Build()
        {
            return new SynergyDefinition(Id, DisplayName)
            {
                Description = Description ?? string.Empty,
                Rarity = Rarity,
                RequiredSkillIds = ContentAssetUtility.Clean(RequiredSkillIds),
                RequiredTag = string.IsNullOrEmpty(RequiredTag) ? null : RequiredTag,
                RequiredTagCount = RequiredTagCount,
                Modifiers = ContentAssetUtility.ToModifiers(Modifiers),
                Triggers = ContentAssetUtility.ToSpecs(Triggers),
                ConditionalAmps = ContentAssetUtility.ToSpecs(ConditionalAmps),
                ColorHex = ColorHex
            };
        }
    }
}
