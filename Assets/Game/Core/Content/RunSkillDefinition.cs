using System;
using Riftborn.Core.Stats;

namespace Riftborn.Core.Content
{
    /// <summary>
    /// A roguelike skill card offered after an encounter and active for the rest of the run.
    /// </summary>
    /// <remarks>
    /// Four data buckets cover essentially every card we want to write:
    ///   Modifiers        — "+25% Attack"
    ///   Triggers         — "attacks apply Bleed"
    ///   ConditionalAmps  — "enemies below 20% HP take +120% damage"
    ///   GrantsAbilityIds — "gain a new active ability"
    /// <see cref="BehaviorId"/> is the escape hatch for the rare card that genuinely needs code.
    /// If a new card reaches for it, first ask whether the data model is missing something reusable.
    /// </remarks>
    public sealed class RunSkillDefinition
    {
        public RunSkillDefinition(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string Description { get; set; } = string.Empty;

        public Rarity Rarity { get; set; } = Rarity.Common;

        /// <summary>Synergy keywords: "bleed", "crit", "shadow", "summon".</summary>
        public string[] Tags { get; set; } = Array.Empty<string>();

        /// <summary>How many times this card may be taken in one run.</summary>
        public int MaxStacks { get; set; } = 1;

        public StatModifier[] Modifiers { get; set; } = Array.Empty<StatModifier>();

        public TriggeredEffectSpec[] Triggers { get; set; } = TriggeredEffectSpec.None;

        public ConditionalAmpSpec[] ConditionalAmps { get; set; } = ConditionalAmpSpec.None;

        public string[] GrantsAbilityIds { get; set; } = Array.Empty<string>();

        /// <summary>Card is only offered once every one of these is already owned.</summary>
        public string[] RequiresSkillIds { get; set; } = Array.Empty<string>();

        /// <summary>Card is only offered from this encounter index onward.</summary>
        public int MinEncounterIndex { get; set; }

        /// <summary>Relative weight within its rarity bucket. 1 is neutral.</summary>
        public float DraftWeight { get; set; } = 1f;

        /// <summary>Optional key into a registry of hand-written behaviours.</summary>
        public string BehaviorId { get; set; }

        public string IconId { get; set; } = string.Empty;

        public bool HasTag(string tag)
        {
            for (int i = 0; i < Tags.Length; i++)
            {
                if (string.Equals(Tags[i], tag, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
