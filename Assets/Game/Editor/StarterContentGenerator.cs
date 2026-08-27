using System.Collections.Generic;
using System.IO;
using Riftborn.Core.Content;
using Riftborn.Core.Stats;
using Riftborn.Unity.Content;
using UnityEditor;
using UnityEngine;

namespace Riftborn.Editor
{
    /// <summary>
    /// Writes the code-defined starter content out as ScriptableObject assets.
    /// </summary>
    /// <remarks>
    /// Bridges the two halves of the content story. <see cref="StarterContent"/> is the source
    /// of truth the headless tests and the balance probe run against; designers want to work in
    /// the Inspector. Rather than maintaining both by hand, this generates the asset layer from
    /// the code layer once, after which the assets are the ones being edited.
    ///
    /// It refuses to overwrite by default: running it twice must never silently discard a
    /// designer's tuning.
    /// </remarks>
    public static class StarterContentGenerator
    {
        private const string RootFolder = "Assets/Content";

        [MenuItem("Riftborn/Setup/Generate Starter Content", false, 10)]
        public static void Generate()
        {
            GenerateInternal(overwrite: false);
        }

        [MenuItem("Riftborn/Setup/Regenerate Starter Content (overwrites)", false, 11)]
        public static void Regenerate()
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "Regenerate starter content",
                "This overwrites every generated asset under " + RootFolder +
                " with the values from StarterContent.cs.\n\nAny tuning done in the Inspector will be lost.",
                "Overwrite",
                "Cancel");

