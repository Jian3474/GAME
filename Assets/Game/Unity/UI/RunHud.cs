using System;
using System.Collections.Generic;
using Riftborn.Core.Foundation;
using Riftborn.Core.Run;
using Riftborn.Unity.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace Riftborn.Unity.UI
{
    /// <summary>
    /// The persistent frame around a run: where you are, what you have, how fast time moves.
    /// </summary>
    /// <remarks>
    /// Power is the number the player watches climb, so it gets the largest treatment and a
    /// pulse whenever it changes. The encounter track is the other half of the loop's
    /// legibility — at a glance the player should know how far in they are and what is coming.
    /// </remarks>
    public sealed class RunHud : MonoBehaviour
    {
        private readonly List<Image> _trackNodes = new List<Image>(12);

        private RectTransform _trackRoot;
        private Text _powerValue;
        private Text _goldValue;
        private Text _stageLabel;
        private Text _heroLabel;
        private Button _speedButton;
        private Text _speedLabel;

        private double _displayedPower;
        private double _targetPower;
        private float _pulseRemaining;

        public event Action SpeedToggled;

        public static RunHud Create(Transform parent)
        {
            RectTransform root = UiFactory.Rect(parent, "RunHud");
            var hud = root.gameObject.AddComponent<RunHud>();

            // ---- Top bar ----
            Image topBar = UiFactory.Panel(root, "TopBar", RiftbornPalette.Panel.WithAlpha(0.94f), 0);
            UiFactory.Anchor(topBar.rectTransform, 0f, 0.915f, 1f, 1f);

            hud._heroLabel = UiFactory.Label(
                topBar.transform, "Hero", string.Empty, 30,
                RiftbornPalette.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Anchor(hud._heroLabel.rectTransform, 0.04f, 0.42f, 0.5f, 0.82f);

            hud._stageLabel = UiFactory.Label(
                topBar.transform, "Stage", string.Empty, 22,
                RiftbornPalette.TextSecondary, TextAnchor.MiddleLeft);
            UiFactory.Anchor(hud._stageLabel.rectTransform, 0.04f, 0.12f, 0.5f, 0.44f);

            Text powerCaption = UiFactory.Label(
                topBar.transform, "PowerCaption", "POWER", 20,
                RiftbornPalette.TextMuted, TextAnchor.MiddleRight, FontStyle.Bold);
            UiFactory.Anchor(powerCaption.rectTransform, 0.5f, 0.55f, 0.96f, 0.86f);

            hud._powerValue = UiFactory.Label(
                topBar.transform, "PowerValue", "0", 46,
                RiftbornPalette.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            UiFactory.Anchor(hud._powerValue.rectTransform, 0.5f, 0.14f, 0.96f, 0.58f);

            // ---- Encounter track ----
            RectTransform track = UiFactory.Rect(root, "EncounterTrack");
            UiFactory.Anchor(track, 0.06f, 0.875f, 0.94f, 0.912f);
            UiFactory.HorizontalLayout(track, 8f);
            hud._trackRoot = track;

            // ---- Bottom bar ----
            Image bottomBar = UiFactory.Panel(root, "BottomBar", RiftbornPalette.Panel.WithAlpha(0.94f), 0);
            UiFactory.Anchor(bottomBar.rectTransform, 0f, 0f, 1f, 0.115f);

            hud._goldValue = UiFactory.Label(
                bottomBar.transform, "Gold", "0", 32,
                RiftbornPalette.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Anchor(hud._goldValue.rectTransform, 0.06f, 0.2f, 0.5f, 0.8f);

            hud._speedButton = UiFactory.Button(
                bottomBar.transform, "Speed", "1x",
                RiftbornPalette.PanelRaised, RiftbornPalette.TextPrimary, 34);
            UiFactory.Fixed(
                hud._speedButton.GetComponent<RectTransform>(),
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(-40f, 0f),
                new Vector2(180f, 84f));

            hud._speedLabel = hud._speedButton.GetComponentInChildren<Text>();
            hud._speedButton.onClick.AddListener(() => hud.SpeedToggled?.Invoke());

            return hud;
        }

        /// <summary>Rebuilds the encounter track for a new run.</summary>
        public void BuildTrack(IEncounterSource encounters)
        {
            for (int i = 0; i < _trackNodes.Count; i++)
            {
                Destroy(_trackNodes[i].gameObject);
            }

            _trackNodes.Clear();

            int count = encounters.Count;
            if (count <= 0)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                RunEncounter encounter = encounters.GetEncounter(i);
                Image node = UiFactory.Panel(_trackRoot, "Node" + i, ColorFor(encounter.Kind).WithAlpha(0.3f), 6);
                _trackNodes.Add(node);
            }
        }

        public void SetProgress(int currentIndex, IEncounterSource encounters)
        {
            for (int i = 0; i < _trackNodes.Count; i++)
            {
                RunEncounter encounter = encounters.GetEncounter(i);
                Color color = ColorFor(encounter.Kind);

                if (i < currentIndex)
                {
                    _trackNodes[i].color = color.WithAlpha(0.85f);
                }
                else if (i == currentIndex)
                {
                    // Breathe on the current node so the eye finds it immediately.
                    float pulse = 0.72f + Mathf.PingPong(Time.time * 0.9f, 0.28f);
                    _trackNodes[i].color = Color.Lerp(color, Color.white, 0.25f).WithAlpha(pulse);
                }
                else
                {
                    _trackNodes[i].color = color.WithAlpha(0.22f);
                }
            }
        }

        public void SetHero(string heroName, int level)
        {
            _heroLabel.text = heroName.ToUpperInvariant();
            _stageLabel.text = "LEVEL " + level;
        }

        public void SetGold(int gold)
        {
            _goldValue.text = "GOLD  " + GameMath.FormatCompact(gold);
        }

        public void SetSpeed(float multiplier)
        {
            _speedLabel.text = multiplier.ToString("0.#") + "x";
        }

        /// <summary>
        /// Sets the power readout. The number counts up rather than snapping, because a value
        /// that jumps is a value the player never sees change.
        /// </summary>
        public void SetPower(double power)
        {
            if (power > _targetPower + 0.5d)
            {
                _pulseRemaining = 0.5f;
            }

            _targetPower = power;
        }

        private void Update()
        {
            if (Math.Abs(_displayedPower - _targetPower) > 0.5d)
            {
                double step = Math.Max(Math.Abs(_targetPower - _displayedPower) * 6d, 40d) * Time.deltaTime;
                _displayedPower = _displayedPower < _targetPower
                    ? Math.Min(_targetPower, _displayedPower + step)
                    : Math.Max(_targetPower, _displayedPower - step);

                _powerValue.text = GameMath.FormatCompact(_displayedPower);
            }

            if (_pulseRemaining > 0f)
            {
                _pulseRemaining -= Time.deltaTime;
                float t = Mathf.Clamp01(_pulseRemaining / 0.5f);
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.18f;
                _powerValue.rectTransform.localScale = Vector3.one * scale;
                _powerValue.color = Color.Lerp(RiftbornPalette.Gold, Color.white, t * 0.6f);
            }
            else
            {
                _powerValue.rectTransform.localScale = Vector3.one;
                _powerValue.color = RiftbornPalette.Gold;
            }
        }

        private static Color ColorFor(EncounterKind kind)
        {
            switch (kind)
            {
                case EncounterKind.EliteBattle: return RiftbornPalette.Violet;
                case EncounterKind.Boss: return RiftbornPalette.BossHealth;
                case EncounterKind.Treasure: return RiftbornPalette.Gold;
                case EncounterKind.Rest: return RiftbornPalette.Jade;
                default: return RiftbornPalette.TextSecondary;
            }
        }
    }
}
