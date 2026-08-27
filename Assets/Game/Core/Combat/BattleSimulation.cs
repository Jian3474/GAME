using System.Collections.Generic;
using Riftborn.Core.Content;
using Riftborn.Core.Foundation;
using Riftborn.Core.Stats;

namespace Riftborn.Core.Combat
{
    /// <summary>
    /// A single automatic battle, advanced in fixed 20 Hz steps.
    /// </summary>
    /// <remarks>
    /// Fixed timestep, not frame-driven: a battle resolves identically on a 30 fps phone, a
    /// 120 fps phone, and headless during offline reward catch-up. Everything the player sees
    /// is derived from the event stream; nothing visual feeds back into the simulation.
    ///
    /// The class stays a coordinator. Damage maths lives in <see cref="DamageCalculator"/>,
    /// effect application in <see cref="EffectResolver"/>, per-entity state on
    /// <see cref="Combatant"/>. It owns ordering and lifecycle, and nothing else.
    /// </remarks>
    public sealed class BattleSimulation
    {
        private readonly List<Combatant> _all = new List<Combatant>(8);
        private readonly List<Combatant> _players = new List<Combatant>(4);
        private readonly List<Combatant> _enemies = new List<Combatant>(6);

        private readonly List<StatusRuntime> _tickingStatuses = new List<StatusRuntime>(8);
        private readonly List<StatusRuntime> _expiredStatuses = new List<StatusRuntime>(8);

        private readonly BattleContext _context;

        private float _accumulator;
        private int _nextCombatantId;

        public BattleSimulation(IContentCatalog catalog, DeterministicRng rng, IBattleEventSink events = null)
        {
            _context = new BattleContext(this, catalog, rng, events);
        }

        public BattleState State { get; private set; } = BattleState.NotStarted;

        public BattleOutcome Outcome { get; private set; } = BattleOutcome.Undecided;

        public float Time { get; private set; }

        public int TickCount { get; private set; }

        public IReadOnlyList<Combatant> All => _all;

        public IReadOnlyList<Combatant> Players => _players;

        public IReadOnlyList<Combatant> Enemies => _enemies;

        public float DamageDealtByPlayers { get; private set; }

        public float DamageTakenByPlayers { get; private set; }

        public int PlayerKills { get; private set; }

        public IContentCatalog Catalog => _context.Catalog;

        /// <summary>The hero, i.e. the first non-summon player combatant.</summary>
        public Combatant Hero
        {
            get
            {
                for (int i = 0; i < _players.Count; i++)
                {
                    if (!_players[i].IsSummon)
                    {
                        return _players[i];
                    }
                }

                return null;
            }
        }

        // ---- Setup ----

        public int NextCombatantId()
        {
            return _nextCombatantId++;
        }

        public void Add(Combatant combatant)
        {
            if (combatant == null)
            {
                return;
            }

            _all.Add(combatant);
            (combatant.Team == Team.Player ? _players : _enemies).Add(combatant);

            if (combatant.Id >= _nextCombatantId)
            {
                _nextCombatantId = combatant.Id + 1;
            }
        }

        public Combatant Find(int id)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                if (_all[i].Id == id)
                {
                    return _all[i];
                }
            }

