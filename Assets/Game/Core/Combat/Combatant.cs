using System.Collections.Generic;
using Riftborn.Core.Content;
using Riftborn.Core.Foundation;
using Riftborn.Core.Stats;

namespace Riftborn.Core.Combat
{
    /// <summary>
    /// A participant in a battle: hero, enemy or summon.
    /// </summary>
    /// <remarks>
    /// Deliberately one class rather than a Hero/Enemy hierarchy. Everything that differs
    /// between them is data (stats, abilities, triggers, rank), and a shared type means every
    /// mechanic — bleed, shields, summons, lifesteal — works uniformly in both directions.
    /// A boss that lifesteals needs no new code.
    /// </remarks>
    public sealed class Combatant
    {
        private readonly List<AbilityRuntime> _abilities = new List<AbilityRuntime>(2);
        private readonly List<StatusRuntime> _statuses = new List<StatusRuntime>(4);
        private readonly List<TriggerRuntime> _triggers = new List<TriggerRuntime>(4);
        private readonly List<ConditionalAmpSpec> _conditionalAmps = new List<ConditionalAmpSpec>(4);

        public Combatant(int id, string definitionId, string displayName, Team team, CombatantRank rank)
        {
            Id = id;
            DefinitionId = definitionId;
            DisplayName = displayName;
            Team = team;
            Rank = rank;
            Stats = new StatSheet();
            IsAlive = true;
            Lifetime = -1f;
            OwnerId = -1;
        }

        public int Id { get; }

        public string DefinitionId { get; }

        public string DisplayName { get; }

        public Team Team { get; }

        public CombatantRank Rank { get; }

        public StatSheet Stats { get; }

        public float Health { get; private set; }

        public float Shield { get; private set; }

        /// <summary>Battle time at which the shield lapses. Negative means it never does.</summary>
        public float ShieldExpiresAt { get; private set; } = -1f;

        public bool IsAlive { get; private set; }

        /// <summary>Seconds a summon has left. Negative means permanent.</summary>
        public float Lifetime { get; set; }

        /// <summary>Id of the summoner, or -1.</summary>
        public int OwnerId { get; set; }

        public float BasicAttackScaling { get; set; } = 1f;

        public DamageType BasicAttackDamageType { get; set; } = DamageType.Physical;

        /// <summary>Accumulated seconds toward the next basic attack.</summary>
        public float AttackCharge { get; set; }

        /// <summary>Seconds of post-cast recovery during which basic attacks are suppressed.</summary>
        public float ActionLock { get; set; }

        public string ColorHex { get; set; } = "#FFFFFF";

        public IReadOnlyList<AbilityRuntime> Abilities => _abilities;

        public IReadOnlyList<StatusRuntime> Statuses => _statuses;

        public IReadOnlyList<TriggerRuntime> Triggers => _triggers;

        public IReadOnlyList<ConditionalAmpSpec> ConditionalAmps => _conditionalAmps;

        public float MaxHealth => Stats.Get(StatType.MaxHealth);

        public float HealthFraction
        {
            get
            {
                float max = MaxHealth;
                return max <= 0f ? 0f : GameMath.Clamp01(Health / max);
            }
        }

        public bool IsSummon => Rank == CombatantRank.Summon;

        /// <summary>Seconds between basic attacks, derived from Attack Speed.</summary>
        public float AttackInterval
        {
            get
            {
                float speed = Stats.Get(StatType.AttackSpeed);
                return speed <= 0.01f ? 100f : 1f / speed;
            }
        }

