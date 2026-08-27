using System;
using System.Collections.Generic;

namespace Riftborn.Core.Save
{
    /// <summary>
    /// The persisted player profile.
    /// </summary>
    /// <remarks>
    /// Plain fields and flat lists, not properties and dictionaries. Unity's built-in
    /// <c>JsonUtility</c> serialises exactly this shape with no third-party dependency and no
    /// reflection cost on device — which matters because this is written on every meaningful
    /// player action.
    ///
    /// Never reorder or repurpose a field. Add new ones and bump <see cref="Version"/>.
    /// </remarks>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;

        /// <summary>Unix seconds of the last save. The idle system measures elapsed time from here.</summary>
        public long LastSeenUnixSeconds;

        public long Gold;
        public long Gems;
        public long RiftEssence;

        /// <summary>Highest stage the player has cleared. Drives enemy level for new runs.</summary>
        public int HighestStageCleared;

        public string ActiveHeroId = string.Empty;

        public List<HeroSaveData> Heroes = new List<HeroSaveData>();

        public List<EquipmentSaveData> Inventory = new List<EquipmentSaveData>();

        public SettingsSaveData Settings = new SettingsSaveData();

        /// <summary>Non-null only while a run is in progress, so the app can be killed mid-run.</summary>
        public RunSaveData ActiveRun;
    }

    [Serializable]
    public sealed class HeroSaveData
    {
        public string DefinitionId = string.Empty;
        public int Level = 1;
        public int Experience;
        public int StarRank = 1;

        /// <summary>Instance ids of equipped items, indexed by <c>EquipmentSlot</c>.</summary>
        public List<string> EquippedInstanceIds = new List<string>();
    }

    [Serializable]
    public sealed class EquipmentSaveData
    {
        public string InstanceId = string.Empty;
        public string DefinitionId = string.Empty;
        public int Slot;
        public int Rarity;
        public int Level = 1;

        /// <summary>Rolled affixes, stored as parallel lists so JsonUtility can handle them.</summary>
        public List<int> RolledStatTypes = new List<int>();

        public List<float> RolledStatValues = new List<float>();
    }

    [Serializable]
    public sealed class SettingsSaveData
    {
        public float MusicVolume = 0.7f;
        public float SoundVolume = 1f;
        public bool HapticsEnabled = true;
        public bool BattleSpeedUpEnabled;
        public string LanguageCode = "en";
    }

    /// <summary>
    /// Enough to resume an interrupted run exactly, including its random streams.
    /// </summary>
    /// <remarks>
    /// Mobile players are interrupted constantly. Losing a run to a phone call is the fastest
    /// way to lose the player, so the seed and stream states are persisted rather than the
    /// derived battle state — smaller, and immune to rule changes between sessions.
    /// </remarks>
    [Serializable]
    public sealed class RunSaveData
    {
        public ulong Seed;
        public int EncounterIndex;
        public float HeroHealthFraction = 1f;
        public int GoldEarned;
        public int ExperienceEarned;
        public int StageLevel = 1;

        public List<string> SkillIds = new List<string>();
        public List<int> SkillStacks = new List<int>();
    }
}
