using System;
using System.Collections.Generic;
using Riftborn.Core.Content;
using UnityEngine;

namespace Riftborn.Unity.Content
{
    /// <summary>
    /// The project's authored content, assembled into a Core <see cref="IContentCatalog"/>.
    /// </summary>
    /// <remarks>
    /// Assets are layered *over* the code-defined starter content rather than replacing it.
    /// That keeps two useful properties at once: the headless test suite and the balance probe
    /// always have a complete, valid catalog with no Unity involved, and a designer can override
    /// any single definition by authoring an asset with the same id — no all-or-nothing switch,
    /// no window where the game has half a catalog.
    /// </remarks>
    [CreateAssetMenu(menuName = "Riftborn/Content Database", fileName = "ContentDatabase", order = -10)]
    public sealed class ContentDatabase : ScriptableObject
    {
        [Tooltip("Include the code-defined starter content as a base layer. Assets below override it by id.")]
        public bool IncludeStarterContent = true;

        public HeroAsset[] Heroes = Array.Empty<HeroAsset>();
        public EnemyAsset[] Enemies = Array.Empty<EnemyAsset>();
        public AbilityAsset[] Abilities = Array.Empty<AbilityAsset>();
        public StatusAsset[] Statuses = Array.Empty<StatusAsset>();
        public RunSkillAsset[] RunSkills = Array.Empty<RunSkillAsset>();
        public SynergyAsset[] Synergies = Array.Empty<SynergyAsset>();
        public EquipmentAsset[] Equipment = Array.Empty<EquipmentAsset>();

        public ContentCatalog BuildCatalog()
        {
            ContentCatalog catalog = IncludeStarterContent
                ? StarterContent.Build()
                : new ContentCatalog();

            // Statuses and abilities register first: heroes, enemies and cards reference them
            // by id, and validation is only meaningful once the referenced definitions exist.
            for (int i = 0; i < Statuses.Length; i++)
            {
                if (Valid(Statuses[i], Statuses[i] == null ? null : Statuses[i].Id))
                {
                    catalog.Add(Statuses[i].Build());
                }
            }

            for (int i = 0; i < Abilities.Length; i++)
            {
                if (Valid(Abilities[i], Abilities[i] == null ? null : Abilities[i].Id))
                {
                    catalog.Add(Abilities[i].Build());
                }
            }

            for (int i = 0; i < Enemies.Length; i++)
            {
                if (Valid(Enemies[i], Enemies[i] == null ? null : Enemies[i].Id))
                {
                    catalog.Add(Enemies[i].Build());
                }
            }

            for (int i = 0; i < Heroes.Length; i++)
            {
                if (Valid(Heroes[i], Heroes[i] == null ? null : Heroes[i].Id))
                {
                    catalog.Add(Heroes[i].Build());
                }
            }

            for (int i = 0; i < RunSkills.Length; i++)
            {
                if (Valid(RunSkills[i], RunSkills[i] == null ? null : RunSkills[i].Id))
                {
                    catalog.Add(RunSkills[i].Build());
                }
            }

            for (int i = 0; i < Synergies.Length; i++)
            {
                if (Valid(Synergies[i], Synergies[i] == null ? null : Synergies[i].Id))
                {
                    catalog.Add(Synergies[i].Build());
                }
            }

            for (int i = 0; i < Equipment.Length; i++)
            {
                if (Valid(Equipment[i], Equipment[i] == null ? null : Equipment[i].Id))
                {
                    catalog.Add(Equipment[i].Build());
                }
            }

            return catalog;
        }

        /// <summary>
        /// Builds the catalog and logs any dangling references.
        /// Run this after editing content so a typo surfaces as a console error rather than as a
        /// card that silently does nothing three encounters into a run.
        /// </summary>
        public ContentCatalog BuildAndValidate()
        {
            ContentCatalog catalog = BuildCatalog();
            List<string> problems = catalog.Validate();

            for (int i = 0; i < problems.Count; i++)
            {
                Debug.LogError("[Riftborn content] " + problems[i], this);
            }

            return catalog;
        }

        private bool Valid(ScriptableObject asset, string id)
        {
            if (asset == null)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(id))
            {
                Debug.LogError("[Riftborn content] '" + asset.name + "' has no id and was skipped.", asset);
                return false;
            }

            return true;
        }
    }
}
