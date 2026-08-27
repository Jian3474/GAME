using System.Collections.Generic;
using Riftborn.Core.Combat;
using Riftborn.Core.Content;
using Riftborn.Core.Foundation;
using UnityEngine;
using UnityEngine.UI;

namespace Riftborn.Unity.Presentation
{
    /// <summary>
    /// Turns the simulation's event stream into everything the player sees and feels.
    /// </summary>
    /// <remarks>
    /// Implements <see cref="IBattleEventSink"/>, so it is the only thing standing between a
    /// silent, headless battle and a loud one. Events are queued and drained in Update rather
    /// than handled inline, because the simulation can advance several ticks inside a single
    /// frame and reacting mid-tick would let presentation code run while combat state is
    /// still settling.
    /// </remarks>
    public sealed class BattleViewController : MonoBehaviour, IBattleEventSink
    {
        private const int EnemySlots = 4;
        private const int AllySlots = 3;
        private const float ShakeDuration = 0.16f;

        private readonly Queue<BattleEvent> _pending = new Queue<BattleEvent>(64);
        private readonly List<CombatantView> _enemyViews = new List<CombatantView>(EnemySlots);
        private readonly List<CombatantView> _allyViews = new List<CombatantView>(AllySlots);
        private readonly Dictionary<int, CombatantView> _byCombatantId = new Dictionary<int, CombatantView>(8);

        private BattleSimulation _battle;
        private CombatantView _heroView;
        private FloatingTextLayer _floatingText;
        private RectTransform _shakeRoot;
        private RectTransform _floatingRect;
        private Text _logLabel;

        private int _knownRosterCount;
        private float _shakeRemaining;
        private float _shakeStrength;
        private float _logTimeout;

