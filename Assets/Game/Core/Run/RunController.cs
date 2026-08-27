using System;
using System.Collections.Generic;
using Riftborn.Core.Combat;
using Riftborn.Core.Content;
using Riftborn.Core.Foundation;
using Riftborn.Core.Progression;

namespace Riftborn.Core.Run
{
    public enum RunPhase
    {
        NotStarted = 0,

        /// <summary>An encounter is queued and waiting to be entered.</summary>
        EncounterReady = 1,

        Battling = 2,

        /// <summary>Victory resolved; the player is picking one of the offered cards.</summary>
        ChoosingSkill = 3,

        /// <summary>The final encounter was cleared.</summary>
        Completed = 4,

        Failed = 5
    }

    public sealed class RunSettings
    {
        public int SkillChoiceCount { get; set; } = 3;

        /// <summary>Health restored after a normal victory, as a fraction of maximum.</summary>
        public float HealAfterNormal { get; set; } = CombatTuning.HealAfterNormalEncounter;

        public float HealAfterElite { get; set; } = CombatTuning.HealAfterEliteEncounter;

        public int BaseGoldPerEncounter { get; set; } = 12;
    }

    /// <summary>
    /// Drives one run: encounter -> auto battle -> card choice -> next encounter.
    /// </summary>
    /// <remarks>
    /// This is the loop the whole vertical slice exists to prove. It owns sequencing and nothing
    /// else — it does not know how a battle resolves, how cards are drawn, or where encounters
    /// come from. Each of those is behind its own type, which is why the board system can replace
    /// <see cref="IEncounterSource"/> without this class changing at all.
    ///
    /// Health carries between encounters as a *fraction* of maximum. A card that raises Max Health
    /// then reads as "tougher from here on", not as a free full heal or a sudden death.
    /// </remarks>
    public sealed class RunController
    {
        private readonly IContentCatalog _catalog;
        private readonly HeroState _heroState;
        private readonly IEncounterSource _encounters;
        private readonly RunSettings _settings;
        private readonly IBattleEventSink _eventSink;
        private readonly List<RunSkillDefinition> _pendingOffers = new List<RunSkillDefinition>(3);

        private float _heroHealthFraction = 1f;

        public RunController(
            IContentCatalog catalog,
            HeroState heroState,
            IEncounterSource encounters,
            RunRandom random,
            RunSettings settings = null,
            IBattleEventSink eventSink = null)
        {
            _catalog = catalog;
            _heroState = heroState;
            _encounters = encounters;
            Random = random;
            _settings = settings ?? new RunSettings();
            _eventSink = eventSink;
            Loadout = new RunLoadout();
        }

        public RunRandom Random { get; }

        public RunLoadout Loadout { get; }

        public RunPhase Phase { get; private set; } = RunPhase.NotStarted;

        public int EncounterIndex { get; private set; }

        public RunEncounter CurrentEncounter { get; private set; }

        public BattleSimulation Battle { get; private set; }

        /// <summary>The hero as it exists in the current battle. Null between encounters.</summary>
        public Combatant Hero { get; private set; }

        public IReadOnlyList<RunSkillDefinition> PendingOffers => _pendingOffers;

        public BattleResult LastResult { get; private set; }

        public int GoldEarned { get; private set; }

        public int ExperienceEarned { get; private set; }

        public int EncountersCleared { get; private set; }

        public int TotalEncounters => _encounters.Count;

        public float HeroHealthFraction => _heroHealthFraction;

        public bool IsOver => Phase == RunPhase.Completed || Phase == RunPhase.Failed;

        public event Action<RunPhase> PhaseChanged;

        public event Action<BattleResult> EncounterResolved;

        public event Action<RunSkillDefinition> SkillChosen;

        public void Start()
        {
            if (Phase != RunPhase.NotStarted)
            {
                return;
            }

            EncounterIndex = 0;
            EncountersCleared = 0;
            GoldEarned = 0;
            ExperienceEarned = 0;
            _heroHealthFraction = 1f;
            Loadout.Clear();

            CurrentEncounter = _encounters.GetEncounter(EncounterIndex);
            SetPhase(CurrentEncounter == null ? RunPhase.Completed : RunPhase.EncounterReady);
        }

