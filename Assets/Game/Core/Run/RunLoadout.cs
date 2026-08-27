using System;
using System.Collections.Generic;
using Riftborn.Core.Combat;
using Riftborn.Core.Content;
using Riftborn.Core.Stats;

namespace Riftborn.Core.Run
{
    /// <summary>
    /// The run skills the player has picked up, and everything they contribute to the hero.
    /// </summary>
    /// <remarks>
    /// The loadout never mutates a live combatant incrementally. <see cref="ApplyTo"/> layers the
    /// whole build onto a freshly built hero at the start of each encounter, and the run carries
    /// health across as a *fraction*. That is what makes "+40% Max Health" behave correctly
    /// mid-run instead of silently healing or killing the hero, and it means there is exactly one
    /// code path that turns cards into stats.
    /// </remarks>
    public sealed class RunLoadout
    {
        private readonly Dictionary<string, int> _stacks = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<RunSkillDefinition> _skills = new List<RunSkillDefinition>();
        private readonly List<SynergyDefinition> _activeSynergies = new List<SynergyDefinition>();

        /// <summary>Cards in the order they were taken. A card taken twice appears once.</summary>
        public IReadOnlyList<RunSkillDefinition> Skills => _skills;

        public IReadOnlyList<SynergyDefinition> ActiveSynergies => _activeSynergies;

        public int TotalCardsTaken { get; private set; }

        public event Action<SynergyDefinition> SynergyActivated;

        public int StacksOf(string skillId)
        {
            return _stacks.TryGetValue(skillId, out int stacks) ? stacks : 0;
        }

        public bool Has(string skillId)
        {
            return StacksOf(skillId) > 0;
        }

        /// <summary>True when this card may still be offered: below its stack cap and prerequisites met.</summary>
        public bool CanTake(RunSkillDefinition skill, int encounterIndex)
        {
            if (skill == null)
            {
                return false;
            }

            if (encounterIndex < skill.MinEncounterIndex)
            {
                return false;
            }

            if (StacksOf(skill.Id) >= Math.Max(1, skill.MaxStacks))
            {
                return false;
            }

            for (int i = 0; i < skill.RequiresSkillIds.Length; i++)
            {
                if (!Has(skill.RequiresSkillIds[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public void Add(RunSkillDefinition skill, IContentCatalog catalog)
        {
            if (skill == null)
            {
                return;
            }

            if (_stacks.TryGetValue(skill.Id, out int stacks))
            {
                _stacks[skill.Id] = stacks + 1;
            }
            else
            {
                _stacks[skill.Id] = 1;
                _skills.Add(skill);
            }

            TotalCardsTaken++;
            RecomputeSynergies(catalog);
        }

        public void Clear()
        {
            _stacks.Clear();
            _skills.Clear();
            _activeSynergies.Clear();
            TotalCardsTaken = 0;
        }

        /// <summary>
        /// Layers every owned card, stack and active synergy onto a freshly built hero.
        /// </summary>
        public void ApplyTo(Combatant hero, IContentCatalog catalog)
        {
            if (hero == null)
            {
                return;
            }

            for (int i = 0; i < _skills.Count; i++)
            {
                RunSkillDefinition skill = _skills[i];
                int stacks = StacksOf(skill.Id);

                // Stat modifiers scale with stacks; triggers are added once per stack so that
                // "every 4th attack strikes twice" taken twice really does fire twice as often.
                for (int m = 0; m < skill.Modifiers.Length; m++)
                {
                    StatModifier modifier = skill.Modifiers[m];
                    hero.Stats.AddModifier(
                        new StatModifier(modifier.Stat, modifier.Op, modifier.Value * stacks),
                        skill);
                }

                for (int s = 0; s < stacks; s++)
                {
                    hero.AddTriggers(skill.Triggers, skill);
                }

                hero.AddConditionalAmps(skill.ConditionalAmps);

                for (int a = 0; a < skill.GrantsAbilityIds.Length; a++)
                {
                    if (catalog.TryGetAbility(skill.GrantsAbilityIds[a], out AbilityDefinition ability))
                    {
                        hero.AddAbility(ability);
                    }
                }
            }

            for (int i = 0; i < _activeSynergies.Count; i++)
            {
                SynergyDefinition synergy = _activeSynergies[i];
                hero.Stats.AddModifiers(synergy.Modifiers, synergy);
                hero.AddTriggers(synergy.Triggers, synergy);
                hero.AddConditionalAmps(synergy.ConditionalAmps);
            }

            hero.ClampHealthToMax();
        }

        /// <summary>
        /// Rechecks which synergies the current card set satisfies.
        /// Newly satisfied ones raise <see cref="SynergyActivated"/> so the UI can make a moment of it —
        /// discovering a synergy should feel like the run turning a corner.
        /// </summary>
        public void RecomputeSynergies(IContentCatalog catalog)
        {
            if (catalog == null)
            {
                return;
            }

            var synergies = catalog.Synergies;
            for (int i = 0; i < synergies.Count; i++)
            {
                SynergyDefinition synergy = synergies[i];
                if (_activeSynergies.Contains(synergy))
                {
                    continue;
                }

                if (IsSatisfied(synergy))
                {
                    _activeSynergies.Add(synergy);
                    SynergyActivated?.Invoke(synergy);
                }
            }
        }

        private bool IsSatisfied(SynergyDefinition synergy)
        {
            if (synergy.RequiredSkillIds.Length > 0)
            {
                for (int i = 0; i < synergy.RequiredSkillIds.Length; i++)
                {
                    if (!Has(synergy.RequiredSkillIds[i]))
                    {
                        return false;
                    }
                }

                return true;
            }

            if (!string.IsNullOrEmpty(synergy.RequiredTag))
            {
                int matches = 0;
                for (int i = 0; i < _skills.Count; i++)
                {
                    if (_skills[i].HasTag(synergy.RequiredTag))
                    {
                        matches++;
                    }
                }

                return matches >= synergy.RequiredTagCount;
            }

            return false;
        }

        /// <summary>Counts distinct owned cards carrying a tag. Used by tooltips and synergy previews.</summary>
        public int CountWithTag(string tag)
        {
            int matches = 0;
            for (int i = 0; i < _skills.Count; i++)
            {
                if (_skills[i].HasTag(tag))
                {
                    matches++;
                }
            }

            return matches;
        }
    }
}
