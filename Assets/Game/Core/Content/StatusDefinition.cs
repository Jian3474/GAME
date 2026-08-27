using System;
using Riftborn.Core.Stats;

namespace Riftborn.Core.Content
{
    public enum StatusStackMode
    {
        /// <summary>Reapplying resets the timer. One instance at a time.</summary>
        Refresh = 0,

        /// <summary>Reapplying adds a stack (up to MaxStacks) and resets the timer.</summary>
        Stack = 1,

        /// <summary>Each application is its own instance with its own timer.</summary>
        Independent = 2
    }

    [Flags]
    public enum StatusFlags
    {
        None = 0,
        Buff = 1 << 0,
        Debuff = 1 << 1,

        /// <summary>Cannot act at all.</summary>
        Stun = 1 << 2,

        /// <summary>Cannot use abilities. Basic attacks still work.</summary>
        Silence = 1 << 3,

        /// <summary>Survives the end of an encounter, carrying into the next one.</summary>
        PersistsBetweenEncounters = 1 << 4
    }

    /// <summary>
    /// Buffs, debuffs, damage-over-time and crowd control are all one type.
    /// </summary>
    /// <remarks>
    /// Bleed, Poison, Burn, Enrage, Void Mark and Stun differ only in their data. Splitting
    /// them into separate classes would mean six code paths to maintain for one concept.
    /// </remarks>
    public sealed class StatusDefinition
    {
        public StatusDefinition(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string Description { get; set; } = string.Empty;

        public StatusStackMode StackMode { get; set; } = StatusStackMode.Refresh;

        public int MaxStacks { get; set; } = 1;

        public float Duration { get; set; } = 5f;

        /// <summary>Seconds between ticks. Zero means the status never ticks.</summary>
        public float TickInterval { get; set; }

        /// <summary>Resolved on every tick against the status holder.</summary>
        public EffectSpec[] TickEffects { get; set; } = EffectSpec.None;

        public bool TickScalesWithStacks { get; set; } = true;

        /// <summary>Applied to the holder's stat sheet while the status is active.</summary>
        public StatModifier[] Modifiers { get; set; } = Array.Empty<StatModifier>();

        public bool ModifiersScaleWithStacks { get; set; } = true;

        public StatusFlags Flags { get; set; } = StatusFlags.None;

        /// <summary>Presentation hint. The Unity layer maps this to an icon and tint.</summary>
        public string IconId { get; set; } = string.Empty;

        public string ColorHex { get; set; } = "#FFFFFF";

        public bool IsDebuff => (Flags & StatusFlags.Debuff) != 0;

        public bool PreventsAction => (Flags & StatusFlags.Stun) != 0;

        public bool PreventsAbilities => (Flags & (StatusFlags.Stun | StatusFlags.Silence)) != 0;
    }
}
