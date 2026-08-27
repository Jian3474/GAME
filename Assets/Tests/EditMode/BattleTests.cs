using NUnit.Framework;
using Riftborn.Core.Combat;
using Riftborn.Core.Content;
using Riftborn.Core.Foundation;
using Riftborn.Core.Progression;
using Riftborn.Core.Stats;

namespace Riftborn.Tests
{
    [TestFixture]
    public class AutoBattleTests
    {
        private ContentCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = TestSupport.Catalog();
        }

        [Test]
        public void VarynDefeatsARiftHusk()
        {
            BattleSimulation battle = TestSupport.Battle(_catalog, TestSupport.Varyn(), StarterContent.EnemyRiftHusk);
            BattleResult result = battle.RunToCompletion();

            Assert.IsTrue(result.IsVictory, "Varyn must clear the opening encounter at level 1.");
            Assert.Greater(result.Duration, 0f);
            Assert.Greater(result.DamageDealt, 0f);
            Assert.AreEqual(1, result.Kills);
        }

        [Test]
        public void OpeningEncounterLandsInsideThePacingTarget()
        {
            BattleSimulation battle = TestSupport.Battle(_catalog, TestSupport.Varyn(), StarterContent.EnemyRiftHusk);
            BattleResult result = battle.RunToCompletion();

            // docs/MVP_SCOPE.md: a decision at least every 25 seconds. A first fight that runs
            // long makes the loop drag before the player has any build to enjoy.
            Assert.Greater(result.Duration, 3f, "Encounter resolves too fast to read.");
            Assert.Less(result.Duration, 20f, "Opening encounter is too slow for the target loop pacing.");
        }

        [Test]
        public void HeroTakesDamageAndEnemyDies()
        {
            BattleSimulation battle = TestSupport.Battle(_catalog, TestSupport.Varyn(), StarterContent.EnemyRiftHusk);
            float startingHealth = battle.Hero.Health;

            battle.RunToCompletion();

            Assert.Less(battle.Hero.Health, startingHealth, "The opening fight should cost something.");
            Assert.Greater(battle.Hero.Health, 0f);
            Assert.IsFalse(battle.Enemies[0].IsAlive);
        }

        [Test]
        public void SameSeedProducesIdenticalBattles()
        {
            BattleResult first = TestSupport.Battle(_catalog, TestSupport.Varyn(), StarterContent.EnemyVoidStalker, 3, 4242UL)
                .RunToCompletion();
            BattleResult second = TestSupport.Battle(_catalog, TestSupport.Varyn(), StarterContent.EnemyVoidStalker, 3, 4242UL)
                .RunToCompletion();

            Assert.AreEqual(first.Ticks, second.Ticks, "Determinism is what makes replays and offline simulation possible.");
            Assert.AreEqual((double)first.DamageDealt, second.DamageDealt, 0.001d);
            Assert.AreEqual((double)first.HeroHealthRemaining, second.HeroHealthRemaining, 0.001d);
        }

        [Test]
        public void FrameRateDoesNotChangeTheOutcome()
        {
            BattleSimulation coarse = TestSupport.Battle(_catalog, TestSupport.Varyn(), StarterContent.EnemyVoidStalker, 2, 777UL);
            coarse.Start();
            for (int i = 0; i < 400 && coarse.State == BattleState.Running; i++)
            {
                coarse.Advance(1f / 30f);
            }

            BattleSimulation fine = TestSupport.Battle(_catalog, TestSupport.Varyn(), StarterContent.EnemyVoidStalker, 2, 777UL);
            fine.Start();
            for (int i = 0; i < 1600 && fine.State == BattleState.Running; i++)
            {
                fine.Advance(1f / 120f);
            }

            Assert.AreEqual(coarse.TickCount, fine.TickCount, "30 fps and 120 fps must simulate the same battle.");
            Assert.AreEqual((double)coarse.DamageDealtByPlayers, fine.DamageDealtByPlayers, 0.001d);
        }

        [Test]
        public void HeroLosesToAnOverleveledBoss()
        {
            BattleSimulation battle = TestSupport.Battle(_catalog, TestSupport.Varyn(), StarterContent.EnemyRiftWarden, 30);
            BattleResult result = battle.RunToCompletion();

            Assert.IsFalse(result.IsVictory, "A level 1 hero must not beat a level 30 boss.");
        }

