using UnityEngine;

namespace Riftborn.Unity.Presentation
{
    /// <summary>
    /// The game's visual identity in one place.
    /// </summary>
    /// <remarks>
    /// Dark fantasy, but never unreadable. The backgrounds are near-black with a violet cast;
    /// everything the player must read sits well above it in contrast. Saturated colour is
    /// spent only on things that matter — rarity, crits, health, danger — so that when a
    /// Legendary appears it is genuinely the brightest thing on screen.
    /// </remarks>
    public static class RiftbornPalette
    {
        // Surfaces, darkest to lightest.
        public static readonly Color VoidBlack = Hex("#08070C");
        public static readonly Color Backdrop = Hex("#0F0D16");
        public static readonly Color Panel = Hex("#17141F");
        public static readonly Color PanelRaised = Hex("#211D2E");
        public static readonly Color Border = Hex("#332D46");
        public static readonly Color BorderBright = Hex("#4A4166");

        // Text.
        public static readonly Color TextPrimary = Hex("#EDE9F5");
        public static readonly Color TextSecondary = Hex("#9C94B2");
        public static readonly Color TextMuted = Hex("#67607D");

        // Accents.
        public static readonly Color Violet = Hex("#A855F7");
        public static readonly Color VioletDeep = Hex("#6D28D9");
        public static readonly Color Crimson = Hex("#E4443C");
        public static readonly Color Gold = Hex("#F0A93B");
        public static readonly Color Azure = Hex("#3C8CE7");
        public static readonly Color Jade = Hex("#43D08A");

        // Combat readouts.
        public static readonly Color HeroHealth = Hex("#F0A93B");
        public static readonly Color EnemyHealth = Hex("#E4443C");
        public static readonly Color BossHealth = Hex("#FF4D8D");
        public static readonly Color Shield = Hex("#3C8CE7");
        public static readonly Color HealthTrack = Hex("#1B1826");

        // Floating combat text.
        public static readonly Color DamageNormal = Hex("#F3EFFB");
        public static readonly Color DamageCrit = Hex("#FFD98A");
        public static readonly Color DamageOverTime = Hex("#FF7A6E");
        public static readonly Color DamageIncoming = Hex("#FF8A80");
        public static readonly Color HealText = Hex("#6EE7A8");
        public static readonly Color MissText = Hex("#8F87A6");

        public static Color Hex(string value)
        {
            return ColorUtility.TryParseHtmlString(value, out Color color) ? color : Color.magenta;
        }

        /// <summary>Colour for a rarity, read from the Core catalog so UI and rules never disagree.</summary>
        public static Color Rarity(Core.Content.Rarity rarity)
        {
            return Hex(Core.Content.RarityCatalog.ColorHex(rarity));
        }

        public static Color RarityGlow(Core.Content.Rarity rarity)
        {
            return Hex(Core.Content.RarityCatalog.GlowHex(rarity));
        }

        public static Color WithAlpha(this Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
