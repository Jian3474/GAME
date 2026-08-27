using System.Collections.Generic;
using NUnit.Framework;
using Riftborn.Core.Combat;
using Riftborn.Core.Content;
using Riftborn.Core.Foundation;
using Riftborn.Core.Progression;
using Riftborn.Core.Run;
using Riftborn.Core.Stats;

namespace Riftborn.Tests
{
    /// <summary>
    /// The loop the whole vertical slice exists to prove:
    /// battle -> reward -> three choices -> the choice matters in the next battle.
    /// </summary>
    [TestFixture]
    public class RunLoopTests
    {
        private ContentCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = TestSupport.Catalog();
        }

        [Test]
        public void RunWalksThroughTheExpectedPhases()
        {
            RunController run = TestSupport.Run(_catalog, TestSupport.Varyn());
            var phases = new List<RunPhase>();
            run.PhaseChanged += phase => phases.Add(phase);

            run.Start();
            Assert.AreEqual(RunPhase.EncounterReady, run.Phase);
            Assert.AreEqual(0, run.EncounterIndex);

            run.BeginEncounter();
            Assert.AreEqual(RunPhase.Battling, run.Phase);
            Assert.IsNotNull(run.Battle);
            Assert.IsNotNull(run.Hero);

            run.Battle.RunToCompletion();
            run.Advance(0f);

            // Advance(0) does not tick, so drive the transition the way the game does.
            if (run.Phase == RunPhase.Battling)
            {
                run.Advance(0.05f);
            }

            Assert.AreEqual(RunPhase.ChoosingSkill, run.Phase, "Victory must lead to a card choice.");
            Assert.AreEqual(3, run.PendingOffers.Count);

            run.ChooseSkill(0);
            Assert.AreEqual(RunPhase.EncounterReady, run.Phase);
            Assert.AreEqual(1, run.EncounterIndex);
            Assert.AreEqual(1, run.Loadout.TotalCardsTaken);

            Assert.IsTrue(phases.Contains(RunPhase.Battling));
            Assert.IsTrue(phases.Contains(RunPhase.ChoosingSkill));
        }

        [Test]
        public void OffersAreThreeDistinctEligibleCards()
        {
            RunController run = TestSupport.Run(_catalog, TestSupport.Varyn());
            run.Start();
            run.FastForwardEncounter();

            Assert.AreEqual(RunPhase.ChoosingSkill, run.Phase);
            Assert.AreEqual(3, run.PendingOffers.Count);

            var seen = new HashSet<string>();
            foreach (RunSkillDefinition offer in run.PendingOffers)
            {
                Assert.IsTrue(seen.Add(offer.Id), "The same card was offered twice in one draft.");
                Assert.IsTrue(offer.MinEncounterIndex <= 0, "A card gated to later encounters leaked into the first draft.");
            }
        }

        [Test]
        public void ChosenCardIsActiveInTheNextBattle()
        {
            // This is the integration point the whole loop hinges on: the card the player
            // tapped has to be layered onto the hero that walks into the next encounter.
            RunController run = TestSupport.Run(_catalog, TestSupport.Varyn());
            run.Start();
            run.FastForwardEncounter();

            int index = IndexOfOffer(run, StarterContent.SkillPowerStrike);
            if (index < 0)
            {
                // Power Strike was not offered on this seed; force the pool by taking any card
                // and asserting the general property instead.
                index = 0;
            }

            RunSkillDefinition chosen = run.PendingOffers[index];
            run.ChooseSkill(index);

            Assert.IsTrue(run.Loadout.Has(chosen.Id));

            run.BeginEncounter();

            Assert.IsTrue(run.Hero.Stats.ModifierCount > 0 || run.Hero.Triggers.Count > 0 || run.Hero.ConditionalAmps.Count > 0,
                "The chosen card contributed nothing to the hero built for the next encounter.");
        }

        [Test]
        public void PowerStrikeTakenMidRunRaisesAttackInTheFollowingEncounter()
        {
            RunController run = TestSupport.Run(_catalog, TestSupport.Varyn());
            run.Start();
            run.BeginEncounter();
            float attackBefore = run.Hero.Stats.Get(StatType.Attack);
            run.Battle.RunToCompletion();
            run.Advance(0.05f);

            // Take the card directly so the assertion does not depend on what the draft offered.
            run.Loadout.Add(_catalog.GetRunSkill(StarterContent.SkillPowerStrike), _catalog);
            run.SkipSkillSelection();

            run.BeginEncounter();
            float attackAfter = run.Hero.Stats.Get(StatType.Attack);

            Assert.AreEqual(attackBefore * 1.30f, attackAfter, 0.01f,
                "A card taken after encounter one must be live in encounter two.");
        }

        [Test]
        public void HealthCarriesBetweenEncountersAsAFraction()
        {
            RunController run = TestSupport.Run(_catalog, TestSupport.Varyn());
            run.Start();
            run.FastForwardEncounter();

            float carried = run.HeroHealthFraction;
            Assert.Greater(carried, 0f);
            Assert.LessOrEqual(carried, 1f);

            run.SkipSkillSelection();
            run.BeginEncounter();

            Assert.AreEqual(carried, run.Hero.HealthFraction, 0.001d,
                "Damage taken in one encounter must persist into the next.");
        }