            if (confirmed)
            {
                GenerateInternal(overwrite: true);
            }
        }

        private static void GenerateInternal(bool overwrite)
        {
            ContentCatalog catalog = StarterContent.Build();

            EnsureFolder(RootFolder);
            int created = 0;
            int skipped = 0;

            // Statuses and abilities are not exposed as lists on IContentCatalog — they are
            // looked up by id — so they are gathered from the ids the rest of the content uses.
            foreach (string statusId in CollectStatusIds())
            {
                StatusDefinition definition = catalog.GetStatus(statusId);
                Write(StatusFolder, statusId, overwrite, ref created, ref skipped, (StatusAsset asset) =>
                {
                    asset.Id = definition.Id;
                    asset.DisplayName = definition.DisplayName;
                    asset.Description = definition.Description;
                    asset.StackMode = definition.StackMode;
                    asset.MaxStacks = definition.MaxStacks;
                    asset.Duration = definition.Duration;
                    asset.TickInterval = definition.TickInterval;
                    asset.TickEffects = ToData(definition.TickEffects);
                    asset.TickScalesWithStacks = definition.TickScalesWithStacks;
                    asset.Modifiers = ToData(definition.Modifiers);
                    asset.ModifiersScaleWithStacks = definition.ModifiersScaleWithStacks;
                    asset.Flags = definition.Flags;
                    asset.IconId = definition.IconId;
                    asset.ColorHex = definition.ColorHex;
                });
            }

            foreach (string abilityId in CollectAbilityIds(catalog))
            {
                AbilityDefinition definition = catalog.GetAbility(abilityId);
                Write(AbilityFolder, abilityId, overwrite, ref created, ref skipped, (AbilityAsset asset) =>
                {
                    asset.Id = definition.Id;
                    asset.DisplayName = definition.DisplayName;
                    asset.Description = definition.Description;
                    asset.Cooldown = definition.Cooldown;
                    asset.InitialCooldown = definition.InitialCooldown;
                    asset.Targeting = definition.Targeting;
                    asset.CastRecovery = definition.CastRecovery;
                    asset.RequiresEnemyTarget = definition.RequiresEnemyTarget;
                    asset.ColorHex = definition.ColorHex;
                    asset.Effects = ToData(definition.Effects);
                });
            }

            foreach (HeroDefinition definition in catalog.Heroes)
            {
                Write(HeroFolder, definition.Id, overwrite, ref created, ref skipped, (HeroAsset asset) =>
                {
                    asset.Id = definition.Id;
                    asset.DisplayName = definition.DisplayName;
                    asset.Title = definition.Title;
                    asset.Description = definition.Description;
                    asset.Rarity = definition.Rarity;
                    asset.BaseStats = ToData(definition.BaseStats);
                    asset.GrowthPerLevel = ToData(definition.GrowthPerLevel);
                    asset.AbilityIds = definition.AbilityIds;
                    asset.Passives = ToData(definition.Passives);
                    asset.ConditionalAmps = ToData(definition.ConditionalAmps);
                    asset.PortraitId = definition.PortraitId;
                    asset.ColorHex = definition.ColorHex;
                });
            }

            foreach (EnemyDefinition definition in catalog.Enemies)
            {
                Write(EnemyFolder, definition.Id, overwrite, ref created, ref skipped, (EnemyAsset asset) =>
                {
                    asset.Id = definition.Id;
                    asset.DisplayName = definition.DisplayName;
                    asset.Description = definition.Description;
                    asset.Rank = definition.Rank;
                    asset.BaseStats = ToData(definition.BaseStats);
                    asset.GrowthPerLevel = ToData(definition.GrowthPerLevel);
                    asset.AbilityIds = definition.AbilityIds;
                    asset.Triggers = ToData(definition.Triggers);
                    asset.ConditionalAmps = ToData(definition.ConditionalAmps);
                    asset.ExperienceReward = definition.ExperienceReward;
                    asset.GoldReward = definition.GoldReward;
                    asset.ColorHex = definition.ColorHex;
                });
            }

            foreach (RunSkillDefinition definition in catalog.RunSkills)
            {
                Write(RunSkillFolder, definition.Id, overwrite, ref created, ref skipped, (RunSkillAsset asset) =>
                {
                    asset.Id = definition.Id;
                    asset.DisplayName = definition.DisplayName;
                    asset.Description = definition.Description;
                    asset.Rarity = definition.Rarity;
                    asset.Tags = definition.Tags;
                    asset.MaxStacks = definition.MaxStacks;
                    asset.Modifiers = ToData(definition.Modifiers);
                    asset.Triggers = ToData(definition.Triggers);
                    asset.ConditionalAmps = ToData(definition.ConditionalAmps);
                    asset.GrantsAbilityIds = definition.GrantsAbilityIds;
                    asset.RequiresSkillIds = definition.RequiresSkillIds;
                    asset.MinEncounterIndex = definition.MinEncounterIndex;
                    asset.DraftWeight = definition.DraftWeight;
                    asset.BehaviorId = definition.BehaviorId;
                    asset.IconId = definition.IconId;
                });
            }

            foreach (SynergyDefinition definition in catalog.Synergies)
            {
                Write(SynergyFolder, definition.Id, overwrite, ref created, ref skipped, (SynergyAsset asset) =>
                {
                    asset.Id = definition.Id;
                    asset.DisplayName = definition.DisplayName;
                    asset.Description = definition.Description;
                    asset.Rarity = definition.Rarity;
                    asset.RequiredSkillIds = definition.RequiredSkillIds;
                    asset.RequiredTag = definition.RequiredTag;
                    asset.RequiredTagCount = definition.RequiredTagCount;
                    asset.Modifiers = ToData(definition.Modifiers);
                    asset.Triggers = ToData(definition.Triggers);
                    asset.ConditionalAmps = ToData(definition.ConditionalAmps);
                    asset.ColorHex = definition.ColorHex;
                });
            }

            foreach (EquipmentDefinition definition in catalog.Equipment)
            {
                Write(EquipmentFolder, definition.Id, overwrite, ref created, ref skipped, (EquipmentAsset asset) =>
                {
                    asset.Id = definition.Id;
                    asset.DisplayName = definition.DisplayName;
                    asset.Description = definition.Description;
                    asset.Rarity = definition.Rarity;
                    asset.BaseStats = ToData(definition.BaseStats);
                    asset.StatsPerLevel = ToData(definition.StatsPerLevel);
                    asset.Triggers = ToData(definition.Triggers);
                    asset.ConditionalAmps = ToData(definition.ConditionalAmps);
                    asset.PassiveText = definition.PassiveText;
                    asset.UniqueText = definition.UniqueText;
                    asset.IconId = definition.IconId;
                });
            }

            CreateDatabaseAsset(overwrite);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Riftborn] Starter content generated: " + created + " asset(s) written, " + skipped + " left untouched.");
        }

        // ---- Folders ----

        private static string StatusFolder => RootFolder + "/Statuses";

        private static string AbilityFolder => RootFolder + "/Abilities";

        private static string HeroFolder => RootFolder + "/Heroes";

        private static string EnemyFolder => RootFolder + "/Enemies";

        private static string RunSkillFolder => RootFolder + "/RunSkills";

        private static string SynergyFolder => RootFolder + "/Synergies";

        private static string EquipmentFolder => RootFolder + "/Equipment";

        // ---- Writing ----

        private static void Write<T>(
            string folder,
            string id,
            bool overwrite,
            ref int created,
            ref int skipped,
            System.Action<T> fill)
            where T : ScriptableObject
        {
            EnsureFolder(folder);
            string path = folder + "/" + id + ".asset";

            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null && !overwrite)
            {
                skipped++;
                return;
            }

            if (existing != null)
            {
                fill(existing);
                EditorUtility.SetDirty(existing);
                created++;
                return;
            }

            var asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            created++;
        }

        private static void CreateDatabaseAsset(bool overwrite)
        {
            string path = RootFolder + "/ContentDatabase.asset";
            var database = AssetDatabase.LoadAssetAtPath<ContentDatabase>(path);

            if (database == null)
            {
                database = ScriptableObject.CreateInstance<ContentDatabase>();
                AssetDatabase.CreateAsset(database, path);
            }
            else if (!overwrite)
            {
                return;
            }

            database.Heroes = LoadAll<HeroAsset>(HeroFolder);
            database.Enemies = LoadAll<EnemyAsset>(EnemyFolder);
            database.Abilities = LoadAll<AbilityAsset>(AbilityFolder);
            database.Statuses = LoadAll<StatusAsset>(StatusFolder);
            database.RunSkills = LoadAll<RunSkillAsset>(RunSkillFolder);
            database.Synergies = LoadAll<SynergyAsset>(SynergyFolder);
            database.Equipment = LoadAll<EquipmentAsset>(EquipmentFolder);

            // The generated assets *are* the starter content, so keeping the code layer on as
            // well would just shadow them with identical definitions.
            database.IncludeStarterContent = false;

            EditorUtility.SetDirty(database);
        }

        private static T[] LoadAll<T>(string folder) where T : Object
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                return new T[0];
            }

            string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder });
            var assets = new List<T>(guids.Length);

            for (int i = 0; i < guids.Length; i++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (asset != null)
                {
                    assets.Add(asset);
                }
            }

            return assets.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);

            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, leaf);
        }

        // ---- Definition -> authoring data ----

        private static StatEntry[] ToData(StatBlock block)
        {
            var entries = new StatEntry[block.Count];
            for (int i = 0; i < block.Count; i++)
            {
                entries[i] = new StatEntry { Stat = block.Values[i].Stat, Value = block.Values[i].Value };
            }

            return entries;
        }

        private static ModifierEntry[] ToData(StatModifier[] modifiers)
        {
            var entries = new ModifierEntry[modifiers.Length];
            for (int i = 0; i < modifiers.Length; i++)
            {
                entries[i] = new ModifierEntry
                {
                    Stat = modifiers[i].Stat,
                    Op = modifiers[i].Op,
                    Value = modifiers[i].Value
                };
            }

            return entries;
        }

        private static EffectSpecData[] ToData(EffectSpec[] specs)
        {
            var data = new EffectSpecData[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                EffectSpec spec = specs[i];
                data[i] = new EffectSpecData
                {
                    Kind = spec.Kind,
                    Target = spec.Target,
                    Chance = spec.Chance,
                    Label = spec.Label,
                    DamageType = spec.DamageType,
                    Tags = spec.Tags,
                    AttackScaling = spec.AttackScaling,
                    SourceMaxHealthScaling = spec.SourceMaxHealthScaling,
                    TargetMaxHealthScaling = spec.TargetMaxHealthScaling,
                    FlatAmount = spec.FlatAmount,
                    CanCrit = spec.CanCrit,
                    ShieldDuration = spec.ShieldDuration,
                    StatusId = spec.StatusId,
                    StatusStacks = spec.StatusStacks,
                    StatusDurationOverride = spec.StatusDurationOverride,
                    SummonEnemyId = spec.SummonEnemyId,
                    SummonCount = spec.SummonCount,
                    SummonLifetime = spec.SummonLifetime,
                    SummonStatScale = spec.SummonStatScale
                };
            }

            return data;
        }

        private static TriggerData[] ToData(TriggeredEffectSpec[] specs)
        {
            var data = new TriggerData[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                TriggeredEffectSpec spec = specs[i];
                data[i] = new TriggerData
                {
                    Trigger = spec.Trigger,
                    Label = spec.Label,
                    Chance = spec.Chance,
                    InternalCooldown = spec.InternalCooldown,
                    EveryNth = spec.EveryNth,
                    HealthThreshold = spec.HealthThreshold,
                    Interval = spec.Interval,
                    OncePerBattle = spec.OncePerBattle,
                    RequiresTargetStatusId = spec.RequiresTargetStatusId,
                    Effects = ToData(spec.Effects)
                };
            }

            return data;
        }

        private static AmpData[] ToData(ConditionalAmpSpec[] specs)
        {
            var data = new AmpData[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                ConditionalAmpSpec spec = specs[i];
                data[i] = new AmpData
                {
                    Condition = spec.Condition,
                    Label = spec.Label,
                    Threshold = spec.Threshold,
                    StatusId = spec.StatusId,
                    RequiredTags = spec.RequiredTags,
                    AmpPercent = spec.AmpPercent
                };
            }

            return data;
        }

        private static IEnumerable<string> CollectStatusIds()
        {
            yield return StarterContent.StatusBleed;
            yield return StarterContent.StatusVoidMark;
            yield return StarterContent.StatusMomentum;
            yield return StarterContent.StatusEnrage;
            yield return StarterContent.StatusStun;
        }

        private static IEnumerable<string> CollectAbilityIds(ContentCatalog catalog)
        {
            var seen = new HashSet<string>();

            foreach (HeroDefinition hero in catalog.Heroes)
            {
                foreach (string id in hero.AbilityIds)
                {
                    if (seen.Add(id))
                    {
                        yield return id;
                    }
                }
            }

            foreach (EnemyDefinition enemy in catalog.Enemies)
            {
                foreach (string id in enemy.AbilityIds)
                {
                    if (seen.Add(id))
                    {
                        yield return id;
                    }
                }
            }
        }
    }
}
