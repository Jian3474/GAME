using System;
using Riftborn.Core.Content;
using Riftborn.Unity.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace Riftborn.Unity.UI
{
    /// <summary>
    /// One offered run skill, presented as a card.
    /// </summary>
    /// <remarks>
    /// This is the screen where the player makes the only real decision in the loop, so the
    /// card has to sell rarity before it sells text: the frame, the glow and the rarity strip
    /// are readable in a glance, and a Legendary is unmistakable from across the room.
    /// </remarks>
    public sealed class SkillCardView : MonoBehaviour
    {
        private RunSkillDefinition _definition;
        private Button _button;
        private Image _background;
        private Image _frame;
        private Image _rarityStrip;
        private Image _glow;
        private Text _nameLabel;
        private Text _rarityLabel;
        private Text _descriptionLabel;
        private Text _stackLabel;
        private Text _synergyLabel;

        private float _entranceDelay;
        private float _entranceElapsed;
        private CanvasGroup _group;

        public event Action<SkillCardView> Chosen;

        public RunSkillDefinition Definition => _definition;

        public static SkillCardView Create(Transform parent)
        {
            Image background = UiFactory.Panel(parent, "SkillCard", RiftbornPalette.PanelRaised, 22);
            var card = background.gameObject.AddComponent<SkillCardView>();
            card._background = background;
            card._group = UiFactory.EnsureCanvasGroup(background.gameObject);

            card._glow = UiFactory.Glow(background.transform, "Glow", Color.white.WithAlpha(0f));
            UiFactory.Anchor(card._glow.rectTransform, -0.18f, -0.35f, 1.18f, 1.35f);
            card._glow.transform.SetAsFirstSibling();

            card._button = background.gameObject.AddComponent<Button>();
            card._button.targetGraphic = background;
            card._button.onClick.AddListener(card.OnClicked);

            card._frame = UiFactory.Outline(background.transform, "Frame", Color.white, 22, 3);

            // Rarity strip down the left edge: colour the eye catches before any word.
            Image strip = UiFactory.Panel(background.transform, "RarityStrip", Color.white, 8);
            UiFactory.Anchor(strip.rectTransform, 0.028f, 0.08f, 0.055f, 0.92f);
            card._rarityStrip = strip;

            card._nameLabel = UiFactory.Label(
                background.transform, "Name", string.Empty, 40,
                RiftbornPalette.TextPrimary, TextAnchor.LowerLeft, FontStyle.Bold);
            UiFactory.Anchor(card._nameLabel.rectTransform, 0.09f, 0.56f, 0.72f, 0.9f);

            card._rarityLabel = UiFactory.Label(
                background.transform, "Rarity", string.Empty, 22,
                RiftbornPalette.TextMuted, TextAnchor.UpperRight, FontStyle.Bold);
            UiFactory.Anchor(card._rarityLabel.rectTransform, 0.6f, 0.62f, 0.95f, 0.92f);

            card._descriptionLabel = UiFactory.Label(
                background.transform, "Description", string.Empty, 28,
                RiftbornPalette.TextSecondary, TextAnchor.UpperLeft);
            UiFactory.Anchor(card._descriptionLabel.rectTransform, 0.09f, 0.2f, 0.95f, 0.55f);

            card._synergyLabel = UiFactory.Label(
                background.transform, "Synergy", string.Empty, 22,
                RiftbornPalette.Crimson, TextAnchor.LowerLeft, FontStyle.Bold);
            UiFactory.Anchor(card._synergyLabel.rectTransform, 0.09f, 0.04f, 0.7f, 0.19f);

            card._stackLabel = UiFactory.Label(
                background.transform, "Stacks", string.Empty, 22,
                RiftbornPalette.TextMuted, TextAnchor.LowerRight);
            UiFactory.Anchor(card._stackLabel.rectTransform, 0.7f, 0.04f, 0.95f, 0.19f);

            return card;
        }

        /// <summary>
        /// Fills the card in. <paramref name="ownedStacks"/> and <paramref name="synergyHint"/>
        /// give the player the context that turns a list of three cards into a decision.
        /// </summary>
        public void Bind(RunSkillDefinition definition, int ownedStacks, string synergyHint, float entranceDelay)
        {
            _definition = definition;

            Color rarityColor = RiftbornPalette.Rarity(definition.Rarity);
            Color glowColor = RiftbornPalette.RarityGlow(definition.Rarity);

            _nameLabel.text = definition.DisplayName.ToUpperInvariant();
            _descriptionLabel.text = definition.Description;
            _rarityLabel.text = RarityCatalog.DisplayName(definition.Rarity).ToUpperInvariant();
            _rarityLabel.color = rarityColor;
            _rarityStrip.color = rarityColor;
            _frame.color = rarityColor;

            // Only the top tiers get a glow, so the effect keeps its meaning.
            float glowStrength = definition.Rarity >= Rarity.Epic ? 0.34f : 0f;
            _glow.color = glowColor.WithAlpha(glowStrength);

            _background.color = Color.Lerp(RiftbornPalette.PanelRaised, rarityColor, 0.07f);

            _stackLabel.text = ownedStacks > 0
                ? "OWNED " + ownedStacks + "/" + Mathf.Max(1, definition.MaxStacks)
                : string.Empty;

            _synergyLabel.text = synergyHint ?? string.Empty;

            _entranceDelay = entranceDelay;
            _entranceElapsed = 0f;
            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;

            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (_group.alpha >= 1f)
            {
                return;
            }

            _entranceElapsed += Time.unscaledDeltaTime;
            if (_entranceElapsed < _entranceDelay)
            {
                return;
            }

            // Cards deal in one at a time. The stagger is what makes the choice feel presented
            // rather than dumped.
            float t = Mathf.Clamp01((_entranceElapsed - _entranceDelay) / 0.22f);
            _group.alpha = t;

            float overshoot = 1f + Mathf.Sin(t * Mathf.PI) * 0.06f;
            transform.localScale = Vector3.one * (Mathf.Lerp(0.9f, 1f, t) * overshoot);

            if (t >= 1f)
            {
                transform.localScale = Vector3.one;
                _group.interactable = true;
                _group.blocksRaycasts = true;
            }
        }

        private void OnClicked()
        {
            Chosen?.Invoke(this);
        }
    }
}
