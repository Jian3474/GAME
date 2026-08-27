using System;

namespace Riftborn.Core.Content
{
    public sealed class EnemyDefinition
    {
        public EnemyDefinition(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string Description { get; set; } = string.Empty;

        public CombatantRank Rank { get; set; } = CombatantRank.Normal;

        public StatBlock BaseStats { get; set; } = StatBlock.Empty;

        /// <summary>Added once per level above 1. Lets one definition cover an entire difficulty ladder.</summary>
        public StatBlock GrowthPerLevel { get; set; } = StatBlock.Empty;

        public string[] AbilityIds { get; set; } = Array.Empty<string>();

        public TriggeredEffectSpec[] Triggers { get; set; } = TriggeredEffectSpec.None;

        public ConditionalAmpSpec[] ConditionalAmps { get; set; } = ConditionalAmpSpec.None;

        public int ExperienceReward { get; set; } = 10;

        public int GoldReward { get; set; } = 8;

        public string ColorHex { get; set; } = "#6B7280";
    }
}
