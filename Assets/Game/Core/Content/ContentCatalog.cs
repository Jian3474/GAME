using System;
using System.Collections.Generic;

namespace Riftborn.Core.Content
{
    /// <summary>
    /// Dictionary-backed <see cref="IContentCatalog"/>. Populated by whichever source is in play.
    /// </summary>
    public sealed class ContentCatalog : IContentCatalog
    {
        private readonly Dictionary<string, HeroDefinition> _heroes = new Dictionary<string, HeroDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, EnemyDefinition> _enemies = new Dictionary<string, EnemyDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, AbilityDefinition> _abilities = new Dictionary<string, AbilityDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, StatusDefinition> _statuses = new Dictionary<string, StatusDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, RunSkillDefinition> _runSkills = new Dictionary<string, RunSkillDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, EquipmentDefinition> _equipment = new Dictionary<string, EquipmentDefinition>(StringComparer.Ordinal);

        private readonly List<HeroDefinition> _heroList = new List<HeroDefinition>();
        private readonly List<EnemyDefinition> _enemyList = new List<EnemyDefinition>();
        private readonly List<RunSkillDefinition> _runSkillList = new List<RunSkillDefinition>();
        private readonly List<SynergyDefinition> _synergyList = new List<SynergyDefinition>();
        private readonly List<EquipmentDefinition> _equipmentList = new List<EquipmentDefinition>();

        public IReadOnlyList<HeroDefinition> Heroes => _heroList;

        public IReadOnlyList<EnemyDefinition> Enemies => _enemyList;

        public IReadOnlyList<RunSkillDefinition> RunSkills => _runSkillList;

        public IReadOnlyList<SynergyDefinition> Synergies => _synergyList;

        public IReadOnlyList<EquipmentDefinition> Equipment => _equipmentList;

        public void Add(HeroDefinition definition)
        {
            Register(_heroes, _heroList, definition?.Id, definition, "hero");
        }

        public void Add(EnemyDefinition definition)
        {
            Register(_enemies, _enemyList, definition?.Id, definition, "enemy");
        }

        public void Add(RunSkillDefinition definition)
        {
            Register(_runSkills, _runSkillList, definition?.Id, definition, "run skill");
        }

        public void Add(EquipmentDefinition definition)
        {
            Register(_equipment, _equipmentList, definition?.Id, definition, "equipment");
        }

        public void Add(AbilityDefinition definition)
        {
            RequireId(definition?.Id, "ability");
            _abilities[definition.Id] = definition;
        }

        public void Add(StatusDefinition definition)
        {
            RequireId(definition?.Id, "status");
            _statuses[definition.Id] = definition;
        }

        public void Add(SynergyDefinition definition)
        {
            RequireId(definition?.Id, "synergy");
            for (int i = 0; i < _synergyList.Count; i++)
            {
                if (string.Equals(_synergyList[i].Id, definition.Id, StringComparison.Ordinal))
                {
                    _synergyList[i] = definition;
                    return;
                }
            }

            _synergyList.Add(definition);
        }

        public HeroDefinition GetHero(string id)
        {
            return Lookup(_heroes, id, "hero");
        }

        public EnemyDefinition GetEnemy(string id)
        {
            return Lookup(_enemies, id, "enemy");
        }

        public AbilityDefinition GetAbility(string id)
        {
            return Lookup(_abilities, id, "ability");
        }

        public StatusDefinition GetStatus(string id)
        {
            return Lookup(_statuses, id, "status");
        }

        public RunSkillDefinition GetRunSkill(string id)
        {
            return Lookup(_runSkills, id, "run skill");
        }

        public EquipmentDefinition GetEquipment(string id)
        {
            return Lookup(_equipment, id, "equipment");
        }

        public bool TryGetStatus(string id, out StatusDefinition definition)
        {
            if (string.IsNullOrEmpty(id))
            {
                definition = null;
                return false;
            }

            return _statuses.TryGetValue(id, out definition);
        }

        public bool TryGetAbility(string id, out AbilityDefinition definition)
        {
            if (string.IsNullOrEmpty(id))
            {
                definition = null;
                return false;
            }

            return _abilities.TryGetValue(id, out definition);
        }

