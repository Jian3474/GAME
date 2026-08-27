using System.Collections.Generic;
using NUnit.Framework;
using Riftborn.Core.Content;

namespace Riftborn.Tests
{
    [TestFixture]
    public class ContentCatalogTests
    {
        [Test]
        public void StarterContentValidatesCleanly()
        {
            ContentCatalog catalog = TestSupport.Catalog();
            List<string> problems = catalog.Validate();

            if (problems.Count > 0)
            {
                Assert.Fail("Content validation failed:\n  " + string.Join("\n  ", problems));
            }
        }

        [Test]
        public void EveryRunSkillDoesSomething()
        {
            ContentCatalog catalog = TestSupport.Catalog();

            foreach (RunSkillDefinition skill in catalog.RunSkills)
            {
                bool hasEffect = skill.Modifiers.Length > 0
                                 || skill.Triggers.Length > 0
                                 || skill.ConditionalAmps.Length > 0
                                 || skill.GrantsAbilityIds.Length > 0
                                 || !string.IsNullOrEmpty(skill.BehaviorId);

                Assert.IsTrue(hasEffect, "Run skill '" + skill.Id + "' has no mechanical effect.");
                Assert.IsFalse(string.IsNullOrEmpty(skill.Description), "Run skill '" + skill.Id + "' has no description.");
            }
        }

        [Test]
        public void DraftPoolIsWideEnoughForThreeDistinctOffers()
        {
            ContentCatalog catalog = TestSupport.Catalog();
            Assert.GreaterOrEqual(catalog.RunSkills.Count, 8, "Too few cards for drafts to feel varied.");
        }

        [Test]
        public void UnknownIdLookupFailsLoudly()
        {
            ContentCatalog catalog = TestSupport.Catalog();

            try
            {
                catalog.GetEnemy("no_such_enemy");
                Assert.Fail("Looking up a missing id must throw rather than return null.");
            }
            catch (KeyNotFoundException)
            {
                // Expected: a typo in content should surface immediately, not as a silent no-op.
            }
        }
    }
}