        [Test]
        public void BattleAlwaysTerminates()
        {
            // Two combatants that cannot meaningfully hurt each other must still resolve,
            // otherwise an idle simulation could spin forever on a bad matchup.
            var battle = new BattleSimulation(_catalog, new DeterministicRng(1UL));

            Combatant hero = CombatantFactory.CreateHero(battle.NextCombatantId(), TestSupport.Varyn(), _catalog);
            hero.Stats.AddModifier(StatModifier.Flat(StatType.Defense, 500000f), this);
            battle.Add(hero);

            Combatant enemy = CombatantFactory.CreateEnemy(
                battle.NextCombatantId(),
                _catalog.GetEnemy(StarterContent.EnemyRiftHusk),
                1,
                _catalog);
            enemy.Stats.AddModifier(StatModifier.Flat(StatType.Defense, 500000f), this);
            enemy.Stats.AddModifier(StatModifier.Percent(StatType.MaxHealth, 400f), this);
            enemy.RestoreToFull();
            battle.Add(enemy);

            BattleResult result = battle.RunToCompletion();

            Assert.AreEqual(BattleState.Finished, battle.State);
            Assert.IsTrue(
                result.Outcome == BattleOutcome.Timeout || result.Outcome == BattleOutcome.Victory,
                "A stalemate must time out rather than hang.");
        }

        [Test]
        public void AbilityFiresAndIsReportedToThePresentationLayer()
        {
            var sink = new RecordingBattleEventSink();
            BattleSimulation battle = TestSupport.Battle(
                _catalog,
                TestSupport.Varyn(),
                StarterContent.EnemyVoidStalker,
                2,
                TestSupport.DefaultSeed,
                sink: sink);

            battle.RunToCompletion();

            Assert.Greater(sink.CountOf(BattleEventType.AbilityCast), 0, "Umbral Edge never fired.");
            Assert.Greater(sink.CountOf(BattleEventType.BasicAttack), 0);
            Assert.Greater(sink.CountOf(BattleEventType.Damage), 0);
            Assert.AreEqual(1, sink.CountOf(BattleEventType.BattleStart));
            Assert.AreEqual(1, sink.CountOf(BattleEventType.BattleEnd));
        }

        [Test]
        public void VoidMarkFromUmbralEdgeIncreasesDamageTaken()
        {
            BattleSimulation battle = TestSupport.Battle(_catalog, TestSupport.Varyn(), StarterContent.EnemyRiftWarden, 1);
            battle.Start();

            Combatant boss = battle.Enemies[0];
            Assert.IsFalse(boss.HasStatus(StarterContent.StatusVoidMark));

            for (int i = 0; i < 80 && battle.State == BattleState.Running; i++)
            {
                battle.Tick();
            }

            Assert.IsTrue(boss.HasStatus(StarterContent.StatusVoidMark), "Umbral Edge should have marked the boss by now.");
            Assert.AreEqual(0.15d, boss.Stats.Get(StatType.DamageTakenAmp), 0.001d);
        }