        /// <summary>Builds the battle for the current encounter and starts it.</summary>
        public void BeginEncounter()
        {
            if (Phase != RunPhase.EncounterReady || CurrentEncounter == null)
            {
                return;
            }

            Battle = new BattleSimulation(_catalog, Random.Combat, _eventSink);

            Hero = CombatantFactory.CreateHero(Battle.NextCombatantId(), _heroState, _catalog);
            Loadout.ApplyTo(Hero, _catalog);

            // Applying the loadout can change Max Health, so health is restored from the carried
            // fraction only after every modifier is in place.
            Hero.SetHealth(Hero.MaxHealth * _heroHealthFraction);
            Battle.Add(Hero);

            for (int i = 0; i < CurrentEncounter.EnemyIds.Length; i++)
            {
                EnemyDefinition definition = _catalog.GetEnemy(CurrentEncounter.EnemyIds[i]);
                Combatant enemy = CombatantFactory.CreateEnemy(
                    Battle.NextCombatantId(),
                    definition,
                    CurrentEncounter.EnemyLevel,
                    _catalog,
                    CurrentEncounter.Scaling);

                Battle.Add(enemy);
            }

            Battle.Start();
            SetPhase(RunPhase.Battling);

            // A battle can end the instant it starts (an on-start effect finishing a lone enemy).
            if (Battle.State == BattleState.Finished)
            {
                ResolveBattle();
            }
        }

        /// <summary>Advances the active battle by real time. Transitions phase when it ends.</summary>
        public void Advance(float deltaTime)
        {
            if (Phase != RunPhase.Battling || Battle == null)
            {
                return;
            }

            Battle.Advance(deltaTime);

            if (Battle.State == BattleState.Finished)
            {
                ResolveBattle();
            }
        }

        /// <summary>
        /// Resolves the current encounter instantly. Used by tests, by balance tooling and by
        /// the future "skip battle" convenience for players replaying cleared content.
        /// </summary>
        public BattleResult FastForwardEncounter()
        {
            if (Phase == RunPhase.EncounterReady)
            {
                BeginEncounter();
            }

            if (Phase != RunPhase.Battling || Battle == null)
            {
                return LastResult;
            }

            Battle.RunToCompletion();
            ResolveBattle();
            return LastResult;
        }

        public void ChooseSkill(int offerIndex)
        {
            if (Phase != RunPhase.ChoosingSkill)
            {
                return;
            }

            if (offerIndex >= 0 && offerIndex < _pendingOffers.Count)
            {
                RunSkillDefinition skill = _pendingOffers[offerIndex];
                Loadout.Add(skill, _catalog);
                SkillChosen?.Invoke(skill);
            }

            _pendingOffers.Clear();
            AdvanceToNextEncounter();
        }

        /// <summary>Declines the offer. Kept explicit so "no thanks" is a decision, not a stuck state.</summary>
        public void SkipSkillSelection()
        {
            ChooseSkill(-1);
        }

        private void ResolveBattle()
        {
            LastResult = Battle.BuildResult();
            EncounterResolved?.Invoke(LastResult);

            if (!LastResult.IsVictory)
            {
                _heroHealthFraction = 0f;
                SetPhase(RunPhase.Failed);
                return;
            }

            EncountersCleared++;
            AwardEncounterRewards();

            float healFraction = CurrentEncounter.Kind == EncounterKind.NormalBattle
                ? _settings.HealAfterNormal
                : _settings.HealAfterElite;

            _heroHealthFraction = GameMath.Clamp01(Hero.HealthFraction + healFraction);

            if (_encounters.IsFinalEncounter(EncounterIndex))
            {
                SetPhase(RunPhase.Completed);
                return;
            }

            _pendingOffers.Clear();
            _pendingOffers.AddRange(RunSkillDraft.Offer(
                _catalog,
                Loadout,
                Random.Draft,
                EncounterIndex,
                _settings.SkillChoiceCount,
                Hero.Stats.Get(Stats.StatType.Luck)));

            if (_pendingOffers.Count == 0)
            {
                // Pool exhausted: never strand the player on an empty choice screen.
                AdvanceToNextEncounter();
                return;
            }

            SetPhase(RunPhase.ChoosingSkill);
        }

        private void AwardEncounterRewards()
        {
            int gold = _settings.BaseGoldPerEncounter;
            int experience = 0;

            var enemies = Battle.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                Combatant enemy = enemies[i];
                if (enemy.IsSummon)
                {
                    continue;
                }

                EnemyDefinition definition = _catalog.GetEnemy(enemy.DefinitionId);
                gold += definition.GoldReward;
                experience += definition.ExperienceReward;
            }

            GoldEarned += gold;
            ExperienceEarned += experience;
        }

        private void AdvanceToNextEncounter()
        {
            EncounterIndex++;
            CurrentEncounter = _encounters.GetEncounter(EncounterIndex);

            if (CurrentEncounter == null)
            {
                SetPhase(RunPhase.Completed);
                return;
            }

            SetPhase(RunPhase.EncounterReady);
        }

        private void SetPhase(RunPhase phase)
        {
            if (Phase == phase)
            {
                return;
            }

            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }
    }
}
