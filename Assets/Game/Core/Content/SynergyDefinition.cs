using System;
using Riftborn.Core.Stats;

namespace Riftborn.Core.Content
{
    /// <summary>
    /// A bonus that activates when a combination of run skills is held.
    /// </summary>
    /// <remarks>
    /// This is where "this run is broken" comes from. Individual cards are balanced;
    /// the *combination* is what should feel illegal. Synergies are additive on top of
    /// their component cards, never a replacement, so discovering one is pure upside.
    ///
    /// A synergy matches either an explicit skill list or a tag count — the tag form scales
    /// to hundreds of cards without editing existing synergies every time we add one.
    /// </remarks>
    public sealed class SynergyDefinition
    {
        public SynergyDefinition(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string Description { get; set; } = string.Empty;

        public Rarity Rarity { get; set; } = Rarity.Legendary;

        /// <summary>Every listed skill must be owned. Empty means unused.</summary>
        public string[] RequiredSkillIds { get; set; } = Array.Empty<string>();

        /// <summary>Alternative match: own at least <see cref="RequiredTagCount"/> distinct cards with this tag.</summary>
        public string RequiredTag { get; set; }

        public int RequiredTagCount { get; set; } = 3;

        public StatModifier[] Modifiers { get; set; } = Array.Empty<StatModifier>();

        public TriggeredEffectSpec[] Triggers { get; set; } = TriggeredEffectSpec.None;

        public ConditionalAmpSpec[] ConditionalAmps { get; set; } = ConditionalAmpSpec.None;

        public string ColorHex { get; set; } = "#F0A93B";
    }
}
