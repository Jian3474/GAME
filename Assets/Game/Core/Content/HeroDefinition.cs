using System;

namespace Riftborn.Core.Content
{
    /// <summary>
    /// Authored definition of a playable hero. Instance state lives in
    /// <see cref="Progression.HeroState"/>; this is the immutable template.
    /// </summary>
    public sealed class HeroDefinition
    {
        public HeroDefinition(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        public string Id { get; }

        public string DisplayName { get; }

        /// <summary>Archetype line shown under the name: "Void Assassin".</summary>
        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public Rarity Rarity { get; set; } = Rarity.Rare;

        public StatBlock BaseStats { get; set; } = StatBlock.Empty;

        /// <summary>Added once per level above 1.</summary>
        public StatBlock GrowthPerLevel { get; set; } = StatBlock.Empty;

        public string[] AbilityIds { get; set; } = Array.Empty<string>();

        /// <summary>Always-on identity passives, e.g. Azrael's low-health scaling.</summary>
        public TriggeredEffectSpec[] Passives { get; set; } = TriggeredEffectSpec.None;

        public ConditionalAmpSpec[] ConditionalAmps { get; set; } = ConditionalAmpSpec.None;

        /// <summary>Presentation key resolved by the Unity layer.</summary>
        public string PortraitId { get; set; } = string.Empty;

        /// <summary>Signature colour for UI accents and battle silhouette tint.</summary>
        public string ColorHex { get; set; } = "#8B5CF6";
    }
}