        /// <summary>
        /// Verifies that every id referenced by content actually resolves.
        /// Called by the editor content tool and by tests: a typo in an ability id should fail
        /// at author time, not as a silent no-op three encounters into a run.
        /// </summary>
        public List<string> Validate()
        {
            var problems = new List<string>();

            foreach (HeroDefinition hero in _heroList)
            {
                CheckAbilities(hero.AbilityIds, "hero '" + hero.Id + "'", problems);
                CheckTriggers(hero.Passives, "hero '" + hero.Id + "'", problems);
                CheckAmps(hero.ConditionalAmps, "hero '" + hero.Id + "'", problems);
            }

            foreach (EnemyDefinition enemy in _enemyList)
            {
                CheckAbilities(enemy.AbilityIds, "enemy '" + enemy.Id + "'", problems);
                CheckTriggers(enemy.Triggers, "enemy '" + enemy.Id + "'", problems);
                CheckAmps(enemy.ConditionalAmps, "enemy '" + enemy.Id + "'", problems);
            }

            foreach (RunSkillDefinition skill in _runSkillList)
            {
                CheckAbilities(skill.GrantsAbilityIds, "run skill '" + skill.Id + "'", problems);
                CheckTriggers(skill.Triggers, "run skill '" + skill.Id + "'", problems);
                CheckAmps(skill.ConditionalAmps, "run skill '" + skill.Id + "'", problems);

                foreach (string required in skill.RequiresSkillIds)
                {
                    if (!_runSkills.ContainsKey(required))
                    {
                        problems.Add("run skill '" + skill.Id + "' requires unknown skill '" + required + "'");
                    }
                }
            }

            foreach (SynergyDefinition synergy in _synergyList)
            {
                foreach (string required in synergy.RequiredSkillIds)
                {
                    if (!_runSkills.ContainsKey(required))
                    {
                        problems.Add("synergy '" + synergy.Id + "' requires unknown skill '" + required + "'");
                    }
                }

                CheckTriggers(synergy.Triggers, "synergy '" + synergy.Id + "'", problems);
                CheckAmps(synergy.ConditionalAmps, "synergy '" + synergy.Id + "'", problems);
            }

            foreach (KeyValuePair<string, AbilityDefinition> pair in _abilities)
            {
                CheckEffects(pair.Value.Effects, "ability '" + pair.Key + "'", problems);
            }

            foreach (KeyValuePair<string, StatusDefinition> pair in _statuses)
            {
                CheckEffects(pair.Value.TickEffects, "status '" + pair.Key + "'", problems);
            }

            foreach (EquipmentDefinition equipment in _equipmentList)
            {
                CheckTriggers(equipment.Triggers, "equipment '" + equipment.Id + "'", problems);
                CheckAmps(equipment.ConditionalAmps, "equipment '" + equipment.Id + "'", problems);
            }

            return problems;
        }

        private void CheckAbilities(string[] ids, string owner, List<string> problems)
        {
            if (ids == null)
            {
                return;
            }

            foreach (string id in ids)
            {
                if (!_abilities.ContainsKey(id))
                {
                    problems.Add(owner + " references unknown ability '" + id + "'");
                }
            }
        }

        private void CheckTriggers(TriggeredEffectSpec[] triggers, string owner, List<string> problems)
        {
            if (triggers == null)
            {
                return;
            }

            foreach (TriggeredEffectSpec trigger in triggers)
            {
                if (!string.IsNullOrEmpty(trigger.RequiresTargetStatusId) &&
                    !_statuses.ContainsKey(trigger.RequiresTargetStatusId))
                {
                    problems.Add(owner + " gates on unknown status '" + trigger.RequiresTargetStatusId + "'");
                }

                CheckEffects(trigger.Effects, owner, problems);
            }
        }

        private void CheckAmps(ConditionalAmpSpec[] amps, string owner, List<string> problems)
        {
            if (amps == null)
            {
                return;
            }

            foreach (ConditionalAmpSpec amp in amps)
            {
                if (amp.Condition == AmpCondition.TargetHasStatus && !_statuses.ContainsKey(amp.StatusId ?? string.Empty))
                {
                    problems.Add(owner + " amp references unknown status '" + amp.StatusId + "'");
                }
            }
        }

        private void CheckEffects(EffectSpec[] effects, string owner, List<string> problems)
        {
            if (effects == null)
            {
                return;
            }

            foreach (EffectSpec effect in effects)
            {
                if (effect.Kind == EffectKind.ApplyStatus && !_statuses.ContainsKey(effect.StatusId ?? string.Empty))
                {
                    problems.Add(owner + " applies unknown status '" + effect.StatusId + "'");
                }

                if (effect.Kind == EffectKind.Summon && !_enemies.ContainsKey(effect.SummonEnemyId ?? string.Empty))
                {
                    problems.Add(owner + " summons unknown enemy '" + effect.SummonEnemyId + "'");
                }
            }
        }

        private static void Register<T>(
            Dictionary<string, T> map,
            List<T> list,
            string id,
            T definition,
            string kind)
            where T : class
        {
            RequireId(id, kind);

            if (map.TryGetValue(id, out T existing))
            {
                int index = list.IndexOf(existing);
                if (index >= 0)
                {
                    list[index] = definition;
                }
            }
            else
            {
                list.Add(definition);
            }

            map[id] = definition;
        }

        private static void RequireId(string id, string kind)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Cannot register a " + kind + " definition without an id.");
            }
        }

        private static T Lookup<T>(Dictionary<string, T> map, string id, string kind)
            where T : class
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            return map.TryGetValue(id, out T value)
                ? value
                : throw new KeyNotFoundException("No " + kind + " definition registered with id '" + id + "'.");
        }
    }
}
