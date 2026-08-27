using System;
using System.Collections.Generic;
using System.Text;
using Riftborn.Core.Content;
using Riftborn.Core.Run;
using Riftborn.Unity.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace Riftborn.Unity.UI
{
    /// <summary>
    /// The card choice screen shown after a victory.
    /// </summary>
    /// <remarks>
    /// The most important screen in the game. It must make three cards comparable in about two
    /// seconds, which is why each card carries how many copies are already owned and an explicit
    /// hint when it would advance a synergy — without that context the "right" pick is invisible
    /// and the choice degrades into picking the biggest number.
    /// </remarks>
    public sealed class SkillSelectionPanel : MonoBehaviour
    {
        private const int MaxCards = 3;

        private readonly List<SkillCardView> _cards = new List<SkillCardView>(MaxCards);

        private CanvasGroup _group;
        private Text _title;
        private Text _subtitle;
        private Button _skipButton;
        private IContentCatalog _catalog;

        public event Action<int> CardChosen;

        public event Action Skipped;

        public static SkillSelectionPanel Create(Transform parent, IContentCatalog catalog)
        {
            Image backdrop = UiFactory.Panel(parent, "SkillSelection", RiftbornPalette.VoidBlack.WithAlpha(0.93f), 0);
            var panel = backdrop.gameObject.AddComponent<SkillSelectionPanel>();
            panel._catalog = catalog;
            panel._group = UiFactory.EnsureCanvasGroup(backdrop.gameObject);

            panel._title = UiFactory.Label(
                backdrop.transform, "Title", "CHOOSE A POWER", 52,
                RiftbornPalette.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Anchor(panel._title.rectTransform, 0.05f, 0.855f, 0.95f, 0.93f);

            panel._subtitle = UiFactory.Label(
                backdrop.transform, "Subtitle", string.Empty, 28,
                RiftbornPalette.TextSecondary, TextAnchor.MiddleCenter);
            UiFactory.Anchor(panel._subtitle.rectTransform, 0.05f, 0.80f, 0.95f, 0.85f);

            RectTransform column = UiFactory.Rect(backdrop.transform, "Cards");
            UiFactory.Anchor(column, 0.06f, 0.20f, 0.94f, 0.78f);
            UiFactory.VerticalLayout(column, 22f).childForceExpandHeight = true;

            for (int i = 0; i < MaxCards; i++)
            {
                SkillCardView card = SkillCardView.Create(column);
                int index = i;
                card.Chosen += _ => panel.CardChosen?.Invoke(index);
                panel._cards.Add(card);
            }

            panel._skipButton = UiFactory.Button(
                backdrop.transform, "Skip", "SKIP",
                RiftbornPalette.Panel, RiftbornPalette.TextMuted, 30);
            UiFactory.Anchor(panel._skipButton.GetComponent<RectTransform>(), 0.32f, 0.10f, 0.68f, 0.165f);
            panel._skipButton.onClick.AddListener(() => panel.Skipped?.Invoke());

            panel.Hide();
            return panel;
        }

        public void Show(IReadOnlyList<RunSkillDefinition> offers, RunLoadout loadout, int encounterNumber)
        {
            gameObject.SetActive(true);
            _group.alpha = 1f;
            _group.interactable = true;
            _group.blocksRaycasts = true;

            _subtitle.text = "ENCOUNTER " + encounterNumber + " CLEARED";

            for (int i = 0; i < _cards.Count; i++)
            {
                if (i >= offers.Count)
                {
                    _cards[i].gameObject.SetActive(false);
                    continue;
                }

                RunSkillDefinition offer = offers[i];
                _cards[i].Bind(
                    offer,
                    loadout.StacksOf(offer.Id),
                    BuildSynergyHint(offer, loadout),
                    0.08f + i * 0.09f);
            }
        }

        public void Hide()
        {
            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Explains, in a few words, why this card might matter beyond its own text:
        /// which synergy it feeds and how close that synergy is.
        /// </summary>
        private string BuildSynergyHint(RunSkillDefinition offer, RunLoadout loadout)
        {
            if (_catalog == null || offer.Tags.Length == 0)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            var synergies = _catalog.Synergies;

            for (int i = 0; i < synergies.Count; i++)
            {
                SynergyDefinition synergy = synergies[i];
                if (string.IsNullOrEmpty(synergy.RequiredTag) || !offer.HasTag(synergy.RequiredTag))
                {
                    continue;
                }

                int owned = loadout.CountWithTag(synergy.RequiredTag);
                if (owned >= synergy.RequiredTagCount)
                {
                    continue;
                }

                // Taking this card advances the count by one, hence the +1.
                int after = owned + 1;
                if (builder.Length > 0)
                {
                    builder.Append("   ");
                }

                builder.Append(synergy.DisplayName.ToUpperInvariant())
                    .Append("  ")
                    .Append(after)
                    .Append('/')
                    .Append(synergy.RequiredTagCount);
            }

            return builder.ToString();
        }
    }
}
