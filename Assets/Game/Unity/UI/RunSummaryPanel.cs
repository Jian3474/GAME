using System;
using System.Text;
using Riftborn.Core.Foundation;
using Riftborn.Core.Run;
using Riftborn.Unity.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace Riftborn.Unity.UI
{
    /// <summary>
    /// End-of-run screen: what happened, what was earned, and one button back into the loop.
    /// </summary>
    /// <remarks>
    /// Loss screens are where players quit. This one leads with what was gained and puts the
    /// next run one tap away, because the fastest recovery from a defeat is starting another
    /// run before the frustration lands.
    /// </remarks>
    public sealed class RunSummaryPanel : MonoBehaviour
    {
        private CanvasGroup _group;
        private Text _headline;
        private Text _detail;
        private Text _rewards;
        private Text _buildSummary;
        private Button _againButton;

        public event Action RestartRequested;

        public static RunSummaryPanel Create(Transform parent)
        {
            Image backdrop = UiFactory.Panel(parent, "RunSummary", RiftbornPalette.VoidBlack.WithAlpha(0.95f), 0);
            var panel = backdrop.gameObject.AddComponent<RunSummaryPanel>();
            panel._group = UiFactory.EnsureCanvasGroup(backdrop.gameObject);

            panel._headline = UiFactory.Label(
                backdrop.transform, "Headline", string.Empty, 66,
                RiftbornPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Anchor(panel._headline.rectTransform, 0.05f, 0.74f, 0.95f, 0.85f);

            panel._detail = UiFactory.Label(
                backdrop.transform, "Detail", string.Empty, 30,
                RiftbornPalette.TextSecondary, TextAnchor.MiddleCenter);
            UiFactory.Anchor(panel._detail.rectTransform, 0.05f, 0.67f, 0.95f, 0.73f);

            Image rewardPanel = UiFactory.Panel(
                backdrop.transform, "Rewards", RiftbornPalette.Panel, 20);
            UiFactory.Anchor(rewardPanel.rectTransform, 0.1f, 0.46f, 0.9f, 0.64f);
            UiFactory.Outline(rewardPanel.transform, "Frame", RiftbornPalette.Border, 20, 2);

            panel._rewards = UiFactory.Label(
                rewardPanel.transform, "RewardText", string.Empty, 34,
                RiftbornPalette.TextPrimary, TextAnchor.MiddleCenter);
            UiFactory.Inset(panel._rewards.rectTransform, 24f);

            panel._buildSummary = UiFactory.Label(
                backdrop.transform, "Build", string.Empty, 26,
                RiftbornPalette.TextMuted, TextAnchor.UpperCenter);
            UiFactory.Anchor(panel._buildSummary.rectTransform, 0.08f, 0.24f, 0.92f, 0.44f);

            panel._againButton = UiFactory.Button(
                backdrop.transform, "Again", "NEW RUN",
                RiftbornPalette.VioletDeep, RiftbornPalette.TextPrimary, 40);
            UiFactory.Anchor(panel._againButton.GetComponent<RectTransform>(), 0.18f, 0.12f, 0.82f, 0.2f);
            panel._againButton.onClick.AddListener(() => panel.RestartRequested?.Invoke());

            panel.Hide();
            return panel;
        }

        public void Show(RunController run, bool victory)
        {
            gameObject.SetActive(true);
            _group.alpha = 1f;
            _group.interactable = true;
            _group.blocksRaycasts = true;

            _headline.text = victory ? "RIFT SEALED" : "YOU FELL";
            _headline.color = victory ? RiftbornPalette.Gold : RiftbornPalette.Crimson;

            _detail.text = victory
                ? "All " + run.TotalEncounters + " encounters cleared"
                : "Reached encounter " + (run.EncountersCleared + 1) + " of " + run.TotalEncounters;

            _rewards.text =
                "GOLD  " + GameMath.FormatCompact(run.GoldEarned) +
                "\nXP  " + GameMath.FormatCompact(run.ExperienceEarned);

            _buildSummary.text = BuildDescription(run);
        }

        public void Hide()
        {
            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;
            gameObject.SetActive(false);
        }

        private static string BuildDescription(RunController run)
        {
            var builder = new StringBuilder();

            if (run.Loadout.ActiveSynergies.Count > 0)
            {
                for (int i = 0; i < run.Loadout.ActiveSynergies.Count; i++)
                {
                    builder.Append(run.Loadout.ActiveSynergies[i].DisplayName.ToUpperInvariant()).Append('\n');
                }

                builder.Append('\n');
            }

            var skills = run.Loadout.Skills;
            for (int i = 0; i < skills.Count; i++)
            {
                int stacks = run.Loadout.StacksOf(skills[i].Id);
                builder.Append(skills[i].DisplayName);

                if (stacks > 1)
                {
                    builder.Append(" x").Append(stacks);
                }

                if (i < skills.Count - 1)
                {
                    builder.Append("   ");
                }
            }

            return builder.ToString();
        }
    }
}