            return null;
        }

        public void Start()
        {
            if (State != BattleState.NotStarted)
            {
                return;
            }

            State = BattleState.Running;
            Time = 0f;
            TickCount = 0;

            for (int i = 0; i < _all.Count; i++)
            {
                _all[i].PrepareForBattle();
            }

            _context.Emit(new BattleEvent(BattleEventType.BattleStart, -1, -1));

            int count = _all.Count;
            for (int i = 0; i < count; i++)
            {
                if (_all[i].IsAlive)
                {
                    FireTriggers(_all[i], TriggerKind.OnBattleStart, null);
                }
            }

            EvaluateEnd();
        }

        // ---- Driving ----

        /// <summary>
        /// Advances by real elapsed time, draining an accumulator into whole ticks.
        /// A long stall (app backgrounded) is capped rather than replayed, so resuming
        /// never freezes the frame catching up.
        /// </summary>
        public void Advance(float deltaTime)
        {
            if (State != BattleState.Running || deltaTime <= 0f)
            {
                return;
            }

            _accumulator += deltaTime;

            const int maxStepsPerFrame = 240;
            int steps = 0;

            while (_accumulator >= CombatTuning.TickDelta && State == BattleState.Running && steps < maxStepsPerFrame)
            {
                _accumulator -= CombatTuning.TickDelta;
                Tick();
                steps++;
            }

            if (steps >= maxStepsPerFrame)
            {
                _accumulator = 0f;
            }
        }

        /// <summary>
        /// Runs the battle to its conclusion as fast as the CPU allows.
        /// This is what offline rewards, endless-floor probing and the test suite use.
        /// </summary>
        public BattleResult RunToCompletion(int maxTicks = 4000)
        {
            if (State == BattleState.NotStarted)
            {
                Start();
            }

            int ticks = 0;
            while (State == BattleState.Running && ticks < maxTicks)
            {
                Tick();
                ticks++;
            }

            if (State == BattleState.Running)
            {
                Finish(BattleOutcome.Timeout);
            }

            return BuildResult();
        }

        /// <summary>One fixed simulation step.</summary>
        public void Tick()
        {
            if (State != BattleState.Running)
            {
                return;
            }

            float dt = CombatTuning.TickDelta;
            Time += dt;
            TickCount++;

            UpdateLifetimesAndShields(dt);
            UpdateStatuses(dt);
            UpdateTimers(dt);
            UpdateAutoTriggers(dt);

            if (State != BattleState.Running)
            {
                return;
            }

            ActionPhase();
            EvaluateEnd();
        }

        // ---- Tick phases ----

        private void UpdateLifetimesAndShields(float dt)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                Combatant combatant = _all[i];
                if (!combatant.IsAlive)
                {
                    continue;
                }

                combatant.UpdateShield(Time);

                if (combatant.Lifetime > 0f)
                {
                    combatant.Lifetime -= dt;
                    if (combatant.Lifetime <= 0f)
                    {
                        combatant.Kill();
                        _context.Emit(new BattleEvent(BattleEventType.Death, -1, combatant.Id, 0f, false, DamageType.Physical, "Expired"));
                    }
                }
            }
        }

        private void UpdateStatuses(float dt)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                Combatant combatant = _all[i];
                if (!combatant.IsAlive)
                {
                    continue;
                }

                _tickingStatuses.Clear();
                _expiredStatuses.Clear();
                combatant.AdvanceStatuses(dt, _tickingStatuses, _expiredStatuses);

                for (int t = 0; t < _tickingStatuses.Count; t++)
                {
                    ResolveStatusTick(_tickingStatuses[t]);
                    if (!combatant.IsAlive)
                    {
                        break;
                    }
                }

                for (int e = 0; e < _expiredStatuses.Count; e++)
                {
                    StatusRuntime status = _expiredStatuses[e];
                    combatant.RemoveStatus(status);
                    _context.Emit(new BattleEvent(
                        BattleEventType.StatusExpired,
                        status.Source?.Id ?? -1,
                        combatant.Id,
                        0f,
                        false,
                        DamageType.Physical,
                        status.Definition.DisplayName));
                }

                if (_expiredStatuses.Count > 0)
                {
                    // A lapsed max-health buff must not leave the combatant above its new ceiling.
                    combatant.ClampHealthToMax();
                }

                float regen = combatant.Stats.Get(StatType.HealthRegen);
                if (regen > 0f && combatant.IsAlive)
                {
                    combatant.Heal(regen * dt);
                }
            }
        }

        private void ResolveStatusTick(StatusRuntime status)
        {
            StatusDefinition definition = status.Definition;
            if (definition.TickEffects == null || definition.TickEffects.Length == 0)
            {
                return;
            }

            // Stack scaling rides on the snapshotted attack value, so a 5-stack bleed lands as
            // one 5x number rather than five separate floaters fighting for screen space.
            float attack = status.SnapshotAttack;
            if (definition.TickScalesWithStacks)
            {
                attack *= status.Stacks;
            }

            Combatant source = status.Source ?? status.Owner;

            EffectResolver.ResolveAll(
                _context,
                source,
                status.Owner,
                definition.TickEffects,
                DamageTag.DamageOverTime,
                attack,
                definition.DisplayName);
        }

        private void UpdateTimers(float dt)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                Combatant combatant = _all[i];
                if (!combatant.IsAlive)
                {
                    continue;
                }

                var abilities = combatant.Abilities;
                for (int a = 0; a < abilities.Count; a++)
                {
                    abilities[a].Advance(dt);
                }

                var triggers = combatant.Triggers;
                for (int t = 0; t < triggers.Count; t++)
                {
                    triggers[t].Advance(dt);
                }

                if (combatant.ActionLock > 0f)
                {
                    combatant.ActionLock -= dt;
                }

                float cap = combatant.AttackInterval * CombatTuning.MaxBankedAttackCharge;
                combatant.AttackCharge = GameMath.Min(combatant.AttackCharge + dt, cap);
            }
        }

        private void UpdateAutoTriggers(float dt)
        {
            int count = _all.Count;
            for (int i = 0; i < count; i++)
            {
                Combatant combatant = _all[i];
                if (!combatant.IsAlive)
                {
                    continue;
                }

                var triggers = combatant.Triggers;
                for (int t = 0; t < triggers.Count; t++)
                {
                    TriggerRuntime trigger = triggers[t];

                    if (trigger.Spec.Trigger == TriggerKind.Periodic)
                    {
                        if (trigger.AdvancePeriodic(dt))
                        {
                            TryFire(combatant, trigger, null);
                        }
                    }
                    else if (trigger.Spec.Trigger == TriggerKind.OnHealthBelow)
                    {
                        if (combatant.HealthFraction < trigger.Spec.HealthThreshold)
                        {
                            TryFire(combatant, trigger, null);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Fires health-threshold triggers on one combatant. Called from the damage path for an
        /// immediate reaction; the per-tick sweep still covers drops with no attacker, such as a
        /// bleed tick or a lapsed max-health buff.
        /// </summary>
        private void FireHealthThresholdTriggers(Combatant combatant)
        {
            if (combatant == null || !combatant.IsAlive)
            {
                return;
            }

            var triggers = combatant.Triggers;
            for (int i = 0; i < triggers.Count; i++)
            {
                TriggerRuntime trigger = triggers[i];
                if (trigger.Spec.Trigger != TriggerKind.OnHealthBelow)
                {
                    continue;
                }

                if (combatant.HealthFraction < trigger.Spec.HealthThreshold)
                {
                    TryFire(combatant, trigger, null);
                }
            }
        }

        private void ActionPhase()
        {
            // Snapshot the count: anything summoned this step acts from the next step onward,
            // which keeps the order of actions independent of when a summon happened to land.
            int count = _all.Count;
            for (int i = 0; i < count && State == BattleState.Running; i++)
            {
                Combatant combatant = _all[i];
                if (combatant.IsAlive)
                {
                    TryAct(combatant);
                }
            }
        }

        private void TryAct(Combatant combatant)
        {
            if (combatant.IsStunned)
            {
                return;
            }

            if (!combatant.IsSilenced)
            {
                var abilities = combatant.Abilities;
                for (int i = 0; i < abilities.Count; i++)
                {
                    AbilityRuntime ability = abilities[i];
                    if (!ability.IsReady)
                    {
                        continue;
                    }

                    Combatant target = SelectSingleTarget(combatant, ability.Definition.Targeting);
                    if (ability.Definition.RequiresEnemyTarget && target == null)
                    {
                        continue;
                    }

                    CastAbility(combatant, ability, target);
                    return;
                }
            }

            if (combatant.ActionLock > 0f)
            {
                return;
            }

            float interval = combatant.AttackInterval;
            if (combatant.AttackCharge < interval)
            {
                return;
            }

            Combatant victim = SelectSingleTarget(combatant, EffectTarget.LowestHealthEnemy);
            if (victim == null)
            {
                return;
            }

            combatant.AttackCharge -= interval;
            BasicAttack(combatant, victim);
        }

        private void CastAbility(Combatant caster, AbilityRuntime ability, Combatant target)
        {
            AbilityDefinition definition = ability.Definition;

            ability.PutOnCooldown(caster.Stats.Get(StatType.CooldownReduction));
            caster.ActionLock = definition.CastRecovery;

            _context.Emit(new BattleEvent(
                BattleEventType.AbilityCast,
                caster.Id,
                target?.Id ?? -1,
                0f,
                false,
                DamageType.Physical,
                definition.DisplayName));

            FireTriggers(caster, TriggerKind.OnAbilityCast, target);
            EffectResolver.ResolveAll(
                _context,
                caster,
                target,
                definition.Effects,
                DamageTag.None,
                -1f,
                definition.DisplayName);
        }

        private void BasicAttack(Combatant attacker, Combatant target)
        {
            float amount = attacker.Stats.Get(StatType.Attack) * attacker.BasicAttackScaling;

            _context.Emit(new BattleEvent(
                BattleEventType.BasicAttack,
                attacker.Id,
                target.Id,
                0f,
                false,
                attacker.BasicAttackDamageType,
                null,
                DamageTag.BasicAttack));

            var packet = new DamagePacket(
                attacker,
                target,
                amount,
                attacker.BasicAttackDamageType,
                DamageTag.BasicAttack,
                true,
                "Attack");

            ApplyDamage(in packet);
        }

        // ---- Applying outcomes ----

        /// <summary>
        /// Resolves and applies one hit, including shields, lifesteal, death and every
        /// trigger the hit can set off. The single entry point for dealing damage.
        /// </summary>
        public DamageResult ApplyDamage(in DamagePacket packet)
        {
            Combatant target = packet.Target;
            Combatant source = packet.Source;

            if (target == null || !target.IsAlive)
            {
                return DamageResult.None;
            }

            DamageResult result = DamageCalculator.Compute(_context, in packet);

            if (result.Dodged)
            {
                _context.Emit(new BattleEvent(
                    BattleEventType.Dodge,
                    source?.Id ?? -1,
                    target.Id,
                    0f,
                    false,
                    packet.DamageType,
                    packet.Label,
                    packet.Tags));

                FireTriggers(target, TriggerKind.OnDodge, source);
                return result;
            }

            if (result.Amount <= 0f)
            {
                return result;
            }

            float absorbed = target.TakeDamage(result.Amount, out float healthLost);
            bool killed = !target.IsAlive;
            result = result.WithApplication(absorbed, healthLost, killed);

            if (target.Team == Team.Enemy)
            {
                DamageDealtByPlayers += result.Amount;
            }
            else
            {
                DamageTakenByPlayers += result.Amount;
            }

            _context.Emit(new BattleEvent(
                BattleEventType.Damage,
                source?.Id ?? -1,
                target.Id,
                result.Amount,
                result.Crit,
                packet.DamageType,
                packet.Label,
                packet.Tags));

            if (source != null && healthLost > 0f)
            {
                float lifesteal = source.Stats.Get(StatType.Lifesteal);
                if (lifesteal > 0f)
                {
                    ApplyHeal(source, source, healthLost * lifesteal);
                }
            }

            if (source != null)
            {
                FireTriggers(source, TriggerKind.OnAnyHit, target);

                if ((packet.Tags & DamageTag.BasicAttack) != 0)
                {
                    FireTriggers(source, TriggerKind.OnBasicAttackHit, target);
                }

                if (result.Crit)
                {
                    FireTriggers(source, TriggerKind.OnCrit, target);
                }
            }

            if (killed)
            {
                _context.Emit(new BattleEvent(
                    BattleEventType.Death,
                    source?.Id ?? -1,
                    target.Id));

                if (source != null && source.Team == Team.Player && target.Team == Team.Enemy)
                {
                    PlayerKills++;
                }

                if (source != null)
                {
                    FireTriggers(source, TriggerKind.OnKill, target);
                }
            }
            else
            {
                FireTriggers(target, TriggerKind.OnTakeDamage, source);

                // Evaluated here as well as once per tick so that "below 35% health" reacts to
                // the hit that crossed the line, not to the following step. A boss that enrages
                // 50ms late reads as unresponsive at exactly the moment the player is watching.
                FireHealthThresholdTriggers(target);
            }

            return result;
        }

        public float ApplyHeal(Combatant source, Combatant target, float amount)
        {
            if (target == null || amount <= 0f)
            {
                return 0f;
            }

            float healed = target.Heal(amount);
            if (healed <= 0f)
            {
                return 0f;
            }

            _context.Emit(new BattleEvent(
                BattleEventType.Heal,
                source?.Id ?? -1,
                target.Id,
                healed));

            return healed;
        }

        public void ApplyStatusEffect(
            Combatant source,
            Combatant target,
            StatusDefinition definition,
            int stacks,
            float durationOverride,
            float attackOverride = -1f)
        {
            if (target == null || definition == null || !target.IsAlive)
            {
                return;
            }

            float snapshotAttack = attackOverride >= 0f
                ? attackOverride
                : source?.Stats.Get(StatType.Attack) ?? 0f;

            StatusRuntime runtime = target.ApplyStatus(
                definition,
                stacks,
                source,
                snapshotAttack,
                durationOverride,
                out bool wasNew);

            if (runtime == null)
            {
                return;
            }

            target.ClampHealthToMax();

            _context.Emit(new BattleEvent(
                wasNew ? BattleEventType.StatusApplied : BattleEventType.StatusStacked,
                source?.Id ?? -1,
                target.Id,
                runtime.Stacks,
                false,
                DamageType.Physical,
                definition.DisplayName));
        }

        public void SpawnSummon(Combatant owner, EffectSpec spec)
        {
            if (owner == null || !owner.IsAlive || string.IsNullOrEmpty(spec.SummonEnemyId))
            {
                return;
            }

            EnemyDefinition definition = _context.Catalog.GetEnemy(spec.SummonEnemyId);
            if (definition == null)
            {
                return;
            }

            int count = spec.SummonCount < 1 ? 1 : spec.SummonCount;
            for (int i = 0; i < count; i++)
            {
                Combatant summon = CombatantFactory.CreateSummon(
                    NextCombatantId(),
                    definition,
                    owner,
                    spec.SummonStatScale,
                    spec.SummonLifetime,
                    _context.Catalog);

                Add(summon);

                _context.Emit(new BattleEvent(
                    BattleEventType.Summon,
                    owner.Id,
                    summon.Id,
                    0f,
                    false,
                    DamageType.Physical,
                    summon.DisplayName));
            }
        }

        // ---- Triggers ----

        /// <summary>
        /// Fires every trigger on <paramref name="owner"/> matching <paramref name="kind"/>.
        /// </summary>
        /// <remarks>
        /// Depth-limited: a trigger's effects can deal damage, which can fire more triggers.
        /// Content that loops (on-hit deals damage which is a hit) would otherwise recurse
        /// until the stack gives out. Three levels is more than any real card needs.
        /// </remarks>
        public void FireTriggers(Combatant owner, TriggerKind kind, Combatant triggerTarget)
        {
            if (owner == null || !owner.IsAlive)
            {
                return;
            }

            if (_context.TriggerDepth >= CombatTuning.MaxTriggerDepth)
            {
                return;
            }

            var triggers = owner.Triggers;
            for (int i = 0; i < triggers.Count; i++)
            {
                TriggerRuntime trigger = triggers[i];
                if (trigger.Spec.Trigger != kind)
                {
                    continue;
                }

                TryFire(owner, trigger, triggerTarget);
            }
        }

        private void TryFire(Combatant owner, TriggerRuntime trigger, Combatant triggerTarget)
        {
            TriggeredEffectSpec spec = trigger.Spec;

            if (!trigger.PassesCooldownGates())
            {
                return;
            }

            if (!string.IsNullOrEmpty(spec.RequiresTargetStatusId))
            {
                if (triggerTarget == null || !triggerTarget.HasStatus(spec.RequiresTargetStatusId))
                {
                    return;
                }
            }

            if (spec.Chance < 1f && !_context.Rng.Chance(spec.Chance))
            {
                return;
            }

            if (!trigger.PassesCounterGate())
            {
                return;
            }

            trigger.MarkFired();

            _context.TriggerDepth++;
            try
            {
                EffectResolver.ResolveAll(
                    _context,
                    owner,
                    triggerTarget,
                    spec.Effects,
                    DamageTag.Triggered,
                    -1f,
                    spec.Label);
            }
            finally
            {
                _context.TriggerDepth--;
            }
        }

        // ---- Targeting ----

        public Combatant SelectSingleTarget(Combatant source, EffectTarget mode)
        {
            switch (mode)
            {
                case EffectTarget.Self:
                    return source;

                case EffectTarget.HighestHealthEnemy:
                    return PickByHealth(OpposingTeamOf(source), highest: true);

                case EffectTarget.RandomEnemy:
                    return PickRandomAlive(OpposingTeamOf(source));

                case EffectTarget.AllAllies:
                    return PickByHealth(AlliedTeamOf(source), highest: false);

                default:
                    return PickByHealth(OpposingTeamOf(source), highest: false);
            }
        }

        public void CollectTargets(
            Combatant source,
            EffectTarget mode,
            Combatant defaultTarget,
            List<Combatant> buffer)
        {
            switch (mode)
            {
                case EffectTarget.Default:
                {
                    if (defaultTarget != null && defaultTarget.IsAlive)
                    {
                        buffer.Add(defaultTarget);
                        return;
                    }

                    Combatant fallback = PickByHealth(OpposingTeamOf(source), highest: false);
                    if (fallback != null)
                    {
                        buffer.Add(fallback);
                    }

                    return;
                }

                case EffectTarget.AllEnemies:
                    AddAllAlive(OpposingTeamOf(source), buffer);
                    return;

                case EffectTarget.AllAllies:
                    AddAllAlive(AlliedTeamOf(source), buffer);
                    return;

                default:
                {
                    Combatant single = SelectSingleTarget(source, mode);
                    if (single != null && single.IsAlive)
                    {
                        buffer.Add(single);
                    }

                    return;
                }
            }
        }

        private List<Combatant> OpposingTeamOf(Combatant source)
        {
            return source.Team == Team.Player ? _enemies : _players;
        }

        private List<Combatant> AlliedTeamOf(Combatant source)
        {
            return source.Team == Team.Player ? _players : _enemies;
        }

        private static void AddAllAlive(List<Combatant> team, List<Combatant> buffer)
        {
            for (int i = 0; i < team.Count; i++)
            {
                if (team[i].IsAlive)
                {
                    buffer.Add(team[i]);
                }
            }
        }

        private static Combatant PickByHealth(List<Combatant> team, bool highest)
        {
            Combatant best = null;
            float bestValue = highest ? float.MinValue : float.MaxValue;

            for (int i = 0; i < team.Count; i++)
            {
                Combatant candidate = team[i];
                if (!candidate.IsAlive)
                {
                    continue;
                }

                float health = candidate.Health;
                if (best == null || (highest ? health > bestValue : health < bestValue))
                {
                    best = candidate;
                    bestValue = health;
                }
            }

            return best;
        }

        private Combatant PickRandomAlive(List<Combatant> team)
        {
            int aliveCount = 0;
            for (int i = 0; i < team.Count; i++)
            {
                if (team[i].IsAlive)
                {
                    aliveCount++;
                }
            }

            if (aliveCount == 0)
            {
                return null;
            }

            int index = _context.Rng.NextInt(aliveCount);
            for (int i = 0; i < team.Count; i++)
            {
                if (!team[i].IsAlive)
                {
                    continue;
                }

                if (index == 0)
                {
                    return team[i];
                }

                index--;
            }

            return null;
        }

        // ---- Ending ----

        private void EvaluateEnd()
        {
            if (State != BattleState.Running)
            {
                return;
            }

            if (!AnyAlive(_enemies, includeSummons: true))
            {
                Finish(BattleOutcome.Victory);
                return;
            }

            if (!AnyAlive(_players, includeSummons: false))
            {
                Finish(BattleOutcome.Defeat);
                return;
            }

            if (Time >= CombatTuning.MaxBattleDuration)
            {
                Finish(BattleOutcome.Timeout);
            }
        }

        private static bool AnyAlive(List<Combatant> team, bool includeSummons)
        {
            for (int i = 0; i < team.Count; i++)
            {
                Combatant combatant = team[i];
                if (!combatant.IsAlive)
                {
                    continue;
                }

                if (!includeSummons && combatant.IsSummon)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private void Finish(BattleOutcome outcome)
        {
            State = BattleState.Finished;
            Outcome = outcome;

            _context.Emit(new BattleEvent(
                BattleEventType.BattleEnd,
                -1,
                -1,
                0f,
                false,
                DamageType.Physical,
                outcome.ToString()));
        }

        public BattleResult BuildResult()
        {
            Combatant hero = Hero;
            return new BattleResult(
                Outcome,
                Time,
                TickCount,
                DamageDealtByPlayers,
                DamageTakenByPlayers,
                hero?.Health ?? 0f,
                hero?.MaxHealth ?? 0f,
                PlayerKills);
        }
    }
}
