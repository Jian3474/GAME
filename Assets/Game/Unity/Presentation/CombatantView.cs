using System.Collections.Generic;
using Riftborn.Core.Combat;
using Riftborn.Core.Content;
using UnityEngine;
using UnityEngine.UI;

namespace Riftborn.Unity.Presentation
{
    public enum CombatantViewStyle
    {
        Hero,
        Enemy
    }

    /// <summary>
    /// One combatant on screen: silhouette, name, rank, health and active statuses.
    /// </summary>
    /// <remarks>
    /// Purely a reader of Core state — it polls the combatant each frame and plays reactions
    /// pushed to it by <see cref="BattleViewController"/>. It never writes to the simulation,
    /// which is what lets the same battle run headlessly with no view at all.
    /// </remarks>
    public sealed class CombatantView : MonoBehaviour
    {
        private const int MaxStatusIcons = 5;

        private readonly List<StatusIcon> _statusIcons = new List<StatusIcon>(MaxStatusIcons);

        private Combatant _combatant;
        private RectTransform _root;
        private RectTransform _body;
        private Image _silhouette;
        private Image _silhouetteGlow;
        private Image _frame;
        private Text _nameLabel;
        private Text _rankLabel;
        private HealthBarView _healthBar;
        private CanvasGroup _group;

        private Vector2 _bodyHome;
        private float _flashRemaining;
        private float _lungeRemaining;
        private float _lungeDirection;
        private Color _silhouetteColor;

        public Combatant Combatant => _combatant;

        public RectTransform Root => _root;

        /// <summary>Where damage numbers for this combatant should appear.</summary>
        public RectTransform HitPoint => _body;

        public static CombatantView Create(Transform parent, CombatantViewStyle style)
        {
            Image panel = UiFactory.Panel(parent, "Combatant", RiftbornPalette.Panel.WithAlpha(0.9f), 18);
            var view = panel.gameObject.AddComponent<CombatantView>();
            view._root = panel.rectTransform;
            view._group = UiFactory.EnsureCanvasGroup(panel.gameObject);

            UiFactory.Outline(panel.transform, "Frame", RiftbornPalette.Border, 18, 2);

            bool hero = style == CombatantViewStyle.Hero;
            float portraitSize = hero ? 0.34f : 0.30f;

            // Silhouette block. Stands in for character art; the frame and glow are what give
            // it presence, and both survive the swap to real sprites.
            RectTransform bodyRect = UiFactory.Rect(panel.transform, "Body");
            UiFactory.Anchor(bodyRect, 0.02f, 0.08f, 0.02f + portraitSize, 0.92f);
            view._body = bodyRect;

            view._silhouetteGlow = UiFactory.Glow(bodyRect, "Glow", Color.white.WithAlpha(0.22f));
            UiFactory.Anchor(view._silhouetteGlow.rectTransform, -0.35f, -0.35f, 1.35f, 1.35f);

            view._silhouette = UiFactory.Panel(bodyRect, "Silhouette", Color.white, 14);
            view._frame = UiFactory.Outline(bodyRect, "PortraitFrame", Color.white, 14, 3);

            // Text column.
            RectTransform textColumn = UiFactory.Rect(panel.transform, "Info");
            UiFactory.Anchor(textColumn, 0.04f + portraitSize, 0.08f, 0.97f, 0.92f);

            view._nameLabel = UiFactory.Label(
                textColumn,
                "Name",
                string.Empty,
                hero ? 34 : 30,
                RiftbornPalette.TextPrimary,
                TextAnchor.LowerLeft,
                FontStyle.Bold);
            UiFactory.Anchor(view._nameLabel.rectTransform, 0f, 0.58f, 0.72f, 1f);

            view._rankLabel = UiFactory.Label(
                textColumn,
                "Rank",
                string.Empty,
                22,
                RiftbornPalette.TextSecondary,
                TextAnchor.LowerRight,
                FontStyle.Bold);
            UiFactory.Anchor(view._rankLabel.rectTransform, 0.7f, 0.58f, 1f, 1f);

            view._healthBar = HealthBarView.Create(
                textColumn,
                "Health",
                hero ? RiftbornPalette.HeroHealth : RiftbornPalette.EnemyHealth,
                showLabel: true,
                fontSize: hero ? 24 : 21);
            UiFactory.Anchor(view._healthBar.GetComponent<RectTransform>(), 0f, 0.24f, 1f, 0.52f);

            // Status strip.
            RectTransform statusRow = UiFactory.Rect(textColumn, "Statuses");
            UiFactory.Anchor(statusRow, 0f, 0f, 1f, 0.20f);
            UiFactory.HorizontalLayout(statusRow, 6f).childForceExpandWidth = false;

            for (int i = 0; i < MaxStatusIcons; i++)
            {
                view._statusIcons.Add(StatusIcon.Create(statusRow));
            }

            return view;
        }

