using System;
using Riftborn.Core.Content;

namespace Riftborn.Core.Progression
{
    /// <summary>
    /// Persistent, out-of-battle state for one hero the player owns.
    /// </summary>
    /// <remarks>
    /// This is meta progression only. Nothing here knows about a battle — a <see cref="Combat.Combatant"/>
    /// is built from it when a fight starts. Keeping them separate means a run can buff, drain
    /// and kill the combatant without ever corrupting saved progress.
    /// </remarks>
    public sealed class HeroState
    {
        private readonly EquipmentInstance[] _equipped = new EquipmentInstance[EquipmentSlots.Count];

        public HeroState(string definitionId)
        {
            DefinitionId = definitionId;
        }

        public string DefinitionId { get; }

        public int Level { get; private set; } = 1;

        public int Experience { get; private set; }

        /// <summary>Duplicate-fuelled rank. Multiplies base stats; 1 is unranked.</summary>
        public int StarRank { get; set; } = 1;

        public int ExperienceToNextLevel => LevelCurve.ExperienceForNextLevel(Level);

        public float LevelProgress
        {
            get
            {
                int required = ExperienceToNextLevel;
                if (required <= 0 || required == int.MaxValue)
                {
                    return 1f;
                }

                return Foundation.GameMath.Clamp01((float)Experience / required);
            }
        }

        /// <summary>Multiplier applied to base stats from star rank. +12% per star above the first.</summary>
        public float StarMultiplier => 1f + 0.12f * Math.Max(0, StarRank - 1);

        public EquipmentInstance GetEquipped(EquipmentSlot slot)
        {
            return _equipped[(int)slot];
        }

        /// <summary>Equips an item, returning whatever it replaced.</summary>
        public EquipmentInstance Equip(EquipmentInstance item)
        {
            if (item == null)
            {
                return null;
            }

            int index = (int)item.Slot;
            EquipmentInstance previous = _equipped[index];
            _equipped[index] = item;
            return previous;
        }

        public EquipmentInstance Unequip(EquipmentSlot slot)
        {
            EquipmentInstance previous = _equipped[(int)slot];
            _equipped[(int)slot] = null;
            return previous;
        }

        /// <summary>
        /// Grants experience, applying as many level-ups as it covers.
        /// Returns the number of levels gained so the UI can play the celebration.
        /// </summary>
        public int AddExperience(int amount)
        {
            if (amount <= 0 || Level >= LevelCurve.MaxLevel)
            {
                return 0;
            }

            Experience += amount;
            int levelsGained = 0;

            while (Level < LevelCurve.MaxLevel)
            {
                int required = LevelCurve.ExperienceForNextLevel(Level);
                if (Experience < required)
                {
                    break;
                }

                Experience -= required;
                Level++;
                levelsGained++;
            }

            if (Level >= LevelCurve.MaxLevel)
            {
                Experience = 0;
            }

            return levelsGained;
        }

        public void SetLevel(int level, int experience = 0)
        {
            Level = Foundation.GameMath.Clamp(level, 1, LevelCurve.MaxLevel);
            Experience = Math.Max(0, experience);
        }
    }
}
