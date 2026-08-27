namespace Riftborn.Core.Content
{
    /// <summary>
    /// Shared rarity ladder for heroes, equipment and run skills.
    /// </summary>
    /// <remarks>
    /// Explicit values: rarities end up in save files and analytics. Never renumber.
    /// The tiers above Legendary exist for long-tail equipment progression and are
    /// unused by the current content — the ladder is configurable, not hard-coded into rules.
    /// </remarks>
    public enum Rarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
        Legendary = 3,
        Mythic = 4,
        S = 5,
        SS = 6
    }

    public readonly struct RarityDescriptor
    {
        public RarityDescriptor(Rarity rarity, string displayName, string colorHex, string glowHex, float statMultiplier)
        {
            Rarity = rarity;
            DisplayName = displayName;
            ColorHex = colorHex;
            GlowHex = glowHex;
            StatMultiplier = statMultiplier;
        }

        public Rarity Rarity { get; }

        public string DisplayName { get; }

        /// <summary>Primary tint, used for frames and text.</summary>
        public string ColorHex { get; }

        /// <summary>Brighter companion tint for glows and reveal effects.</summary>
        public string GlowHex { get; }

        /// <summary>Baseline stat scaling for rolled content of this rarity.</summary>
        public float StatMultiplier { get; }
    }

    public static class RarityCatalog
    {
        public const int Count = 7;

        private static readonly RarityDescriptor[] Descriptors =
        {
            new RarityDescriptor(Rarity.Common, "Common", "#9AA4B2", "#C7D0DC", 1.00f),
            new RarityDescriptor(Rarity.Rare, "Rare", "#3C8CE7", "#7FC0FF", 1.35f),
            new RarityDescriptor(Rarity.Epic, "Epic", "#A855F7", "#D8B4FE", 1.80f),
            new RarityDescriptor(Rarity.Legendary, "Legendary", "#F0A93B", "#FFD98A", 2.45f),
            new RarityDescriptor(Rarity.Mythic, "Mythic", "#E4443C", "#FF8B7A", 3.30f),
            new RarityDescriptor(Rarity.S, "S", "#FF4D8D", "#FFA3C4", 4.40f),
            new RarityDescriptor(Rarity.SS, "SS", "#FFE066", "#FFF7C2", 5.80f)
        };

        public static RarityDescriptor Get(Rarity rarity)
        {
            return Descriptors[(int)rarity];
        }

        public static string DisplayName(Rarity rarity)
        {
            return Descriptors[(int)rarity].DisplayName;
        }

        public static string ColorHex(Rarity rarity)
        {
            return Descriptors[(int)rarity].ColorHex;
        }

        public static string GlowHex(Rarity rarity)
        {
            return Descriptors[(int)rarity].GlowHex;
        }

        /// <summary>True when a drop of this rarity deserves the full reveal treatment.</summary>
        public static bool DeservesCelebration(Rarity rarity)
        {
            return rarity >= Rarity.Legendary;
        }
    }
}
