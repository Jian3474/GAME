using NUnit.Framework;
using Riftborn.Core.Combat;
using Riftborn.Core.Content;
using Riftborn.Core.Run;
using Riftborn.Core.Stats;

namespace Riftborn.Tests
{
    /// <summary>
    /// Proves the promise of the loop: a card the player picks measurably changes the next fight.
    /// If any of these go quiet, the roguelike layer is decoration.
    /// </summary>
    [TestFixture]
    public class RunSkillEffectTests
    {
        private ContentCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = TestSupport.Catalog();
        }

        [Test]
        public void PowerStrikeRaisesAttack()
        {
            float without = AttackWith();
            float with = AttackWith(StarterContent.SkillPowerStrike);

            Assert.AreEqual(without * 1.30f, with, 0.01f, "Power Strike must deliver the +30% it advertises.");
        }

        [Test]
        public void PowerStrikeStacksAdditively()
        {
            float baseline = AttackWith();
            float twice = AttackWith(StarterContent.SkillPowerStrike, StarterContent.SkillPowerStrike);

            // Two stacks of +30% is +60%, not +69%. Additive stacking keeps late runs sane.
            Assert.AreEqual(baseline * 1.60f, twice, 0.01f);
        }

        [Test]
        public void SwiftHandsRaisesAttackSpeed()
        {
            BattleSimulation plain = TestSupport.Battle(_catalog, TestSupport.Varyn(), StarterContent.EnemyRiftHusk);
            BattleSimulation fast = TestSupport.Battle(
                _catalog,
                TestSupport.Varyn(),
                StarterContent.EnemyRiftHusk,
                loadout: TestSupport.LoadoutWith(_catalog, StarterContent.SkillSwiftHands));

            Assert.Greater(
                fast.Hero.Stats.Get(StatType.AttackSpeed),
                plain.Hero.Stats.Get(StatType.AttackSpeed));
        }

        [Test]
        public void BloodEdgeMakesBasicAttacksInflictBleed()
        {
            BattleSimulation battle = TestSupport.Battle(
                _catalog,
                TestSupport.Varyn(),
                StarterContent.EnemyVoidStalker,
                loadout: TestSupport.LoadoutWith(_catalog, StarterContent.SkillBloodEdge));

            battle.Start();
            Combatant enemy = battle.Enemies[0];

            for (int i = 0; i < 60 && battle.State == BattleState.Running; i++)
            {
                battle.Tick();
            }

            Assert.IsTrue(enemy.HasStatus(StarterContent.StatusBleed), "Blood Edge never applied Bleed.");
            Assert.Greater(enemy.StatusStacks(StarterContent.StatusBleed), 0);
        }

        [Test]
        public void BleedActuallyDealsDamageOverTime()
        {
            // Isolated on purpose: the attacker is given the slowest legal attack speed so that
            // over the sampled window Bleed is the only thing that can move the health bar.
            var battle = new BattleSimulation(_catalog, new Core.Foundation.DeterministicRng(1UL));

            Combatant attacker = CombatantFactory.CreateHero(battle.NextCombatantId(), TestSupport.Varyn(), _catalog);
            attacker.Stats.SetBase(StatType.AttackSpeed, 0.1f);
            attacker.FindAbility(StarterContent.AbilityUmbralEdge).PutOnCooldown(0f);
            battle.Add(attacker);

            Combatant victim = CombatantFactory.CreateEnemy(
                battle.NextCombatantId(),
                _catalog.GetEnemy(StarterContent.EnemyRiftWarden),
                1,
                _catalog);
            battle.Add(victim);

            battle.Start();
            battle.ApplyStatusEffect(attacker, victim, _catalog.GetStatus(StarterContent.StatusBleed), 3, -1f);

            float before = victim.Health;

            // 1.05 seconds: exactly one bleed tick, no basic attack (interval is 10 seconds).
            for (int i = 0; i < 21; i++)
            {
                battle.Tick();
            }

            float lost = before - victim.Health;
            Assert.Greater(lost, 0f, "Bleed must tick damage on its own.");

            // 3 stacks x 15% of a snapshotted 44 Attack, mitigated by the boss's defence.
            Assert.Greater(lost, 5f, "Bleed tick is too small to be worth a card.");
        }