        public bool IsStunned
        {
            get
            {
                for (int i = 0; i < _statuses.Count; i++)
                {
                    if (_statuses[i].Definition.PreventsAction)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool IsSilenced
        {
            get
            {
                for (int i = 0; i < _statuses.Count; i++)
                {
                    if (_statuses[i].Definition.PreventsAbilities)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        // ---- Setup ----

        public void AddAbility(AbilityDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            for (int i = 0; i < _abilities.Count; i++)
            {
                if (_abilities[i].Definition.Id == definition.Id)
                {
                    return;
                }
            }

            _abilities.Add(new AbilityRuntime(definition));
        }

        public void AddTrigger(TriggeredEffectSpec spec, object source)
        {
            if (spec == null)
            {
                return;
            }

            _triggers.Add(new TriggerRuntime(spec, source));
        }

        public void AddTriggers(TriggeredEffectSpec[] specs, object source)
        {
            if (specs == null)
            {
                return;
            }

            for (int i = 0; i < specs.Length; i++)
            {
                AddTrigger(specs[i], source);
            }
        }

        public void AddConditionalAmp(ConditionalAmpSpec spec)
        {
            if (spec != null)
            {
                _conditionalAmps.Add(spec);
            }
        }

        public void AddConditionalAmps(ConditionalAmpSpec[] specs)
        {
            if (specs == null)
            {
                return;
            }

            for (int i = 0; i < specs.Length; i++)
            {
                AddConditionalAmp(specs[i]);
            }
        }

        /// <summary>Fills health to maximum. Called once stats are final.</summary>
        public void RestoreToFull()
        {
            Health = MaxHealth;
            IsAlive = Health > 0f;
        }

        /// <summary>Sets health directly, clamped. Used to carry damage between encounters.</summary>
        public void SetHealth(float value)
        {
            Health = GameMath.Clamp(value, 0f, MaxHealth);
            IsAlive = Health > 0f;
        }

        /// <summary>Resets per-battle state so the same combatant object can fight again.</summary>
        public void PrepareForBattle()
        {
            for (int i = 0; i < _statuses.Count; i++)
            {
                StatusRuntime status = _statuses[i];
                if ((status.Definition.Flags & StatusFlags.PersistsBetweenEncounters) == 0)
                {
                    status.RemoveModifiers(Stats);
                }
            }

            _statuses.RemoveAll(status =>
                (status.Definition.Flags & StatusFlags.PersistsBetweenEncounters) == 0);

            for (int i = 0; i < _abilities.Count; i++)
            {
                _abilities[i].ResetToInitial();
            }

            for (int i = 0; i < _triggers.Count; i++)
            {
                _triggers[i].ResetForBattle();
            }

            Shield = 0f;
            ShieldExpiresAt = -1f;
            AttackCharge = 0f;
            ActionLock = 0f;
            IsAlive = Health > 0f;
        }

        // ---- Health ----

        /// <summary>
        /// Removes health after shields. Returns how much was absorbed by the shield.
        /// </summary>
        public float TakeDamage(float amount, out float healthLost)
        {
            healthLost = 0f;
            if (amount <= 0f || !IsAlive)
            {
                return 0f;
            }

            float absorbed = 0f;
            if (Shield > 0f)
            {
                absorbed = GameMath.Min(Shield, amount);
                Shield -= absorbed;
                amount -= absorbed;

                if (Shield <= 0f)
                {
                    Shield = 0f;
                    ShieldExpiresAt = -1f;
                }
            }

            if (amount > 0f)
            {
                healthLost = GameMath.Min(Health, amount);
                Health -= healthLost;
                if (Health <= 0f)
                {
                    Health = 0f;
                    IsAlive = false;
                }
            }

            return absorbed;
        }

        /// <summary>Restores health. Returns the amount actually healed (zero when already full or dead).</summary>
        public float Heal(float amount)
        {
            if (amount <= 0f || !IsAlive)
            {
                return 0f;
            }

            float max = MaxHealth;
            float healed = GameMath.Min(amount, max - Health);
            if (healed <= 0f)
            {
                return 0f;
            }

            Health += healed;
            return healed;
        }

        public void GrantShield(float amount, float duration, float currentTime)
        {
            if (amount <= 0f || !IsAlive)
            {
                return;
            }

            Shield += amount;
            ShieldExpiresAt = duration > 0f ? currentTime + duration : -1f;
        }

        public void UpdateShield(float currentTime)
        {
            if (Shield > 0f && ShieldExpiresAt >= 0f && currentTime >= ShieldExpiresAt)
            {
                Shield = 0f;
                ShieldExpiresAt = -1f;
            }
        }

        public void Kill()
        {
            Health = 0f;
            IsAlive = false;
        }

        // ---- Statuses ----

        public StatusRuntime FindStatus(string statusId)
        {
            if (string.IsNullOrEmpty(statusId))
            {
                return null;
            }

            for (int i = 0; i < _statuses.Count; i++)
            {
                if (string.Equals(_statuses[i].Definition.Id, statusId, System.StringComparison.Ordinal))
                {
                    return _statuses[i];
                }
            }

            return null;
        }

        public bool HasStatus(string statusId)
        {
            return FindStatus(statusId) != null;
        }

        public int StatusStacks(string statusId)
        {
            StatusRuntime status = FindStatus(statusId);
            return status?.Stacks ?? 0;
        }

        /// <summary>
        /// Applies or refreshes a status. Returns the live instance, or null if it was rejected.
        /// </summary>
        public StatusRuntime ApplyStatus(
            StatusDefinition definition,
            int stacks,
            Combatant source,
            float snapshotAttack,
            float durationOverride,
            out bool wasNew)
        {
            wasNew = false;
            if (definition == null || !IsAlive)
            {
                return null;
            }

            if (definition.StackMode != StatusStackMode.Independent)
            {
                StatusRuntime existing = FindStatus(definition.Id);
                if (existing != null)
                {
                    existing.Apply(stacks, snapshotAttack, source, durationOverride);
                    existing.RefreshModifiers(Stats);
                    return existing;
                }
            }

            var runtime = new StatusRuntime(definition, this, source, snapshotAttack);
            runtime.Apply(stacks, snapshotAttack, source, durationOverride);
            _statuses.Add(runtime);
            runtime.RefreshModifiers(Stats);
            wasNew = true;
            return runtime;
        }

        public void RemoveStatus(StatusRuntime status)
        {
            if (status == null)
            {
                return;
            }

            status.RemoveModifiers(Stats);
            _statuses.Remove(status);
        }

        /// <summary>Removes all debuffs. Health is re-clamped in case a max-health debuff lapsed.</summary>
        public int CleanseDebuffs()
        {
            int removed = 0;
            for (int i = _statuses.Count - 1; i >= 0; i--)
            {
                if (_statuses[i].Definition.IsDebuff)
                {
                    _statuses[i].RemoveModifiers(Stats);
                    _statuses.RemoveAt(i);
                    removed++;
                }
            }

            if (removed > 0)
            {
                ClampHealthToMax();
            }

            return removed;
        }

        /// <summary>
        /// Ages statuses by one step and collects the ones that should tick or expire.
        /// The caller resolves them, because resolving can kill combatants and must not
        /// happen while this list is being mutated.
        /// </summary>
        public void AdvanceStatuses(float deltaTime, List<StatusRuntime> ticking, List<StatusRuntime> expired)
        {
            for (int i = 0; i < _statuses.Count; i++)
            {
                StatusRuntime status = _statuses[i];
                if (status.Advance(deltaTime))
                {
                    ticking.Add(status);
                }

                if (status.IsExpired)
                {
                    expired.Add(status);
                }
            }
        }

        /// <summary>Keeps health valid after a max-health modifier comes or goes.</summary>
        public void ClampHealthToMax()
        {
            float max = MaxHealth;
            if (Health > max)
            {
                Health = max;
            }
        }

        public AbilityRuntime FindAbility(string abilityId)
        {
            for (int i = 0; i < _abilities.Count; i++)
            {
                if (string.Equals(_abilities[i].Definition.Id, abilityId, System.StringComparison.Ordinal))
                {
                    return _abilities[i];
                }
            }

            return null;
        }

        public void ResetAllCooldowns()
        {
            for (int i = 0; i < _abilities.Count; i++)
            {
                _abilities[i].Reset();
            }
        }
    }
}
