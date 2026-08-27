using System.Collections.Generic;
using UnityEngine;

namespace Riftborn.Unity.Presentation
{
    /// <summary>
    /// Generates the handful of sprites the UI needs, at runtime.
    /// </summary>
    /// <remarks>
    /// The prototype has no art pipeline yet, and flat rectangles look like a debug build.
    /// Generating anti-aliased rounded rectangles and soft glows costs a few kilobytes and
    /// makes the difference between "programmer art" and something that reads as a game.
    ///
    /// These are placeholders with a clear replacement path: everything goes through
    /// <see cref="UiFactory"/>, so swapping in authored sprites is a change in one file.
    /// </remarks>
    public static class ProceduralSprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>A filled rounded rectangle, sliced so it scales to any size without distortion.</summary>
        public static Sprite RoundedRect(int radius = 16)
        {
            string key = "round_" + radius;
            if (Cache.TryGetValue(key, out Sprite cached))
            {
                return cached;
            }

            int size = radius * 4;
            var texture = NewTexture(size);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = RoundedCoverage(x, y, size, radius);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));

            sprite.name = key;
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>A rounded rectangle outline, for frames around cards and portraits.</summary>
        public static Sprite RoundedOutline(int radius = 16, int thickness = 3)
        {
            string key = "outline_" + radius + "_" + thickness;
            if (Cache.TryGetValue(key, out Sprite cached))
            {
                return cached;
            }

            int size = radius * 4;
            var texture = NewTexture(size);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float outer = RoundedCoverage(x, y, size, radius);
                    float inner = RoundedCoverage(x, y, size, Mathf.Max(1, radius - thickness), thickness);
                    float alpha = Mathf.Clamp01(outer - inner);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));

            sprite.name = key;
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>A soft radial falloff. Used for rarity glows and the backdrop vignette.</summary>
        public static Sprite RadialGlow(int size = 128)
        {
            string key = "glow_" + size;
            if (Cache.TryGetValue(key, out Sprite cached))
            {
                return cached;
            }

            var texture = NewTexture(size);
            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - centre) / centre;
                    float dy = (y - centre) / centre;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - distance);

                    // Squared falloff reads as light rather than as a flat disc.
                    alpha *= alpha;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            sprite.name = key;
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>A plain white pixel, for solid fills.</summary>
        public static Sprite Solid()
        {
            if (Cache.TryGetValue("solid", out Sprite cached))
            {
                return cached;
            }

            var texture = NewTexture(4);
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            sprite.name = "solid";
            Cache["solid"] = sprite;
            return sprite;
        }

        private static Texture2D NewTexture(int size)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        /// <summary>
        /// Coverage of a rounded rectangle at one pixel, anti-aliased across a one pixel band.
        /// <paramref name="inset"/> shrinks the shape, which is how the outline variant is built.
        /// </summary>
        private static float RoundedCoverage(int x, int y, int size, int radius, int inset = 0)
        {
            float px = x + 0.5f;
            float py = y + 0.5f;

            float min = inset;
            float max = size - inset;

            if (px < min || px > max || py < min || py > max)
            {
                return 0f;
            }

            // Distance from the nearest corner circle's centre, or zero along the straight edges.
            float cx = Mathf.Clamp(px, min + radius, max - radius);
            float cy = Mathf.Clamp(py, min + radius, max - radius);
            float distance = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));

            return Mathf.Clamp01(radius - distance + 0.5f);
        }
    }
}