        [Test]
        public void BleedSnapshotsTheApplierStrength()
        {
            var battle = new BattleSimulation(_catalog, new Core.Foundation.DeterministicRng(1UL));

            Combatant attacker = CombatantFactory.CreateHero(battle.NextCombatantId(), TestSupport.Varyn(), _catalog);
            attacker.Stats.SetBase(StatType.AttackSpeed, 0.1f);
            battle.Add(attacker);

            Combatant victim = CombatantFactory.CreateEnemy(
                battle.NextCombatantId(),
                _catalog.GetEnemy(StarterContent.EnemyRiftWarden),
                1,
                _catalog);
            battle.Add(victim);

            battle.Start();
            battle.ApplyStatusEffect(attacker, victim, _catalog.GetStatus(StarterContent.StatusBleed), 1, -1f);

            StatusRuntime bleed = victim.FindStatus(StarterContent.StatusBleed);
            Assert.IsNotNull(bleed);

            float snapshot = bleed.SnapshotAttack;

            // Losing Attack after application must not retroactively weaken the wound.
            attacker.Stats.SetBase(StatType.Attack, 1f);
            Assert.AreEqual(snapshot, bleed.SnapshotAttack, 0.001d);
        }

        [Test]
        public void HemorrhageAmplifiesBleedButNotBasicAttacks()
        {
            // StatusDamage is tagged to damage-over-time only; a bleed build should not
            // accidentally become a general damage buff.
            Combatant hero = HeroWith(StarterContent.SkillHemorrhage);
            Assert.AreEqual(0.60d, hero.Stats.Get(StatType.StatusDamage), 0.001d);
            Assert.AreEqual(0.0d, hero.Stats.Get(StatType.DamageAmp), 0.001d);
        }

        [Test]
        public void ExecutionOnlyAmplifiesWoundedTargets()
        {
            Combatant hero = HeroWith(StarterContent.SkillExecution);
            var battle = new BattleSimulation(_catalog, new Core.Foundation.DeterministicRng(1UL));

            Combatant target = CombatantFactory.CreateEnemy(
                battle.NextCombatantId(),
                _catalog.GetEnemy(StarterContent.EnemyRiftWarden),
                1,
                _catalog);

            ConditionalAmpSpec amp = hero.ConditionalAmps[0];

            Assert.IsFalse(DamageCalculator.Matches(amp, hero, target, DamageTag.BasicAttack), "Healthy target must not be executed.");

            target.SetHealth(target.MaxHealth * 0.10f);
            Assert.IsTrue(DamageCalculator.Matches(amp, hero, target, DamageTag.BasicAttack));
        }

        [Test]
        public void VampirismHealsTheHeroDuringCombat()
        {
            BattleSimulation battle = TestSupport.Battle(
                _catalog,
                TestSupport.Varyn(),
                StarterContent.EnemyRiftWarden,
                loadout: TestSupport.LoadoutWith(_catalog, StarterContent.SkillVampirism));

            battle.Start();
            battle.Hero.SetHealth(battle.Hero.MaxHealth * 0.5f);
            float before = battle.Hero.Health;

            for (int i = 0; i < 40 && battle.State == BattleState.Running; i++)
            {
                battle.Tick();
            }

            // The boss is hitting back, so this asserts the hero is not simply losing ground:
            // with lifesteal the net swing over 2 seconds must beat the no-lifesteal case.
            BattleSimulation control = TestSupport.Battle(_catalog, TestSupport.Varyn(), StarterContent.EnemyRiftWarden);
            control.Start();
            control.Hero.SetHealth(control.Hero.MaxHealth * 0.5f);
            float controlBefore = control.Hero.Health;
            for (int i = 0; i < 40 && control.State == BattleState.Running; i++)
            {
                control.Tick();
            }

            float withLifesteal = battle.Hero.Health - before;
            float withoutLifesteal = control.Hero.Health - controlBefore;

            Assert.Greater(withLifesteal, withoutLifesteal, "Vampirism must change the health race.");
        }

