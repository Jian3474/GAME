using Riftborn.Core.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Riftborn.Unity.Presentation
{
    /// <summary>
    /// A health bar with a delayed "chip" layer behind the fill.
    /// </summary>
    /// <remarks>
    /// The chip is not decoration. On a bar that snaps instantly, a burst of damage is
    /// indistinguishable from a slow grind — the player sees the same end state either way.
    /// The trailing layer is what communicates *how hard* a hit landed, which is most of the
    /// feedback an auto-battler has to work with.
    /// </remarks>
    public sealed class HealthBarView : MonoBehaviour
    {
        private const float ChipDelay = 0.25f;
        private const float ChipSpeed = 1.4f;

        private Image _chip;
        private Image _fill;
        private Image _shield;
        private Text _label;

        private float _target = 1f;
        private float _chipValue = 1f;
        private float _chipHoldRemaining;

        public static HealthBarView Create(
            Transform parent,
            string name,
            Color fillColor,
            bool showLabel = true,
            int fontSize = 26)
        {
            Image track = UiFactory.Panel(parent, name, RiftbornPalette.HealthTrack, 10);
            var view = track.gameObject.AddComponent<HealthBarView>();

            view._chip = UiFactory.Panel(track.transform, "Chip", RiftbornPalette.TextMuted.WithAlpha(0.55f), 10);
            view._chip.raycastTarget = false;
            SetFillLeft(view._chip);

            view._fill = UiFactory.Panel(track.transform, "Fill", fillColor, 10);
            view._fill.raycastTarget = false;
            SetFillLeft(view._fill);

            view._shield = UiFactory.Panel(track.transform, "Shield", RiftbornPalette.Shield.WithAlpha(0.85f), 10);
            view._shield.raycastTarget = false;
            SetFillLeft(view._shield);
            view._shield.fillAmount = 0f;

            if (showLabel)
            {
                view._label = UiFactory.Label(
                    track.transform,
                    "Value",
                    string.Empty,
                    fontSize,
                    RiftbornPalette.TextPrimary,
                    TextAnchor.MiddleCenter,
                    FontStyle.Bold);
            }

            UiFactory.Outline(track.transform, "Frame", RiftbornPalette.Border, 10, 2);

            return view;
        }

        /// <summary>Reads current state from a combatant. Called every frame while a battle runs.</summary>
        public void Bind(Combatant combatant)
        {
            if (combatant == null)
            {
                return;
            }

            float maxHealth = combatant.MaxHealth;
            SetValue(combatant.HealthFraction);

            _shield.fillAmount = maxHealth <= 0f
                ? 0f
                : Mathf.Clamp01(combatant.Shield / maxHealth);

            if (_label != null)
            {
                _label.text = Core.Foundation.GameMath.FormatCompact(Mathf.Ceil(combatant.Health)) +
                              " / " +
                              Core.Foundation.GameMath.FormatCompact(Mathf.Ceil(maxHealth));
            }
        }

        public void SetValue(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);

            if (fraction < _target)
            {
                // Only a drop holds the chip; healing should catch up immediately.
                _chipHoldRemaining = ChipDelay;
            }
            else if (fraction > _target)
            {
                _chipValue = Mathf.Max(_chipValue, fraction);
            }

            _target = fraction;
            _fill.fillAmount = fraction;
        }

        public void SnapTo(float fraction)
        {
            _target = Mathf.Clamp01(fraction);
            _chipValue = _target;
            _chipHoldRemaining = 0f;
            _fill.fillAmount = _target;
            _chip.fillAmount = _target;
        }

        private void Update()
        {
            if (_chipValue <= _target)
            {
                _chipValue = _target;
                _chip.fillAmount = _chipValue;
                return;
            }

            if (_chipHoldRemaining > 0f)
            {
                _chipHoldRemaining -= Time.deltaTime;
                return;
            }

            _chipValue = Mathf.MoveTowards(_chipValue, _target, ChipSpeed * Time.deltaTime);
            _chip.fillAmount = _chipValue;
        }

        private static void SetFillLeft(Image image)
        {
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int)Image.OriginHorizontal.Left;
            image.fillAmount = 1f;
        }
    }
}
