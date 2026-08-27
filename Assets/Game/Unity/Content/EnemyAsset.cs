using System;
using Riftborn.Core.Content;
using UnityEngine;

namespace Riftborn.Unity.Content
{
    [CreateAssetMenu(menuName = "Riftborn/Enemy", fileName = "Enemy", order = 1)]
    public sealed class EnemyAsset : ScriptableObject
    {
        [Tooltip("Stable lowercase snake_case id.")]
        public string Id;

        public string DisplayName;

        [TextArea(2, 4)]
        public string Description;

        public CombatantRank Rank = CombatantRank.Normal;

        [Header("Stats")]
        public StatEntry[] BaseStats = Array.Empty<StatEntry>();

        [Tooltip("Added once per stage level above 1.")]
        public StatEntry[] GrowthPerLevel = Array.Empty<StatEntry>();

        [Header("Kit")]
        public string[] AbilityIds = Array.Empty<string>();

        public TriggerData[] Triggers = Array.Empty<TriggerData>();
        public AmpData[] ConditionalAmps = Array.Empty<AmpData>();

        [Header("Rewards")]
        public int ExperienceReward = 10;

        public int GoldReward = 8;

        public string ColorHex = "#6B7280";

        public EnemyDefinition Build()
        {
            return new EnemyDefinition(Id, DisplayName)
            {
                Description = Description ?? string.Empty,
                Rank = Rank,
                BaseStats = ContentAssetUtility.ToStatBlock(BaseStats),
                GrowthPerLevel = ContentAssetUtility.ToStatBlock(GrowthPerLevel),
                AbilityIds = ContentAssetUtility.Clean(AbilityIds),
                Triggers = ContentAssetUtility.ToSpecs(Triggers),
                ConditionalAmps = ContentAssetUtility.ToSpecs(ConditionalAmps),
                ExperienceReward = ExperienceReward,
                GoldReward = GoldReward,
                ColorHex = ColorHex
            };
        }
    }
}
