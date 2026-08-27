using System;
using Riftborn.Core.Combat;
using Riftborn.Core.Content;
using Riftborn.Core.Foundation;
using Riftborn.Core.Progression;
using Riftborn.Core.Run;
using Riftborn.Core.Save;
using Riftborn.Unity.Content;
using Riftborn.Unity.Presentation;
using Riftborn.Unity.Services;
using Riftborn.Unity.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Riftborn.Unity.Bootstrap
{
    /// <summary>
    /// The composition root: builds every service, wires the UI to the run, and drives time.
    /// </summary>
    /// <remarks>
    /// One place constructs the object graph, and it is a <c>MonoBehaviour</c> in the scene
    /// rather than a static singleton. Anything that needs a service is handed it. That is what
    /// keeps the rules layer testable and lets a second run be simulated (offline catch-up,
    /// balance probes) without fighting global state.
    ///
    /// This class deliberately holds no game rules. It reads <see cref="RunController.Phase"/>
    /// and shows the matching screen; every decision about what happens next belongs to Core.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class RiftbornGame : MonoBehaviour
    {
        private static readonly float[] SpeedSteps = { 1f, 2f, 3f };
        private static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);

        [Header("Content")]
        [Tooltip("Optional. When empty the code-defined starter content is used, which is enough to play.")]
        [SerializeField]
        private ContentDatabase _contentDatabase;

        [Header("Run")]
        [SerializeField]
        private string _heroId = StarterContent.HeroVaryn;

        [Tooltip("Zero picks a fresh random seed for every run.")]
        [SerializeField]
        private ulong _fixedSeed;

        [Header("Persistence")]
        [Tooltip("Off while iterating on balance, so every launch starts from a clean profile.")]
        [SerializeField]
        private bool _persistProgress = true;

        private ContentCatalog _catalog;
        private SaveService _saveService;
        private HeroState _heroState;
        private RunController _run;
        private IEncounterSource _encounters;

        private RunHud _hud;
        private BattleViewController _battleView;
        private SkillSelectionPanel _skillSelection;
        private RunSummaryPanel _summary;
        private EncounterBanner _banner;

        private int _speedIndex;
        private bool _waitingOnBanner;

        private float Speed => SpeedSteps[_speedIndex];

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;

            _catalog = _contentDatabase != null ? _contentDatabase.BuildCatalog() : StarterContent.Build();

            ISaveStore store = _persistProgress ? new FileSaveStore() : (ISaveStore)new InMemorySaveStore();
            _saveService = new SaveService(store, new JsonSaveSerializer(prettyPrint: true));
            _saveService.LoadOrCreate(_heroId);

            _heroState = _saveService.BuildHeroState(_heroId);

            BuildUi();
        }

        private void Start()
        {
            StartRun();
        }

        private void Update()
        {
            if (_run == null)
            {
                return;
            }

            if (_run.Phase == RunPhase.Battling)
            {
                _run.Advance(Time.deltaTime * Speed);
            }

            UpdateHud();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                PersistProgress();
            }
        }

        private void OnApplicationQuit()
        {
            PersistProgress();
        }

        // ---- Setup ----

        private void BuildUi()
        {
            Canvas canvas = UiFactory.CreateCanvas("RiftbornCanvas", ReferenceResolution);
            canvas.transform.SetParent(transform, false);

            // Backdrop: near-black with a violet bloom behind the fight, so the dark fantasy
            // palette never collapses into a flat unreadable rectangle.
            UiFactory.Panel(canvas.transform, "Backdrop", RiftbornPalette.Backdrop, 0);
            Image bloom = UiFactory.Glow(canvas.transform, "Bloom", RiftbornPalette.VioletDeep.WithAlpha(0.18f));
            UiFactory.Anchor(bloom.rectTransform, -0.2f, 0.28f, 1.2f, 1.05f);

            _battleView = BattleViewController.Create(canvas.transform);
            _hud = RunHud.Create(canvas.transform);
            _banner = EncounterBanner.Create(canvas.transform);
            _skillSelection = SkillSelectionPanel.Create(canvas.transform, _catalog);
            _summary = RunSummaryPanel.Create(canvas.transform);

            _hud.SpeedToggled += CycleSpeed;
            _hud.SetSpeed(Speed);
            _skillSelection.CardChosen += OnCardChosen;
            _skillSelection.Skipped += OnSkillSkipped;
            _summary.RestartRequested += StartRun;
        }

        private void StartRun()
        {
            _summary.Hide();
            _skillSelection.Hide();
            _battleView.Unbind();
            _banner.Cancel();
            _waitingOnBanner = false;

            ulong seed = _fixedSeed != 0UL ? _fixedSeed : NewSeed();
            var random = new RunRandom(seed);

            int stageLevel = Mathf.Max(1, _saveService.Data.HighestStageCleared + 1);

            _encounters = new LinearEncounterSource(
                LinearEncounterSource.DefaultPattern,
                StarterContent.NormalEnemyIds,
                StarterContent.EliteEnemyIds,
                StarterContent.BossEnemyIds,
                random.Map,
                stageLevel);

            _run = new RunController(_catalog, _heroState, _encounters, random, new RunSettings(), _battleView);
            _run.PhaseChanged += OnPhaseChanged;
            _run.Loadout.SynergyActivated += OnSynergyActivated;

            _hud.BuildTrack(_encounters);
            _hud.SetHero(_catalog.GetHero(_heroId).DisplayName, _heroState.Level);

            _run.Start();
            OnPhaseChanged(_run.Phase);
        }

        // ---- Phase handling ----

        private void OnPhaseChanged(RunPhase phase)
        {
            switch (phase)
            {
                case RunPhase.EncounterReady:
                    ShowEncounterIntro();
                    break;

                case RunPhase.ChoosingSkill:
                    _skillSelection.Show(_run.PendingOffers, _run.Loadout, _run.EncounterIndex + 1);
                    break;

                case RunPhase.Completed:
                    FinishRun(victory: true);
                    break;

                case RunPhase.Failed:
                    FinishRun(victory: false);
                    break;
            }
        }

        private void ShowEncounterIntro()
        {
            if (_waitingOnBanner)
            {
                return;
            }

            _waitingOnBanner = true;
            _skillSelection.Hide();

            _banner.Show(_run.CurrentEncounter, _run.TotalEncounters, () =>
            {
                _waitingOnBanner = false;

                // The run may have been restarted while the banner was on screen.
                if (_run == null || _run.Phase != RunPhase.EncounterReady)
                {
                    return;
                }

                _run.BeginEncounter();
                _battleView.Bind(_run.Battle);
            });
        }

        private void OnCardChosen(int index)
        {
            _skillSelection.Hide();
            _run.ChooseSkill(index);
        }

        private void OnSkillSkipped()
        {
            _skillSelection.Hide();
            _run.SkipSkillSelection();
        }

        private void OnSynergyActivated(SynergyDefinition synergy)
        {
            Debug.Log("[Riftborn] Synergy activated: " + synergy.DisplayName);
        }

        private void FinishRun(bool victory)
        {
            _battleView.Unbind();

            // Meta progression is banked here, on the way out of a run — the one place the
            // profile changes, so there is a single answer to "where did my XP go".
            _heroState.AddExperience(_run.ExperienceEarned);
            _saveService.Data.Gold += _run.GoldEarned;

            if (victory)
            {
                _saveService.Data.HighestStageCleared = Mathf.Max(
                    _saveService.Data.HighestStageCleared,
                    _run.CurrentEncounter != null ? _run.CurrentEncounter.EnemyLevel : 1);
            }

            _saveService.WriteHeroState(_heroState);
            PersistProgress();

            _summary.Show(_run, victory);
        }

        private void PersistProgress()
        {
            _saveService?.Flush(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        // ---- Frame updates ----

        private void UpdateHud()
        {
            _hud.SetGold((int)_saveService.Data.Gold + _run.GoldEarned);
            _hud.SetProgress(_run.EncounterIndex, _encounters);

            // Power is read from the live combatant so run skills and synergies are included:
            // watching it jump the instant a card is taken is most of the reward for taking one.
            Core.Stats.StatSheet sheet = _run.Hero != null
                ? _run.Hero.Stats
                : CombatantFactory.BuildHeroStatSheet(_heroState, _catalog);

            _hud.SetPower(PowerRating.Compute(sheet));
        }

        private void CycleSpeed()
        {
            _speedIndex = (_speedIndex + 1) % SpeedSteps.Length;
            _hud.SetSpeed(Speed);
        }

        private static ulong NewSeed()
        {
            // Two draws because UnityEngine.Random only yields 31 usable bits at a time.
            ulong high = (ulong)UnityEngine.Random.Range(1, int.MaxValue);
            ulong low = (ulong)UnityEngine.Random.Range(1, int.MaxValue);
            return (high << 32) ^ low;
        }
    }
}