        [Test]
        public void BossEnragesWhenLowOnHealth()
        {
            BattleSimulation battle = TestSupport.Battle(_catalog, TestSupport.Varyn(20), StarterContent.EnemyRiftWarden, 1);
            battle.Start();

            Combatant boss = battle.Enemies[0];
            float baseAttackSpeed = boss.Stats.Get(StatType.AttackSpeed);

            while (battle.State == BattleState.Running && boss.HealthFraction > 0.30f)
            {
                battle.Tick();
            }

            Assert.IsTrue(boss.HasStatus(StarterContent.StatusEnrage), "The Warden must have a second phase, not just a longer bar.");
            Assert.Greater(boss.Stats.Get(StatType.AttackSpeed), baseAttackSpeed);
        }
    }

    [TestFixture]
    public class DamagePipelineTests
    {
        private ContentCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = TestSupport.Catalog();
        }

        [Test]
        public void DefenseReducesDamage()
        {
            float soft = SingleHitDamage(defense: 0f);
            float armoured = SingleHitDamage(defense: 220f);

            Assert.Less(armoured, soft);
            // 220 defence against a curve constant of 220 is exactly half mitigation.
            Assert.AreEqual(soft * 0.5f, armoured, soft * 0.02f);
        }

        [Test]
        public void MitigationCanNeverFullyNegateAHit()
        {
            float damage = SingleHitDamage(defense: 10_000_000f);
            Assert.Greater(damage, 0f, "A landed hit must always show a number.");
        }

        [Test]
        public void ExecutionAmpAppliesOnlyBelowTheThreshold()
        {
            var amp = new ConditionalAmpSpec
            {
                Condition = AmpCondition.TargetHealthBelow,
                Threshold = 0.20f,
                AmpPercent = 1.20f
            };

            var battle = new BattleSimulation(_catalog, new DeterministicRng(1UL));
            Combatant attacker = MakeDummy(battle, Team.Player, attack: 100f);
            Combatant target = MakeDummy(battle, Team.Enemy, maxHealth: 1000f);

            Assert.IsFalse(DamageCalculator.Matches(amp, attacker, target, DamageTag.BasicAttack));

            target.SetHealth(150f);
            Assert.IsTrue(DamageCalculator.Matches(amp, attacker, target, DamageTag.BasicAttack));
        }

        [Test]
        public void TagRequirementGatesAnAmp()
        {
            var amp = new ConditionalAmpSpec
            {
                Condition = AmpCondition.Always,
                RequiredTags = DamageTag.Ability,
                AmpPercent = 0.5f
            };

            var battle = new BattleSimulation(_catalog, new DeterministicRng(1UL));
            Combatant attacker = MakeDummy(battle, Team.Player);
            Combatant target = MakeDummy(battle, Team.Enemy);

            Assert.IsTrue(DamageCalculator.Matches(amp, attacker, target, DamageTag.Ability));
            Assert.IsFalse(DamageCalculator.Matches(amp, attacker, target, DamageTag.BasicAttack));
        }

        [Test]
        public void TrueDamageIgnoresDefense()
        {
            float physical = SingleHitDamage(defense: 500f, damageType: DamageType.Physical);
            float trueDamage = SingleHitDamage(defense: 500f, damageType: DamageType.True);

            Assert.Greater(trueDamage, physical * 2f);
        }

        [Test]
        public void ShieldsAbsorbBeforeHealth()
        {
            var battle = new BattleSimulation(_catalog, new DeterministicRng(1UL));
            Combatant attacker = MakeDummy(battle, Team.Player, attack: 100f);
            Combatant target = MakeDummy(battle, Team.Enemy, maxHealth: 1000f);
            target.GrantShield(400f, 10f, 0f);

            var packet = new DamagePacket(attacker, target, 300f, DamageType.True, DamageTag.Ability, canCrit: false);
            DamageResult result = battle.ApplyDamage(in packet);

            Assert.AreEqual(300d, result.AbsorbedByShield, 0.5d);
            Assert.AreEqual(1000d, target.Health, 0.5d, "Health must not drop while a shield still holds.");
            Assert.AreEqual(100d, target.Shield, 0.5d);
        }

        private float SingleHitDamage(float defense, DamageType damageType = DamageType.Physical)
        {
            var battle = new BattleSimulation(_catalog, new DeterministicRng(1UL));
            Combatant attacker = MakeDummy(battle, Team.Player, attack: 100f);
            Combatant target = MakeDummy(battle, Team.Enemy, maxHealth: 1_000_000f, defense: defense);

            var packet = new DamagePacket(attacker, target, 100f, damageType, DamageTag.BasicAttack, canCrit: false);
            return DamageCalculator.Compute(new BattleContext(battle, _catalog, new DeterministicRng(1UL), null), in packet).Amount;
        }

        private static Combatant MakeDummy(
            BattleSimulation battle,
            Team team,
            float attack = 100f,
            float maxHealth = 1000f,
            float defense = 0f)
        {
            var combatant = new Combatant(battle.NextCombatantId(), "dummy", "Dummy", team, CombatantRank.Normal);
            combatant.Stats.SetBase(StatType.Attack, attack);
            combatant.Stats.SetBase(StatType.MaxHealth, maxHealth);
            combatant.Stats.SetBase(StatType.Defense, defense);
            combatant.Stats.SetBase(StatType.CritChance, 0f);
            combatant.RestoreToFull();
            battle.Add(combatant);
            return combatant;
        }
    }
}
