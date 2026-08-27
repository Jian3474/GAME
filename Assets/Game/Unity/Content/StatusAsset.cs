using System;
using Riftborn.Core.Content;
using UnityEngine;

namespace Riftborn.Unity.Content
{
    [CreateAssetMenu(menuName = "Riftborn/Status", fileName = "Status", order = 10)]
    public sealed class StatusAsset : ScriptableObject
    {
        [Tooltip("Stable lowercase snake_case id. Written into save files — never rename it.")]
        public string Id;

        public string DisplayName;

        [TextArea(2, 4)]
        public string Description;

        public StatusStackMode StackMode = StatusStackMode.Refresh;
        public int MaxStacks = 1;
        public float Duration = 5f;

        [Tooltip("Seconds between ticks. Zero means the status never ticks.")]
        public float TickInterval;

        public EffectSpecData[] TickEffects = Array.Empty<EffectSpecData>();
        public bool TickScalesWithStacks = true;

        public ModifierEntry[] Modifiers = Array.Empty<ModifierEntry>();
        public bool ModifiersScaleWithStacks = true;

        public StatusFlags Flags = StatusFlags.None;
        public string IconId;
        public string ColorHex = "#FFFFFF";

        public StatusDefinition Build()
        {
            return new StatusDefinition(Id, DisplayName)
            {
                Description = Description ?? string.Empty,
                StackMode = StackMode,
                MaxStacks = MaxStacks,
                Duration = Duration,
                TickInterval = TickInterval,
                TickEffects = ContentAssetUtility.ToSpecs(TickEffects),
                TickScalesWithStacks = TickScalesWithStacks,
                Modifiers = ContentAssetUtility.ToModifiers(Modifiers),
                ModifiersScaleWithStacks = ModifiersScaleWithStacks,
                Flags = Flags,
                IconId = IconId ?? string.Empty,
                ColorHex = string.IsNullOrEmpty(ColorHex) ? "#FFFFFF" : ColorHex
            };
        }
    }
}
