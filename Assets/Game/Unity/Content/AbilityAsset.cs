using System;
using Riftborn.Core.Content;
using UnityEngine;

namespace Riftborn.Unity.Content
{
    [CreateAssetMenu(menuName = "Riftborn/Ability", fileName = "Ability", order = 11)]
    public sealed class AbilityAsset : ScriptableObject
    {
        [Tooltip("Stable lowercase snake_case id.")]
        public string Id;

        public string DisplayName;

        [TextArea(2, 4)]
        public string Description;

        public float Cooldown = 6f;

        [Tooltip("Cooldown remaining when a battle starts, so fights do not all open identically.")]
        public float InitialCooldown = 2f;

        public EffectTarget Targeting = EffectTarget.LowestHealthEnemy;

        [Tooltip("Seconds after a cast during which basic attacks are suppressed.")]
        public float CastRecovery = 0.35f;

        public bool RequiresEnemyTarget = true;
        public string ColorHex = "#8B5CF6";

        public EffectSpecData[] Effects = Array.Empty<EffectSpecData>();

        public AbilityDefinition Build()
        {
            return new AbilityDefinition(Id, DisplayName)
            {
                Description = Description ?? string.Empty,
                Cooldown = Cooldown,
                InitialCooldown = InitialCooldown,
                Targeting = Targeting,
                CastRecovery = CastRecovery,
                RequiresEnemyTarget = RequiresEnemyTarget,
                ColorHex = ColorHex,
                Effects = ContentAssetUtility.ToSpecs(Effects)
            };
        }
    }
}