        public void Bind(Combatant combatant)
        {
            _combatant = combatant;

            Color tint = RiftbornPalette.Hex(combatant.ColorHex);
            _silhouetteColor = tint;
            _silhouette.color = tint;
            _silhouetteGlow.color = tint.WithAlpha(0.28f);
            _frame.color = Color.Lerp(tint, Color.white, 0.35f);

            _nameLabel.text = combatant.DisplayName;
            _rankLabel.text = RankCaption(combatant.Rank);
            _rankLabel.color = RankColor(combatant.Rank);

            _healthBar.SnapTo(combatant.HealthFraction);
            _healthBar.Bind(combatant);

            _bodyHome = _body.anchoredPosition;
            _group.alpha = 1f;
            gameObject.SetActive(true);
        }

        /// <summary>Flashes the silhouette. Called when this combatant is hit.</summary>
        public void PlayHit(bool critical)
        {
            _flashRemaining = critical ? 0.22f : 0.13f;
        }

        /// <summary>Nudges the silhouette toward the enemy. Called when this combatant attacks.</summary>
        public void PlayAttack()
        {
            _lungeRemaining = 0.18f;
            _lungeDirection = _combatant != null && _combatant.Team == Team.Player ? 1f : -1f;
        }

        private void Update()
        {
            if (_combatant == null)
            {
                return;
            }

            _healthBar.Bind(_combatant);
            UpdateStatusIcons();

            if (!_combatant.IsAlive)
            {
                // Fade rather than vanish: an enemy popping out of existence loses the kill.
                _group.alpha = Mathf.MoveTowards(_group.alpha, 0.18f, Time.deltaTime * 2.5f);
                _body.anchoredPosition = _bodyHome;
                _silhouette.color = Color.Lerp(_silhouetteColor, RiftbornPalette.VoidBlack, 0.6f);
                return;
            }

            if (_flashRemaining > 0f)
            {
                _flashRemaining -= Time.deltaTime;
                float amount = Mathf.Clamp01(_flashRemaining / 0.13f);
                _silhouette.color = Color.Lerp(_silhouetteColor, Color.white, amount);
            }
            else
            {
                _silhouette.color = _silhouetteColor;
            }

            if (_lungeRemaining > 0f)
            {
                _lungeRemaining -= Time.deltaTime;
                float t = Mathf.Clamp01(_lungeRemaining / 0.18f);
                float offset = Mathf.Sin(t * Mathf.PI) * 16f * _lungeDirection;
                _body.anchoredPosition = _bodyHome + new Vector2(offset, 0f);
            }
            else
            {
                _body.anchoredPosition = Vector2.Lerp(_body.anchoredPosition, _bodyHome, Time.deltaTime * 12f);
            }
        }

        private void UpdateStatusIcons()
        {
            var statuses = _combatant.Statuses;
            int shown = 0;

            for (int i = 0; i < statuses.Count && shown < MaxStatusIcons; i++)
            {
                StatusRuntime status = statuses[i];
                _statusIcons[shown].Show(status);
                shown++;
            }

            for (int i = shown; i < MaxStatusIcons; i++)
            {
                _statusIcons[i].Hide();
            }
        }

        private static string RankCaption(CombatantRank rank)
        {
            switch (rank)
            {
                case CombatantRank.Elite: return "ELITE";
                case CombatantRank.Boss: return "BOSS";
                case CombatantRank.Summon: return "SUMMON";
                case CombatantRank.Hero: return string.Empty;
                default: return string.Empty;
            }
        }

        private static Color RankColor(CombatantRank rank)
        {
            switch (rank)
            {
                case CombatantRank.Elite: return RiftbornPalette.Violet;
                case CombatantRank.Boss: return RiftbornPalette.BossHealth;
                case CombatantRank.Summon: return RiftbornPalette.Azure;
                default: return RiftbornPalette.TextSecondary;
            }
        }

        /// <summary>A single buff or debuff pip with its stack count.</summary>
        private sealed class StatusIcon
        {
            private Image _background;
            private Text _stacks;

            public static StatusIcon Create(Transform parent)
            {
                var icon = new StatusIcon();

                icon._background = UiFactory.Panel(parent, "Status", Color.white, 8);
                var layout = icon._background.gameObject.AddComponent<LayoutElement>();
                layout.preferredWidth = 34f;
                layout.preferredHeight = 34f;
                layout.flexibleWidth = 0f;

                icon._stacks = UiFactory.Label(
                    icon._background.transform,
                    "Stacks",
                    string.Empty,
                    20,
                    RiftbornPalette.VoidBlack,
                    TextAnchor.MiddleCenter,
                    FontStyle.Bold);

                icon._background.gameObject.SetActive(false);
                return icon;
            }

            public void Show(StatusRuntime status)
            {
                _background.gameObject.SetActive(true);
                _background.color = RiftbornPalette.Hex(status.Definition.ColorHex);

                // Duration reads as transparency, so a status about to lapse is visibly fading.
                float remaining = Mathf.Clamp01(status.DurationFraction);
                _background.color = _background.color.WithAlpha(Mathf.Lerp(0.45f, 1f, remaining));

                _stacks.text = status.Stacks > 1 ? status.Stacks.ToString() : string.Empty;
            }

            public void Hide()
            {
                _background.gameObject.SetActive(false);
            }
        }
    }
}