        [Test]
        public void MaxHealthCardDoesNotSecretlyHealTheHero()
        {
            // Carrying absolute health instead of a fraction would make Iron Hide a free heal.
            RunController run = TestSupport.Run(_catalog, TestSupport.Varyn());
            run.Start();
            run.FastForwardEncounter();

            float fractionBefore = run.HeroHealthFraction;

            run.Loadout.Add(_catalog.GetRunSkill(StarterContent.SkillIronHide), _catalog);
            run.SkipSkillSelection();
            run.BeginEncounter();

            Assert.AreEqual(fractionBefore, run.Hero.HealthFraction, 0.001d);
            Assert.Greater(run.Hero.MaxHealth, 540f, "Iron Hide should have raised Max Health.");
        }

        [Test]
        public void RunAwardsGoldAndExperienceAsItProgresses()
        {
            RunController run = TestSupport.Run(_catalog, TestSupport.Varyn());
            run.Start();
            run.FastForwardEncounter();

            Assert.Greater(run.GoldEarned, 0);
            Assert.Greater(run.ExperienceEarned, 0);
            Assert.AreEqual(1, run.EncountersCleared);
        }

        [Test]
        public void RunEndsWhenTheHeroDies()
        {
            RunController run = TestSupport.Run(_catalog, TestSupport.Varyn());
            run.Start();
            run.BeginEncounter();

            // Force the loss rather than hunting for a seed that produces one.
            run.Hero.Kill();
            run.Battle.RunToCompletion();
            run.Advance(0.05f);

            Assert.AreEqual(RunPhase.Failed, run.Phase);
            Assert.IsTrue(run.IsOver);
        }

        [Test]
        public void AFullRunCanBeCompleted()
        {
            bool completed = false;

            for (ulong seed = 1; seed <= 40 && !completed; seed++)
            {
                RunController run = TestSupport.Run(_catalog, TestSupport.Varyn(), seed);
                run.Start();

                int guard = 0;
                while (!run.IsOver && guard++ < 64)
                {
                    if (run.Phase == RunPhase.EncounterReady)
                    {
                        run.FastForwardEncounter();
                    }
                    else if (run.Phase == RunPhase.ChoosingSkill)
                    {
                        run.ChooseSkill(BestOffer(run));
                    }
                }

                completed = run.Phase == RunPhase.Completed;
            }

            Assert.IsTrue(completed, "No seed in 40 produced a clearable run — the ladder is unbeatable.");
        }

        [Test]
        public void TakingCardsBeatsRefusingThem()
        {
            // The blunt statement of the design promise. If skipping cards is competitive,
            // the roguelike layer is not doing any work.
            int clearedTaking = 0;
            int clearedSkipping = 0;
            int encountersTaking = 0;
            int encountersSkipping = 0;

            for (ulong seed = 1; seed <= 40; seed++)
            {
                RunResult taking = PlayRun(seed, takeCards: true);
                RunResult skipping = PlayRun(seed, takeCards: false);

                clearedTaking += taking.Completed ? 1 : 0;
                clearedSkipping += skipping.Completed ? 1 : 0;
                encountersTaking += taking.EncountersCleared;
                encountersSkipping += skipping.EncountersCleared;
            }

            Assert.Greater(encountersTaking, encountersSkipping,
                "Runs that took cards must get measurably further.");
            Assert.GreaterOrEqual(clearedTaking, clearedSkipping);
        }

        [Test]
        public void RunsAreReproducibleFromTheirSeed()
        {
            RunResult first = PlayRun(31337UL, takeCards: true);
            RunResult second = PlayRun(31337UL, takeCards: true);

            Assert.AreEqual(first.EncountersCleared, second.EncountersCleared);
            Assert.AreEqual(first.Completed, second.Completed);
            Assert.AreEqual(first.Gold, second.Gold);
        }

        [Test]
        public void DraftNeverOffersACardBeyondItsStackLimit()
        {
            RunController run = TestSupport.Run(_catalog, TestSupport.Varyn());
            run.Start();

            // Blood Explosion caps at one stack; take it and it must never appear again.
            run.Loadout.Add(_catalog.GetRunSkill(StarterContent.SkillBloodEdge), _catalog);
            run.Loadout.Add(_catalog.GetRunSkill(StarterContent.SkillBloodExplosion), _catalog);

            var rng = new DeterministicRng(4242UL);
            for (int draft = 0; draft < 200; draft++)
            {
                List<RunSkillDefinition> offers = RunSkillDraft.Offer(_catalog, run.Loadout, rng, 4);
                foreach (RunSkillDefinition offer in offers)
                {
                    Assert.AreNotEqual(StarterContent.SkillBloodExplosion, offer.Id,
                        "A maxed-out card was offered again.");
                }
            }
        }

