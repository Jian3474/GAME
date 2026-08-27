using System;
using Riftborn.Core.Content;
using Riftborn.Core.Progression;

namespace Riftborn.Core.Save
{
    /// <summary>
    /// Owns the player profile: loading, versioning, and writing it back.
    /// </summary>
    /// <remarks>
    /// Nothing else in the game may touch a save file. Systems ask this service for state and
    /// call <see cref="MarkDirty"/> when they change it; the host decides when to flush.
    /// Scattered writes are how save corruption and lost progress happen, and on mobile a lost
    /// profile is a lost player.
    /// </remarks>
    public sealed class SaveService
    {
        private readonly ISaveStore _store;
        private readonly ISaveSerializer _serializer;

        public SaveService(ISaveStore store, ISaveSerializer serializer)
        {
            _store = store;
            _serializer = serializer;
        }

        public SaveData Data { get; private set; }

        public bool IsDirty { get; private set; }

        /// <summary>Raised after a successful load, so systems can rebuild from the profile.</summary>
        public event Action<SaveData> Loaded;

        public SaveData LoadOrCreate(string defaultHeroId)
        {
            SaveData data = null;

            if (_store.Exists)
            {
                try
                {
                    data = _serializer.Deserialize(_store.Load());
                }
                catch (Exception)
                {
                    // A corrupt profile must not brick the app. Starting fresh is bad;
                    // an unopenable game is worse. The host logs this and can offer recovery.
                    data = null;
                }
            }

            if (data == null)
            {
                data = CreateNewProfile(defaultHeroId);
                IsDirty = true;
            }
            else
            {
                IsDirty = SaveMigrator.Migrate(data);
            }

            Data = data;
            Loaded?.Invoke(data);
            return data;
        }

        public void MarkDirty()
        {
            IsDirty = true;
        }

        /// <summary>Writes if anything changed. Returns true when a write actually happened.</summary>
        public bool Flush(long nowUnixSeconds, bool force = false)
        {
            if (Data == null || (!IsDirty && !force))
            {
                return false;
            }

            Data.LastSeenUnixSeconds = nowUnixSeconds;
            _store.Save(_serializer.Serialize(Data));
            IsDirty = false;
            return true;
        }

        public void DeleteProfile()
        {
            _store.Delete();
            Data = null;
            IsDirty = false;
        }

        /// <summary>Finds a hero's saved record, creating it the first time the hero is used.</summary>
        public HeroSaveData GetOrCreateHero(string definitionId)
        {
            for (int i = 0; i < Data.Heroes.Count; i++)
            {
                if (string.Equals(Data.Heroes[i].DefinitionId, definitionId, StringComparison.Ordinal))
                {
                    return Data.Heroes[i];
                }
            }

            var record = new HeroSaveData { DefinitionId = definitionId };
            Data.Heroes.Add(record);
            IsDirty = true;
            return record;
        }

        public HeroState BuildHeroState(string definitionId)
        {
            HeroSaveData record = GetOrCreateHero(definitionId);
            var state = new HeroState(definitionId);
            state.SetLevel(record.Level, record.Experience);
            state.StarRank = Math.Max(1, record.StarRank);
            return state;
        }

        public void WriteHeroState(HeroState state)
        {
            HeroSaveData record = GetOrCreateHero(state.DefinitionId);
            record.Level = state.Level;
            record.Experience = state.Experience;
            record.StarRank = state.StarRank;
            IsDirty = true;
        }

        private static SaveData CreateNewProfile(string defaultHeroId)
        {
            var data = new SaveData
            {
                ActiveHeroId = defaultHeroId,
                HighestStageCleared = 0
            };

            data.Heroes.Add(new HeroSaveData { DefinitionId = defaultHeroId });
            return data;
        }
    }

    /// <summary>
    /// Brings older profiles forward.
    /// </summary>
    /// <remarks>
    /// Empty today because there is only one version — but the hook exists now, because the
    /// first time a live build needs a migration is exactly the wrong time to design one.
    /// Each step must be additive and idempotent.
    /// </remarks>
    public static class SaveMigrator
    {
        /// <summary>Returns true when the profile was changed and should be written back.</summary>
        public static bool Migrate(SaveData data)
        {
            if (data == null || data.Version >= SaveData.CurrentVersion)
            {
                return false;
            }

            // Future migrations chain here:
            //   if (data.Version < 2) { ...; data.Version = 2; }

            data.Version = SaveData.CurrentVersion;
            return true;
        }
    }
}