        public static BattleViewController Create(Transform parent)
        {
            RectTransform root = UiFactory.Rect(parent, "BattleView");
            var controller = root.gameObject.AddComponent<BattleViewController>();

            // Everything that shakes lives under this, so the shake never moves the HUD.
            RectTransform shakeRoot = UiFactory.Rect(root, "Shake");
            controller._shakeRoot = shakeRoot;

            // Enemy column, upper half.
            RectTransform enemyColumn = UiFactory.Rect(shakeRoot, "Enemies");
            UiFactory.Anchor(enemyColumn, 0.04f, 0.46f, 0.96f, 0.90f);
            UiFactory.VerticalLayout(enemyColumn, 12f).childForceExpandHeight = true;

            for (int i = 0; i < EnemySlots; i++)
            {
                CombatantView view = CombatantView.Create(enemyColumn, CombatantViewStyle.Enemy);
                var layout = view.gameObject.AddComponent<LayoutElement>();
                layout.preferredHeight = 132f;
                view.gameObject.SetActive(false);
                controller._enemyViews.Add(view);
            }

            // Battle log line, centre of the screen where the eye already is.
            controller._logLabel = UiFactory.Label(
                shakeRoot,
                "BattleLog",
                string.Empty,
                30,
                RiftbornPalette.Violet,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            UiFactory.Anchor(controller._logLabel.rectTransform, 0.05f, 0.395f, 0.95f, 0.45f);

            // Summoned allies, a compact strip above the hero.
            RectTransform allyRow = UiFactory.Rect(shakeRoot, "Allies");
            UiFactory.Anchor(allyRow, 0.04f, 0.29f, 0.96f, 0.385f);
            UiFactory.HorizontalLayout(allyRow, 10f);

            for (int i = 0; i < AllySlots; i++)
            {
                CombatantView view = CombatantView.Create(allyRow, CombatantViewStyle.Enemy);
                view.gameObject.SetActive(false);
                controller._allyViews.Add(view);
            }

            // Hero, anchored low where a thumb naturally rests.
            RectTransform heroSlot = UiFactory.Rect(shakeRoot, "HeroSlot");
            UiFactory.Anchor(heroSlot, 0.04f, 0.15f, 0.96f, 0.28f);
            controller._heroView = CombatantView.Create(heroSlot, CombatantViewStyle.Hero);

            controller._floatingText = FloatingTextLayer.Create(root);
            controller._floatingRect = controller._floatingText.GetComponent<RectTransform>();

            return controller;
        }

        /// <summary>Points the view at a new battle and lays out its roster.</summary>
        public void Bind(BattleSimulation battle)
        {
            _battle = battle;
            _pending.Clear();
            _byCombatantId.Clear();
            _logLabel.text = string.Empty;
            _logTimeout = 0f;

            RefreshRoster();
        }

        public void Unbind()
        {
            _battle = null;
            _pending.Clear();
            _byCombatantId.Clear();

            for (int i = 0; i < _enemyViews.Count; i++)
            {
                _enemyViews[i].gameObject.SetActive(false);
            }

            for (int i = 0; i < _allyViews.Count; i++)
            {
                _allyViews[i].gameObject.SetActive(false);
            }
        }

        public void OnBattleEvent(in BattleEvent battleEvent)
        {
            _pending.Enqueue(battleEvent);
        }

        private void Update()
        {
            if (_battle != null && _battle.All.Count != _knownRosterCount)
            {
                // A summon joined mid-fight.
                RefreshRoster();
            }

            while (_pending.Count > 0)
            {
                Handle(_pending.Dequeue());
            }

            UpdateShake();

            if (_logTimeout > 0f)
            {
                _logTimeout -= Time.deltaTime;
                if (_logTimeout <= 0f)
                {
                    _logLabel.text = string.Empty;
                }
            }
        }

        private void RefreshRoster()
        {
            if (_battle == null)
            {
                return;
            }

            _knownRosterCount = _battle.All.Count;
            _byCombatantId.Clear();

            int enemyIndex = 0;
            int allyIndex = 0;

            for (int i = 0; i < _battle.All.Count; i++)
            {
                Combatant combatant = _battle.All[i];

                if (combatant.Team == Team.Enemy)
                {
                    if (enemyIndex >= _enemyViews.Count)
                    {
                        continue;
                    }

                    CombatantView view = _enemyViews[enemyIndex++];
                    view.Bind(combatant);
                    _byCombatantId[combatant.Id] = view;
                }
                else if (combatant.IsSummon)
                {
                    if (allyIndex >= _allyViews.Count)
                    {
                        continue;
                    }

                    CombatantView view = _allyViews[allyIndex++];
                    view.Bind(combatant);
                    _byCombatantId[combatant.Id] = view;
                }
                else
                {
                    _heroView.Bind(combatant);
                    _byCombatantId[combatant.Id] = _heroView;
                }
            }

            for (int i = enemyIndex; i < _enemyViews.Count; i++)
            {
                _enemyViews[i].gameObject.SetActive(false);
            }

            for (int i = allyIndex; i < _allyViews.Count; i++)
            {
                _allyViews[i].gameObject.SetActive(false);
            }
        }

        private void Handle(BattleEvent battleEvent)
        {
            switch (battleEvent.Type)
            {
                case BattleEventType.BasicAttack:
                    Attacker(battleEvent.SourceId)?.PlayAttack();
                    break;

                case BattleEventType.AbilityCast:
                    Attacker(battleEvent.SourceId)?.PlayAttack();
                    ShowLog(battleEvent.Label, RiftbornPalette.Violet);
                    Shake(0.35f);
                    break;

                case BattleEventType.Damage:
                    ShowDamage(battleEvent);
                    break;

                case BattleEventType.Heal:
                    ShowFloater(battleEvent.TargetId, "+" + Format(battleEvent.Amount), RiftbornPalette.HealText, 0.85f);
                    break;

                case BattleEventType.Dodge:
                    ShowFloater(battleEvent.TargetId, "MISS", RiftbornPalette.MissText, 0.8f);
                    break;

                case BattleEventType.ShieldGained:
                    ShowFloater(battleEvent.TargetId, "SHIELD", RiftbornPalette.Shield, 0.8f);
                    break;

                case BattleEventType.StatusApplied:
                    ShowFloater(battleEvent.TargetId, battleEvent.Label, RiftbornPalette.TextSecondary, 0.7f);
                    break;

                case BattleEventType.Summon:
                    ShowLog(battleEvent.Label, RiftbornPalette.Azure);
                    break;

                case BattleEventType.Death:
                    Shake(0.5f);
                    break;
            }
        }

        private void ShowDamage(BattleEvent battleEvent)
        {
            CombatantView target = ViewFor(battleEvent.TargetId);
            if (target == null)
            {
                return;
            }

            target.PlayHit(battleEvent.IsCrit);

            bool incomingOnHero = target == _heroView;
            Color color;
            float scale;

            if (battleEvent.IsCrit)
            {
                color = RiftbornPalette.DamageCrit;
                scale = 1.35f;
                Shake(0.55f);
            }
            else if (incomingOnHero)
            {
                color = RiftbornPalette.DamageIncoming;
                scale = 0.95f;
            }
            else
            {
                color = RiftbornPalette.DamageNormal;
                scale = 1f;
            }

            // Damage-over-time ticks are frequent and small; shrinking them keeps the big hits
            // legible instead of drowning them in bleed numbers.
            if ((battleEvent.Tags & DamageTag.DamageOverTime) != 0)
            {
                color = RiftbornPalette.DamageOverTime;
                scale = 0.72f;
            }

            ShowFloater(battleEvent.TargetId, Format(battleEvent.Amount), color, scale);
        }

        private void ShowFloater(int combatantId, string value, Color color, float scale)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            CombatantView view = ViewFor(combatantId);
            if (view == null)
            {
                return;
            }

            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, view.HitPoint.position);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_floatingRect, screen, null, out Vector2 local))
            {
                return;
            }

            _floatingText.Spawn(local, value, color, scale);
        }

        private void ShowLog(string message, Color color)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            _logLabel.text = message.ToUpperInvariant();
            _logLabel.color = color;
            _logTimeout = 1.1f;
        }

        private CombatantView ViewFor(int combatantId)
        {
            return _byCombatantId.TryGetValue(combatantId, out CombatantView view) && view.gameObject.activeSelf
                ? view
                : null;
        }

        private CombatantView Attacker(int combatantId)
        {
            return combatantId < 0 ? null : ViewFor(combatantId);
        }

        private void Shake(float strength)
        {
            _shakeStrength = Mathf.Max(_shakeStrength, strength);
            _shakeRemaining = ShakeDuration;
        }

        private void UpdateShake()
        {
            if (_shakeRemaining <= 0f)
            {
                if (_shakeRoot.anchoredPosition != Vector2.zero)
                {
                    _shakeRoot.anchoredPosition = Vector2.Lerp(_shakeRoot.anchoredPosition, Vector2.zero, Time.deltaTime * 18f);
                }

                return;
            }

            _shakeRemaining -= Time.deltaTime;

            float falloff = Mathf.Clamp01(_shakeRemaining / ShakeDuration);
            float magnitude = _shakeStrength * falloff * 9f;

            _shakeRoot.anchoredPosition = new Vector2(
                Random.Range(-magnitude, magnitude),
                Random.Range(-magnitude, magnitude));

            if (_shakeRemaining <= 0f)
            {
                _shakeStrength = 0f;
            }
        }

        private static string Format(float amount)
        {
            return GameMath.FormatCompact(Mathf.Round(amount));
        }
    }
}