        [Test]
        public void DraftRespectsCardPrerequisites()
        {
            var loadout = new RunLoadout();
            var rng = new DeterministicRng(999UL);

            for (int draft = 0; draft < 300; draft++)
            {
                List<RunSkillDefinition> offers = RunSkillDraft.Offer(_catalog, loadout, rng, 6);
                foreach (RunSkillDefinition offer in offers)
                {
                    Assert.AreNotEqual(StarterContent.SkillBloodExplosion, offer.Id,
                        "Blood Explosion was offered without Blood Edge, so it would do nothing.");
                }
            }
        }

        private static int BestOffer(RunController run)
        {
            int best = 0;
            for (int i = 1; i < run.PendingOffers.Count; i++)
            {
                if (run.PendingOffers[i].Rarity > run.PendingOffers[best].Rarity)
                {
                    best = i;
                }
            }

            return best;
        }

        private static int IndexOfOffer(RunController run, string skillId)
        {
            for (int i = 0; i < run.PendingOffers.Count; i++)
            {
                if (run.PendingOffers[i].Id == skillId)
                {
                    return i;
                }
            }

            return -1;
        }

        private RunResult PlayRun(ulong seed, bool takeCards)
        {
            RunController run = TestSupport.Run(_catalog, TestSupport.Varyn(), seed);
            run.Start();

            int guard = 0;
            while (!run.IsOver && guard++ < 64)
            {
                if (run.Phase == RunPhase.EncounterReady)
                {
                    run.FastForwardEncounter();
                }
                else if (run.Phase == RunPhase.ChoosingSkill)
                {
                    if (takeCards)
                    {
                        run.ChooseSkill(BestOffer(run));
                    }
                    else
                    {
                        run.SkipSkillSelection();
                    }
                }
            }

            return new RunResult
            {
                Completed = run.Phase == RunPhase.Completed,
                EncountersCleared = run.EncountersCleared,
                Gold = run.GoldEarned
            };
        }

        private struct RunResult
        {
            public bool Completed;
            public int EncountersCleared;
            public int Gold;
        }
    }

    [TestFixture]
    public class ProgressionTests
    {
        [Test]
        public void ExperienceRollsIntoLevels()
        {
            var hero = new HeroState(StarterContent.HeroVaryn);
            int required = hero.ExperienceToNextLevel;

            Assert.AreEqual(0, hero.AddExperience(required - 1));
            Assert.AreEqual(1, hero.Level);

            Assert.AreEqual(1, hero.AddExperience(1));
            Assert.AreEqual(2, hero.Level);
        }

        [Test]
        public void OneLargeGrantCanCoverSeveralLevels()
        {
            var hero = new HeroState(StarterContent.HeroVaryn);
            int levels = hero.AddExperience(100000);

            Assert.Greater(levels, 3, "An idle reward dump must apply every level it covers at once.");
            Assert.AreEqual(1 + levels, hero.Level);
        }

        [Test]
        public void LevelsRaiseStatsAndPower()
        {
            ContentCatalog catalog = TestSupport.Catalog();

            double lowPower = PowerRating.Compute(CombatantFactory.BuildHeroStatSheet(TestSupport.Varyn(1), catalog));
            double highPower = PowerRating.Compute(CombatantFactory.BuildHeroStatSheet(TestSupport.Varyn(20), catalog));

            Assert.Greater(highPower, lowPower * 1.8d, "Twenty levels should feel like real progress.");
        }

        [Test]
        public void EquipmentRaisesPower()
        {
            ContentCatalog catalog = TestSupport.Catalog();
            HeroState hero = TestSupport.Varyn();

            double bare = PowerRating.Compute(CombatantFactory.BuildHeroStatSheet(hero, catalog));

            hero.Equip(new EquipmentInstance("i1", "vampiric_edge", EquipmentSlot.Weapon, Rarity.Legendary));
            double armed = PowerRating.Compute(CombatantFactory.BuildHeroStatSheet(hero, catalog));

            Assert.Greater(armed, bare);
        }

        [Test]
        public void EquipmentPassivesReachTheBattlefield()
        {
            ContentCatalog catalog = TestSupport.Catalog();
            HeroState hero = TestSupport.Varyn();
            hero.Equip(new EquipmentInstance("i1", "vampiric_edge", EquipmentSlot.Weapon, Rarity.Legendary));

            var battle = new BattleSimulation(catalog, new DeterministicRng(1UL));
            Combatant combatant = CombatantFactory.CreateHero(battle.NextCombatantId(), hero, catalog);

            Assert.Greater(combatant.Triggers.Count, 0, "Vampiric Edge's on-crit heal never reached the hero.");
            Assert.Greater(combatant.ConditionalAmps.Count, 0, "Vampiric Edge's unique damage bonus never reached the hero.");
        }

        [Test]
        public void PowerIsFormattedForTheHud()
        {
            Assert.AreEqual("1,284", PowerRating.Format(1284d));
            Assert.AreEqual("18.4K", PowerRating.Format(18400d));
        }
    }
}
