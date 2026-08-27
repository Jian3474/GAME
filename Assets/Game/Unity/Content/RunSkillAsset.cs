using System;
using Riftborn.Core.Content;
using UnityEngine;

namespace Riftborn.Unity.Content
{
    /// <summary>
    /// A roguelike card, authored in the Inspector.
    /// </summary>
    /// <remarks>
    /// This is the content type that will grow the fastest — hundreds of cards eventually — so
    /// it is the one that most needs to require no new C# per addition. If a card cannot be
    /// expressed with modifiers, triggers and amps, that is a signal the data model is missing
    /// something reusable, not a licence to write a bespoke class.
    /// </remarks>
    [CreateAssetMenu(menuName = "Riftborn/Run Skill", fileName = "RunSkill", order = 2)]
    public sealed class RunSkillAsset : ScriptableObject
    {
        [Tooltip("Stable lowercase snake_case id.")]
        public string Id;

        public string DisplayName;

        [TextArea(2, 4)]
        [Tooltip("Player-facing text. Say what it does, not how it is implemented.")]
        public string Description;

        public Rarity Rarity = Rarity.Common;

        [Tooltip("Synergy keywords: bleed, crit, shadow, summon.")]
        public string[] Tags = Array.Empty<string>();

        [Tooltip("How many times this card may be taken in one run.")]
        public int MaxStacks = 1;

        [Header("Effects")]
        public ModifierEntry[] Modifiers = Array.Empty<ModifierEntry>();

        public TriggerData[] Triggers = Array.Empty<TriggerData>();
        public AmpData[] ConditionalAmps = Array.Empty<AmpData>();
        public string[] GrantsAbilityIds = Array.Empty<string>();

        [Header("Draft rules")]
        [Tooltip("Only offered once every one of these is already owned.")]
        public string[] RequiresSkillIds = Array.Empty<string>();

        [Tooltip("Only offered from this encounter index onward.")]
        public int MinEncounterIndex;

        [Tooltip("Relative weight inside its rarity bucket. 1 is neutral.")]
        public float DraftWeight = 1f;

        [Tooltip("Escape hatch for cards that genuinely need code. Expect to leave this empty.")]
        public string BehaviorId;

        public string IconId;

        public RunSkillDefinition Build()
        {
            return new RunSkillDefinition(Id, DisplayName)
            {
                Description = Description ?? string.Empty,
                Rarity = Rarity,
                Tags = ContentAssetUtility.Clean(Tags),
                MaxStacks = Mathf.Max(1, MaxStacks),
                Modifiers = ContentAssetUtility.ToModifiers(Modifiers),
                Triggers = ContentAssetUtility.ToSpecs(Triggers),
                ConditionalAmps = ContentAssetUtility.ToSpecs(ConditionalAmps),
                GrantsAbilityIds = ContentAssetUtility.Clean(GrantsAbilityIds),
                RequiresSkillIds = ContentAssetUtility.Clean(RequiresSkillIds),
                MinEncounterIndex = MinEncounterIndex,
                DraftWeight = DraftWeight,
                BehaviorId = string.IsNullOrEmpty(BehaviorId) ? null : BehaviorId,
                IconId = IconId ?? string.Empty
            };
        }
    }
}
