using System;
using Riftborn.Core.Run;
using Riftborn.Unity.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace Riftborn.Unity.UI
{
    /// <summary>
    /// The short title card between encounters.
    /// </summary>
    /// <remarks>
    /// A beat of anticipation before each fight. It also covers the frame where the battle is
    /// being built, and gives an elite or boss a moment of weight it would not get if the
    /// fight simply started.
    /// </remarks>
    public sealed class EncounterBanner : MonoBehaviour
    {
        private CanvasGroup _group;
        private Text _kindLabel;
        private Text _detailLabel;
        private Image _bar;

        private float _remaining;
        private float _duration;
        private Action _completed;

        public bool IsShowing => _remaining > 0f;

        public static EncounterBanner Create(Transform parent)
        {
            RectTransform root = UiFactory.Rect(parent, "EncounterBanner");
            var banner = root.gameObject.AddComponent<EncounterBanner>();
            banner._group = UiFactory.EnsureCanvasGroup(root.gameObject);

            banner._bar = UiFactory.Panel(root, "Bar", RiftbornPalette.VoidBlack.WithAlpha(0.9f), 0);
            UiFactory.Anchor(banner._bar.rectTransform, 0f, 0.42f, 1f, 0.62f);

            banner._kindLabel = UiFactory.Label(
                banner._bar.transform, "Kind", string.Empty, 60,
                RiftbornPalette.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Anchor(banner._kindLabel.rectTransform, 0.05f, 0.42f, 0.95f, 0.95f);

            banner._detailLabel = UiFactory.Label(
                banner._bar.transform, "Detail", string.Empty, 28,
                RiftbornPalette.TextSecondary, TextAnchor.MiddleCenter);
            UiFactory.Anchor(banner._detailLabel.rectTransform, 0.05f, 0.06f, 0.95f, 0.42f);

            banner._group.alpha = 0f;
            banner._group.blocksRaycasts = false;
            banner._group.interactable = false;

            return banner;
        }

        public void Show(RunEncounter encounter, int total, Action completed)
        {
            _completed = completed;
            _duration = encounter.Kind == EncounterKind.NormalBattle ? 0.75f : 1.15f;
            _remaining = _duration;

            _kindLabel.text = encounter.Kind.DisplayName().ToUpperInvariant();
            _kindLabel.color = ColorFor(encounter.Kind);
            _detailLabel.text = (encounter.Index + 1) + " / " + total;

            _group.alpha = 1f;
            gameObject.SetActive(true);
        }

        /// <summary>Aborts a banner in flight without running its callback. Used when a run restarts.</summary>
        public void Cancel()
        {
            _remaining = 0f;
            _completed = null;
            _group.alpha = 0f;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_remaining <= 0f)
            {
                return;
            }

            _remaining -= Time.unscaledDeltaTime;

            // Hold, then fade out over the last third.
            float t = Mathf.Clamp01(_remaining / _duration);
            _group.alpha = t < 0.34f ? t / 0.34f : 1f;

            if (_remaining <= 0f)
            {
                _group.alpha = 0f;
                gameObject.SetActive(false);

                Action completed = _completed;
                _completed = null;
                completed?.Invoke();
            }
        }

        private static Color ColorFor(EncounterKind kind)
        {
            switch (kind)
            {
                case EncounterKind.EliteBattle: return RiftbornPalette.Violet;
                case EncounterKind.Boss: return RiftbornPalette.BossHealth;
                default: return RiftbornPalette.TextPrimary;
            }
        }
    }
}