        [Test]
        public void ShadowCloneSummonsAnAlly()
        {
            var loadout = TestSupport.LoadoutWith(
                _catalog,
                StarterContent.SkillShadowClone,
                StarterContent.SkillKeenEye,
                StarterContent.SkillKeenEye,
                StarterContent.SkillKeenEye);

            bool summoned = false;
            for (ulong seed = 1; seed <= 20 && !summoned; seed++)
            {
                var sink = new RecordingBattleEventSink();
                BattleSimulation battle = TestSupport.Battle(
                    _catalog,
                    TestSupport.Varyn(),
                    StarterContent.EnemyRiftWarden,
                    seed: seed,
                    loadout: loadout,
                    sink: sink);

                battle.RunToCompletion();
                summoned = sink.CountOf(BattleEventType.Summon) > 0;
            }

            Assert.IsTrue(summoned, "Shadow Clone never produced a summon across 20 seeds.");
        }

        [Test]
        public void VoidSurgeFiresOnItsOwnSchedule()
        {
            var sink = new RecordingBattleEventSink();
            BattleSimulation battle = TestSupport.Battle(
                _catalog,
                TestSupport.Varyn(),
                StarterContent.EnemyRiftWarden,
                loadout: TestSupport.LoadoutWith(_catalog, StarterContent.SkillVoidSurge),
                sink: sink);

            battle.Start();
            for (int i = 0; i < 220 && battle.State == BattleState.Running; i++)
            {
                battle.Tick();
            }

            int shadowHits = 0;
            for (int i = 0; i < sink.Events.Count; i++)
            {
                BattleEvent battleEvent = sink.Events[i];
                if (battleEvent.Type == BattleEventType.Damage && battleEvent.DamageType == DamageType.Shadow)
                {
                    shadowHits++;
                }
            }

            // 11 seconds of battle at a 5 second interval: at least two pulses, plus Umbral Edge.
            Assert.GreaterOrEqual(shadowHits, 2, "Void Surge did not fire on schedule.");
        }

        [Test]
        public void UmbralAscensionAddsAnExtraStrikeEveryFourthAttack()
        {
            var plain = new RecordingBattleEventSink();
            BattleSimulation control = TestSupport.Battle(
                _catalog, TestSupport.Varyn(), StarterContent.EnemyRiftWarden, sink: plain);
            control.Start();
            for (int i = 0; i < 200 && control.State == BattleState.Running; i++)
            {
                control.Tick();
            }

            var boosted = new RecordingBattleEventSink();
            BattleSimulation battle = TestSupport.Battle(
                _catalog,
                TestSupport.Varyn(),
                StarterContent.EnemyRiftWarden,
                loadout: TestSupport.LoadoutWith(_catalog, StarterContent.SkillUmbralAscension),
                sink: boosted);
            battle.Start();
            for (int i = 0; i < 200 && battle.State == BattleState.Running; i++)
            {
                battle.Tick();
            }

            Assert.Greater(
                boosted.CountOf(BattleEventType.Damage),
                plain.CountOf(BattleEventType.Damage),
                "The every-4th-attack rider produced no additional hits.");
        }

        [Test]
        public void RiftMomentumStacksAttackSpeedOnKills()
        {
            BattleSimulation battle = TestSupport.Battle(
                _catalog,
                TestSupport.Varyn(),
                StarterContent.EnemyRiftHusk,
                loadout: TestSupport.LoadoutWith(_catalog, StarterContent.SkillRiftMomentum),
                enemyCount: 3);

            battle.Start();
            float baseSpeed = battle.Hero.Stats.Get(StatType.AttackSpeed);

            while (battle.State == BattleState.Running)
            {
                battle.Tick();
            }

            Assert.IsTrue(battle.Hero.HasStatus(StarterContent.StatusMomentum), "Kills should have granted Momentum.");
            Assert.Greater(battle.Hero.Stats.Get(StatType.AttackSpeed), baseSpeed);
        }

        [Test]
        public void BloodExplosionOnlyDetonatesBleedingVictims()
        {
            // The gate matters: without it the card would quietly become a free area nuke on
            // every kill, which is a different (and much stronger) card than the one described.
            Assert.AreEqual(0d, DetonationDamage(applyBleed: false), 0.001d, "Blood Explosion fired on a victim with no Bleed.");
            Assert.Greater(DetonationDamage(applyBleed: true), 0f, "Blood Explosion never fired on a bleeding victim.");
        }

