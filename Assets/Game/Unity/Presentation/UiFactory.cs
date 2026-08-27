using UnityEngine;
using UnityEngine.UI;

namespace Riftborn.Unity.Presentation
{
    /// <summary>
    /// Builds the UI in code.
    /// </summary>
    /// <remarks>
    /// Every widget the prototype uses is constructed here rather than in a prefab. That keeps
    /// the whole screen reviewable as text, avoids scene-merge conflicts while the layout is
    /// still moving daily, and means a fresh clone runs without any asset importing.
    ///
    /// It is also the single seam for the eventual move to TextMeshPro and authored sprites:
    /// production text quality wants TMP, and every label in the game is created by
    /// <see cref="Label"/>.
    /// </remarks>
    public static class UiFactory
    {
        private static Font _font;

        public static Font DefaultFont
        {
            get
            {
                if (_font != null)
                {
                    return _font;
                }

                // Unity 2022 renamed the built-in font; fall back for older editors.
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                        ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

                return _font;
            }
        }

        public static Canvas CreateCanvas(string name, Vector2 referenceResolution)
        {
            var root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceResolution;

            // 0.5 keeps a portrait layout sane on both tall phones and squat tablets.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            Stretch(rect);
            return rect;
        }

        public static Image Panel(Transform parent, string name, Color color, int cornerRadius = 16)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            Stretch(rect);

            var image = go.GetComponent<Image>();
            image.color = color;

            if (cornerRadius > 0)
            {
                image.sprite = ProceduralSprites.RoundedRect(cornerRadius);
                image.type = Image.Type.Sliced;
            }
            else
            {
                image.sprite = ProceduralSprites.Solid();
            }

            return image;
        }

        public static Image Outline(Transform parent, string name, Color color, int cornerRadius = 16, int thickness = 3)
        {
            Image image = Panel(parent, name, color, 0);
            image.sprite = ProceduralSprites.RoundedOutline(cornerRadius, thickness);
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        public static Image Glow(Transform parent, string name, Color color)
        {
            Image image = Panel(parent, name, color, 0);
            image.sprite = ProceduralSprites.RadialGlow();
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(
            Transform parent,
            string name,
            string value,
            int fontSize,
            Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter,
            FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            Stretch(rect);

            var text = go.GetComponent<Text>();
            text.font = DefaultFont;
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = anchor;
            text.fontStyle = style;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            return text;
        }

        public static Button Button(
            Transform parent,
            string name,
            string caption,
            Color background,
            Color foreground,
            int fontSize = 40)
        {
            Image image = Panel(parent, name, background, 20);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.35f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;

            Text label = Label(image.transform, "Label", caption, fontSize, foreground, TextAnchor.MiddleCenter, FontStyle.Bold);
            Inset(label.rectTransform, 12f);

            return button;
        }

        /// <summary>Anchors a rect to fill its parent.</summary>
        public static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            return rect;
        }

        /// <summary>Anchors a rect to a normalised region of its parent, with optional padding.</summary>
        public static RectTransform Anchor(
            RectTransform rect,
            float minX,
            float minY,
            float maxX,
            float maxY,
            float padding = 0f)
        {
            rect.anchorMin = new Vector2(minX, minY);
            rect.anchorMax = new Vector2(maxX, maxY);
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
            return rect;
        }

        public static RectTransform Inset(RectTransform rect, float padding)
        {
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
            return rect;
        }

        /// <summary>Anchors a fixed-size rect relative to a corner or edge of its parent.</summary>
        public static RectTransform Fixed(
            RectTransform rect,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            return rect;
        }

        public static VerticalLayoutGroup VerticalLayout(RectTransform rect, float spacing, RectOffset padding = null)
        {
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static HorizontalLayoutGroup HorizontalLayout(RectTransform rect, float spacing, RectOffset padding = null)
        {
            var layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return layout;
        }

        public static CanvasGroup EnsureCanvasGroup(GameObject target)
        {
            var group = target.GetComponent<CanvasGroup>();
            return group != null ? group : target.AddComponent<CanvasGroup>();
        }
    }
}
