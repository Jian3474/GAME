using System.Collections.Generic;
using Riftborn.Core.Content;
using Riftborn.Unity.Content;
using UnityEditor;
using UnityEngine;

namespace Riftborn.Editor
{
    /// <summary>
    /// Runs the Core content validator over whatever catalog the project would build.
    /// </summary>
    /// <remarks>
    /// A mistyped ability or status id does not throw — it produces a card that quietly does
    /// nothing, which is the hardest class of content bug to notice and the easiest to ship.
    /// This turns it into a console error at author time.
    /// </remarks>
    public static class ContentValidationMenu
    {
        [MenuItem("Riftborn/Validate Content", false, 20)]
        public static void Validate()
        {
            ContentDatabase database = FindDatabase();

            ContentCatalog catalog = database != null ? database.BuildCatalog() : StarterContent.Build();
            List<string> problems = catalog.Validate();

            string source = database != null ? "ContentDatabase '" + database.name + "'" : "code-defined starter content";

            if (problems.Count == 0)
            {
                Debug.Log(
                    "[Riftborn] " + source + " is valid — " +
                    catalog.Heroes.Count + " heroes, " +
                    catalog.Enemies.Count + " enemies, " +
                    catalog.RunSkills.Count + " run skills, " +
                    catalog.Synergies.Count + " synergies, " +
                    catalog.Equipment.Count + " items.");
                return;
            }

            for (int i = 0; i < problems.Count; i++)
            {
                Debug.LogError("[Riftborn content] " + problems[i], database);
            }

            Debug.LogError("[Riftborn] " + problems.Count + " content problem(s) found in " + source + ".");
        }

        internal static ContentDatabase FindDatabase()
        {
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(ContentDatabase));
            if (guids.Length == 0)
            {
                return null;
            }

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<ContentDatabase>(path);
        }
    }
}
