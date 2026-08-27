using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Riftborn.Unity.Presentation
{
    /// <summary>
    /// Pooled damage and healing numbers.
    /// </summary>
    /// <remarks>
    /// Pooled rather than instantiated: a busy fight spawns several numbers per second, and
    /// creating and destroying UI objects at that rate is one of the reliable ways to make a
    /// mobile build stutter during combat.
    /// </remarks>
    public sealed class FloatingTextLayer : MonoBehaviour
    {
        private const int InitialPoolSize = 16;
        private const float Lifetime = 0.85f;

        private readonly List<FloatingTextInstance> _active = new List<FloatingTextInstance>(24);
        private readonly Stack<FloatingTextInstance> _pool = new Stack<FloatingTextInstance>(InitialPoolSize);

        private RectTransform _root;

        public static FloatingTextLayer Create(Transform parent)
        {
            RectTransform rect = UiFactory.Rect(parent, "FloatingText");
            var layer = rect.gameObject.AddComponent<FloatingTextLayer>();
            layer._root = rect;

            for (int i = 0; i < InitialPoolSize; i++)
            {
                layer._pool.Push(layer.CreateInstance());
            }

            return layer;
        }

        /// <summary>Spawns a number at a screen position inside this layer.</summary>
        public void Spawn(Vector2 anchoredPosition, string value, Color color, float scale = 1f)
        {
            FloatingTextInstance instance = _pool.Count > 0 ? _pool.Pop() : CreateInstance();

            instance.Text.text = value;
            instance.Text.color = color;
            instance.Root.gameObject.SetActive(true);

            // A little horizontal scatter stops stacked hits from overlapping into a blur.
            float jitter = Random.Range(-26f, 26f);
            instance.Origin = anchoredPosition + new Vector2(jitter, 0f);
            instance.Root.anchoredPosition = instance.Origin;
            instance.Root.localScale = Vector3.one * scale;
            instance.Scale = scale;
            instance.Elapsed = 0f;

            _active.Add(instance);
        }

        private void Update()
        {
            float delta = Time.deltaTime;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                FloatingTextInstance instance = _active[i];
                instance.Elapsed += delta;

                float t = instance.Elapsed / Lifetime;
                if (t >= 1f)
                {
                    instance.Root.gameObject.SetActive(false);
                    _active.RemoveAt(i);
                    _pool.Push(instance);
                    continue;
                }

                // Rise fast then ease out, fade only in the last third: the number must be
                // readable for most of its life or it is just noise.
                float rise = Mathf.Sqrt(t) * 90f;
                instance.Root.anchoredPosition = instance.Origin + new Vector2(0f, rise);

                float pop = 1f + Mathf.Sin(Mathf.Clamp01(t * 4f) * Mathf.PI) * 0.12f;
                instance.Root.localScale = Vector3.one * (instance.Scale * pop);

                Color color = instance.Text.color;
                color.a = t < 0.66f ? 1f : Mathf.InverseLerp(1f, 0.66f, t);
                instance.Text.color = color;
            }
        }

        private FloatingTextInstance CreateInstance()
        {
            Text text = UiFactory.Label(
                _root,
                "Number",
                string.Empty,
                46,
                RiftbornPalette.DamageNormal,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(360f, 70f);

            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);

            rect.gameObject.SetActive(false);

            return new FloatingTextInstance { Root = rect, Text = text };
        }

        private sealed class FloatingTextInstance
        {
            public RectTransform Root;
            public Text Text;
            public Vector2 Origin;
            public float Elapsed;
            public float Scale;
        }
    }
}