        /// <summary>
        /// Kills one of two enemies and reports how much collateral damage the survivor took.
        /// </summary>
        private float DetonationDamage(bool applyBleed)
        {
            var battle = new BattleSimulation(_catalog, new Core.Foundation.DeterministicRng(1UL));

            Combatant hero = CombatantFactory.CreateHero(battle.NextCombatantId(), TestSupport.Varyn(), _catalog);
            TestSupport.LoadoutWith(_catalog, StarterContent.SkillBloodEdge, StarterContent.SkillBloodExplosion)
                .ApplyTo(hero, _catalog);
            hero.RestoreToFull();
            battle.Add(hero);

            EnemyDefinition definition = _catalog.GetEnemy(StarterContent.EnemyRiftHusk);
            Combatant victim = CombatantFactory.CreateEnemy(battle.NextCombatantId(), definition, 1, _catalog);
            Combatant bystander = CombatantFactory.CreateEnemy(battle.NextCombatantId(), definition, 1, _catalog);
            battle.Add(victim);
            battle.Add(bystander);

            battle.Start();

            if (applyBleed)
            {
                battle.ApplyStatusEffect(hero, victim, _catalog.GetStatus(StarterContent.StatusBleed), 1, -1f);
            }

            float bystanderHealthBefore = bystander.Health;

            var lethal = new DamagePacket(
                hero,
                victim,
                victim.Health * 10f,
                DamageType.True,
                DamageTag.Ability,
                canCrit: false,
                "Test");

            battle.ApplyDamage(in lethal);

            Assert.IsFalse(victim.IsAlive, "Test setup failed to kill the victim.");
            return bystanderHealthBefore - bystander.Health;
        }

        [Test]
        public void ThreeBloodCardsActivateTheBloodReaperSynergy()
        {
            var loadout = new RunLoadout();
            SynergyDefinition announced = null;
            loadout.SynergyActivated += definition => announced = definition;

            loadout.Add(_catalog.GetRunSkill(StarterContent.SkillBloodEdge), _catalog);
            Assert.AreEqual(0, loadout.ActiveSynergies.Count);

            loadout.Add(_catalog.GetRunSkill(StarterContent.SkillVampirism), _catalog);
            Assert.AreEqual(0, loadout.ActiveSynergies.Count, "Two blood cards must not be enough.");

            loadout.Add(_catalog.GetRunSkill(StarterContent.SkillHemorrhage), _catalog);

            Assert.AreEqual(1, loadout.ActiveSynergies.Count, "Blood Reaper should have activated.");
            Assert.IsNotNull(announced, "The UI needs an event to celebrate the synergy.");
            Assert.AreEqual(StarterContent.SynergyBloodReaper, loadout.ActiveSynergies[0].Id);
        }

        [Test]
        public void ActiveSynergyContributesRealStats()
        {
            Combatant withoutSynergy = HeroWith(StarterContent.SkillBloodEdge, StarterContent.SkillVampirism);
            Combatant withSynergy = HeroWith(
                StarterContent.SkillBloodEdge,
                StarterContent.SkillVampirism,
                StarterContent.SkillHemorrhage);

            Assert.Greater(
                withSynergy.Stats.Get(StatType.Attack),
                withoutSynergy.Stats.Get(StatType.Attack) * 1.2f,
                "Blood Reaper's +25% Attack never reached the hero.");

            Assert.Greater(
                withSynergy.Stats.Get(StatType.Lifesteal),
                withoutSynergy.Stats.Get(StatType.Lifesteal),
                "Blood Reaper's lifesteal never reached the hero.");
        }

        private float AttackWith(params string[] skillIds)
        {
            return HeroWith(skillIds).Stats.Get(StatType.Attack);
        }

        private Combatant HeroWith(params string[] skillIds)
        {
            var battle = new BattleSimulation(_catalog, new Core.Foundation.DeterministicRng(1UL));
            Combatant hero = CombatantFactory.CreateHero(battle.NextCombatantId(), TestSupport.Varyn(), _catalog);
            TestSupport.LoadoutWith(_catalog, skillIds).ApplyTo(hero, _catalog);
            hero.RestoreToFull();
            return hero;
        }
    }
}
