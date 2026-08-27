using System;

namespace Riftborn.Core.Content
{
    /// <summary>
    /// An active ability fired automatically when off cooldown.
    /// </summary>
    /// <remarks>
    /// Auto battle means the player never presses this — so the *interesting* decision is
    /// which hero and which build feed it, not when it fires. That keeps ability data simple:
    /// a cooldown, a targeting rule and a list of effects.
    /// </remarks>
    public sealed class AbilityDefinition
    {
        public AbilityDefinition(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string Description { get; set; } = string.Empty;

        public float Cooldown { get; set; } = 6f;

        /// <summary>Cooldown remaining when a battle starts. Stops every fight opening identically.</summary>
        public float InitialCooldown { get; set; } = 2f;

        public EffectTarget Targeting { get; set; } = EffectTarget.LowestHealthEnemy;

        public EffectSpec[] Effects { get; set; } = EffectSpec.None;

        /// <summary>Seconds after a cast during which basic attacks are suppressed. Sells the animation.</summary>
        public float CastRecovery { get; set; } = 0.35f;

        /// <summary>When true the ability holds until a living enemy exists.</summary>
        public bool RequiresEnemyTarget { get; set; } = true;

        public string ColorHex { get; set; } = "#8B5CF6";

        public static readonly AbilityDefinition[] None = Array.Empty<AbilityDefinition>();
    }
}
