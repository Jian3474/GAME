using Riftborn.Core.Stats;

namespace Riftborn.Core.Content
{
    /// <summary>
    /// The vertical slice's content, defined in code.
    /// </summary>
    /// <remarks>
    /// Content lives here, not in ScriptableObjects, for one reason: this catalog has to build
    /// with no Unity present so the rules can be tested and simulated headlessly. The Unity
    /// authoring assets produce the *same* definition objects, so designers get an Inspector
    /// workflow without the test suite needing an editor.
    ///
    /// Numbers here are a first tuning pass aimed at the pacing targets in docs/MVP_SCOPE.md:
    /// a normal encounter should resolve in roughly 8-14 seconds, an elite in 20-30, the boss
    /// in 35-55, and a finished build should out-damage a fresh one by about 2.5x.
    /// </remarks>
    public static class StarterContent
    {
        // ---- Ids, so nothing depends on a magic string typed twice ----

        public const string HeroVaryn = "varyn";

        public const string EnemyRiftHusk = "rift_husk";
        public const string EnemyHuskRavager = "husk_ravager";
        public const string EnemyVoidStalker = "void_stalker";
        public const string EnemyRiftWarden = "rift_warden";
        public const string EnemyShadowClone = "shadow_clone";

        public const string StatusBleed = "bleed";
        public const string StatusVoidMark = "void_mark";
        public const string StatusMomentum = "momentum";
        public const string StatusEnrage = "enrage";
        public const string StatusStun = "stun";

        public const string AbilityUmbralEdge = "umbral_edge";
        public const string AbilityRend = "rend";
        public const string AbilityGravityCrush = "gravity_crush";

        public const string SkillPowerStrike = "power_strike";
        public const string SkillSwiftHands = "swift_hands";
        public const string SkillKeenEye = "keen_eye";
        public const string SkillCruelEdge = "cruel_edge";
        public const string SkillIronHide = "iron_hide";
        public const string SkillBloodEdge = "blood_edge";
        public const string SkillVampirism = "vampirism";
        public const string SkillHemorrhage = "hemorrhage";
        public const string SkillExecution = "execution";
        public const string SkillRiftMomentum = "rift_momentum";
        public const string SkillBloodExplosion = "blood_explosion";
        public const string SkillShadowClone = "shadow_clone";
        public const string SkillVoidSurge = "void_surge";
        public const string SkillUmbralAscension = "umbral_ascension";
        public const string SkillRiftReaper = "rift_reaper";

        public const string SynergyBloodReaper = "blood_reaper";

        public static readonly string[] NormalEnemyIds = { EnemyRiftHusk, EnemyHuskRavager };

        public static readonly string[] EliteEnemyIds = { EnemyVoidStalker };

        public static readonly string[] BossEnemyIds = { EnemyRiftWarden };

        /// <summary>Builds the full starter catalog.</summary>
        public static ContentCatalog Build()
        {
            var catalog = new ContentCatalog();

            AddStatuses(catalog);
            AddAbilities(catalog);
            AddHeroes(catalog);
            AddEnemies(catalog);
            AddRunSkills(catalog);
            AddSynergies(catalog);
            AddEquipment(catalog);

            return catalog;
        }

        // ---- Statuses ----

        private static void AddStatuses(ContentCatalog catalog)
        {
            catalog.Add(new StatusDefinition(StatusBleed, "Bleed")
            {
                Description = "Loses health over time. Stacks.",
                StackMode = StatusStackMode.Stack,
                MaxStacks = 8,
                Duration = 6f,
                TickInterval = 1f,
                TickScalesWithStacks = true,
                Flags = StatusFlags.Debuff,
                ColorHex = "#E4443C",
                IconId = "status_bleed",
                TickEffects = new[]
                {
                    EffectSpec.Damage(0.15f, DamageType.Physical, DamageTag.DamageOverTime, EffectTarget.Default, canCrit: false)
                }
            });

            catalog.Add(new StatusDefinition(StatusVoidMark, "Void Mark")
            {
                Description = "Marked. Takes 15% more damage.",
                StackMode = StatusStackMode.Refresh,
                Duration = 6f,
                Flags = StatusFlags.Debuff,
                ColorHex = "#A855F7",
                IconId = "status_void_mark",
                Modifiers = new[]
                {
                    // DamageTakenAmp has a base of 0, so it takes a Flat modifier: +0.15 is +15%.
                    StatModifier.Flat(StatType.DamageTakenAmp, 0.15f)
                }
            });

            catalog.Add(new StatusDefinition(StatusMomentum, "Momentum")
            {
                Description = "Attack speed increased.",
                StackMode = StatusStackMode.Stack,
                MaxStacks = 10,
                Duration = 12f,
                Flags = StatusFlags.Buff,
                ColorHex = "#3C8CE7",
                IconId = "status_momentum",
                Modifiers = new[]
                {
                    StatModifier.Percent(StatType.AttackSpeed, 0.08f)
                }
            });

            catalog.Add(new StatusDefinition(StatusEnrage, "Enrage")
            {
                Description = "Enraged. Attacks harder and faster.",
                StackMode = StatusStackMode.Refresh,
                Duration = 999f,
                Flags = StatusFlags.Buff,
                ColorHex = "#FF4D8D",
                IconId = "status_enrage",
                Modifiers = new[]
                {
                    StatModifier.Percent(StatType.Attack, 0.30f),
                    StatModifier.Percent(StatType.AttackSpeed, 0.40f)
                }
            });

            catalog.Add(new StatusDefinition(StatusStun, "Stunned")
            {
                Description = "Cannot act.",
                StackMode = StatusStackMode.Refresh,
                Duration = 0.9f,
                Flags = StatusFlags.Debuff | StatusFlags.Stun,
                ColorHex = "#F0A93B",
                IconId = "status_stun"
            });
        }

        // ---- Abilities ----

        private static void AddAbilities(ContentCatalog catalog)
        {
            catalog.Add(new AbilityDefinition(AbilityUmbralEdge, "Umbral Edge")
            {
                Description = "Tears through the weakest enemy for 240% Attack as Shadow damage and marks them.",
                Cooldown = 7f,
                InitialCooldown = 2.5f,
                Targeting = EffectTarget.LowestHealthEnemy,
                CastRecovery = 0.4f,
                ColorHex = "#A855F7",
                Effects = new[]
                {
                    EffectSpec.Damage(2.4f, DamageType.Shadow, DamageTag.Ability),
                    EffectSpec.Status(StatusVoidMark)
                }
            });

            catalog.Add(new AbilityDefinition(AbilityRend, "Rend")
            {
                Description = "A savage tear that leaves deep wounds.",
                Cooldown = 5.5f,
                InitialCooldown = 3f,
                Targeting = EffectTarget.LowestHealthEnemy,
                CastRecovery = 0.35f,
                ColorHex = "#E4443C",
                Effects = new[]
                {
                    EffectSpec.Damage(1.5f, DamageType.Physical, DamageTag.Ability),
                    EffectSpec.Status(StatusBleed, 2)
                }
            });

            catalog.Add(new AbilityDefinition(AbilityGravityCrush, "Gravity Crush")
            {
                Description = "Collapses space around every enemy, stunning the unlucky.",
                Cooldown = 8f,
                InitialCooldown = 4f,
                Targeting = EffectTarget.LowestHealthEnemy,
                CastRecovery = 0.6f,
                ColorHex = "#8B5CF6",
                Effects = new[]
                {
                    EffectSpec.Damage(1.7f, DamageType.Arcane, DamageTag.Ability | DamageTag.AreaOfEffect, EffectTarget.AllEnemies),
                    EffectSpec.Status(StatusStun, 1, EffectTarget.AllEnemies, chance: 0.5f)
                }
            });
        }

        // ---- Heroes ----

        private static void AddHeroes(ContentCatalog catalog)
        {
            catalog.Add(new HeroDefinition(HeroVaryn, "Varyn")
            {
                Title = "Void Assassin",
                Description =
                    "First through the rift and the only one who came back. Strikes from the seam " +
                    "between spaces: fast, precise, and gone before the wound registers.",
                Rarity = Rarity.Epic,
                ColorHex = "#A855F7",
                PortraitId = "hero_varyn",
                AbilityIds = new[] { AbilityUmbralEdge },
                BaseStats = new StatBlock()
                    .With(StatType.MaxHealth, 540f)
                    .With(StatType.Attack, 44f)
                    .With(StatType.Defense, 16f)
                    .With(StatType.AttackSpeed, 1.20f)
                    .With(StatType.CritChance, 0.24f)
                    .With(StatType.CritDamage, 1.80f)
                    .With(StatType.Dodge, 0.08f),
                GrowthPerLevel = new StatBlock()
                    .With(StatType.MaxHealth, 46f)
                    .With(StatType.Attack, 5.2f)
                    .With(StatType.Defense, 1.6f)
                    .With(StatType.CritChance, 0.002f)
            });
        }

        // ---- Enemies ----

        private static void AddEnemies(ContentCatalog catalog)
        {
            catalog.Add(new EnemyDefinition(EnemyRiftHusk, "Rift Husk")
            {
                Description = "What the rift leaves behind when it is done with a body.",
                Rank = CombatantRank.Normal,
                ColorHex = "#6B7280",
                ExperienceReward = 12,
                GoldReward = 7,
                BaseStats = new StatBlock()
                    .With(StatType.MaxHealth, 780f)
                    .With(StatType.Attack, 9f)
                    .With(StatType.Defense, 6f)
                    .With(StatType.AttackSpeed, 0.85f),
                GrowthPerLevel = new StatBlock()
                    .With(StatType.MaxHealth, 125f)
                    .With(StatType.Attack, 0.75f)
                    .With(StatType.Defense, 0.9f)
            });

            catalog.Add(new EnemyDefinition(EnemyHuskRavager, "Husk Ravager")
            {
                Description = "Faster than it has any right to be. Hits like it is owed something.",
                Rank = CombatantRank.Normal,
                ColorHex = "#8B5E3C",
                ExperienceReward = 14,
                GoldReward = 8,
                BaseStats = new StatBlock()
                    .With(StatType.MaxHealth, 560f)
                    .With(StatType.Attack, 8f)
                    .With(StatType.Defense, 3f)
                    .With(StatType.AttackSpeed, 1.20f),
                GrowthPerLevel = new StatBlock()
                    .With(StatType.MaxHealth, 90f)
                    .With(StatType.Attack, 0.68f)
                    .With(StatType.Defense, 0.45f)
            });

            catalog.Add(new EnemyDefinition(EnemyVoidStalker, "Void Stalker")
            {
                Description = "It has been following you since the second node.",
                Rank = CombatantRank.Elite,
                ColorHex = "#7C3AED",
                ExperienceReward = 48,
                GoldReward = 30,
                AbilityIds = new[] { AbilityRend },
                BaseStats = new StatBlock()
                    .With(StatType.MaxHealth, 1500f)
                    .With(StatType.Attack, 9f)
                    .With(StatType.Defense, 14f)
                    .With(StatType.AttackSpeed, 1.0f)
                    .With(StatType.CritChance, 0.10f),
                GrowthPerLevel = new StatBlock()
                    .With(StatType.MaxHealth, 240f)
                    .With(StatType.Attack, 0.92f)
                    .With(StatType.Defense, 2.1f)
            });

            catalog.Add(new EnemyDefinition(EnemyRiftWarden, "Warden of the First Rift")
            {
                Description = "It was a person once. It still remembers how to be angry.",
                Rank = CombatantRank.Boss,
                ColorHex = "#DC2626",
                ExperienceReward = 180,
                GoldReward = 120,
                AbilityIds = new[] { AbilityGravityCrush },
                BaseStats = new StatBlock()
                    .With(StatType.MaxHealth, 2450f)
                    .With(StatType.Attack, 17f)
                    .With(StatType.Defense, 22f)
                    // Slow and heavy on purpose: a boss hit should land as a visible chunk of the
                    // health bar, not as a stream of small numbers.
                    .With(StatType.AttackSpeed, 0.55f)
                    .With(StatType.CritChance, 0.08f),
                GrowthPerLevel = new StatBlock()
                    .With(StatType.MaxHealth, 392f)
                    .With(StatType.Attack, 1.4f)
                    .With(StatType.Defense, 3.3f),
                Triggers = new[]
                {
                    // A boss is a fight with phases, not a health bar with more zeroes.
                    // At a third health the Warden commits, and the player's build is tested
                    // against a real damage race rather than a slow grind.
                    new TriggeredEffectSpec
                    {
                        Trigger = TriggerKind.OnHealthBelow,
                        HealthThreshold = 0.35f,
                        OncePerBattle = true,
                        Label = "Enrage",
                        Effects = new[] { EffectSpec.Status(StatusEnrage, 1, EffectTarget.Self) }
                    }
                }
            });

            catalog.Add(new EnemyDefinition(EnemyShadowClone, "Shadow Clone")
            {
                Description = "A splinter of Varyn, held together for a few seconds at a time.",
                Rank = CombatantRank.Summon,
                ColorHex = "#C084FC",
                ExperienceReward = 0,
                GoldReward = 0,
                BaseStats = StatBlock.Empty
            });
        }

        // ---- Run skills ----

        private static void AddRunSkills(ContentCatalog catalog)
        {
            catalog.Add(new RunSkillDefinition(SkillPowerStrike, "Power Strike")
            {
                Description = "+30% Attack Damage.",
                Rarity = Rarity.Common,
                Tags = new[] { "power" },
                MaxStacks = 5,
                Modifiers = new[] { StatModifier.Percent(StatType.Attack, 0.30f) }
            });

            catalog.Add(new RunSkillDefinition(SkillSwiftHands, "Swift Hands")
            {
                Description = "+22% Attack Speed.",
                Rarity = Rarity.Common,
                Tags = new[] { "speed" },
                MaxStacks = 5,
                Modifiers = new[] { StatModifier.Percent(StatType.AttackSpeed, 0.22f) }
            });

            catalog.Add(new RunSkillDefinition(SkillKeenEye, "Keen Eye")
            {
                Description = "+14% Critical Chance.",
                Rarity = Rarity.Common,
                Tags = new[] { "crit" },
                MaxStacks = 4,
                Modifiers = new[] { StatModifier.Flat(StatType.CritChance, 0.14f) }
            });

            catalog.Add(new RunSkillDefinition(SkillCruelEdge, "Cruel Edge")
            {
                Description = "+30% Critical Damage.",
                Rarity = Rarity.Common,
                Tags = new[] { "crit" },
                MaxStacks = 4,
                Modifiers = new[] { StatModifier.Flat(StatType.CritDamage, 0.30f) }
            });

            catalog.Add(new RunSkillDefinition(SkillIronHide, "Iron Hide")
            {
                Description = "+18% Max Health and +12 Defense.",
                Rarity = Rarity.Common,
                Tags = new[] { "defense" },
                MaxStacks = 4,
                Modifiers = new[]
                {
                    StatModifier.Percent(StatType.MaxHealth, 0.18f),
                    StatModifier.Flat(StatType.Defense, 12f)
                }
            });

            catalog.Add(new RunSkillDefinition(SkillBloodEdge, "Blood Edge")
            {
                Description = "Attacks inflict Bleed.",
                Rarity = Rarity.Rare,
                Tags = new[] { "bleed", "blood" },
                MaxStacks = 2,
                Triggers = new[]
                {
                    new TriggeredEffectSpec
                    {
                        Trigger = TriggerKind.OnBasicAttackHit,
                        Label = "Blood Edge",
                        Effects = new[] { EffectSpec.Status(StatusBleed) }
                    }
                }
            });

            catalog.Add(new RunSkillDefinition(SkillVampirism, "Vampirism")
            {
                Description = "+7% Lifesteal.",
                Rarity = Rarity.Rare,
                Tags = new[] { "blood", "sustain" },
                MaxStacks = 3,
                Modifiers = new[] { StatModifier.Flat(StatType.Lifesteal, 0.07f) }
            });

            catalog.Add(new RunSkillDefinition(SkillHemorrhage, "Hemorrhage")
            {
                Description = "+60% damage from Bleed and other lingering wounds.",
                Rarity = Rarity.Rare,
                Tags = new[] { "bleed", "blood" },
                MaxStacks = 2,
                Modifiers = new[] { StatModifier.Flat(StatType.StatusDamage, 0.60f) }
            });

            catalog.Add(new RunSkillDefinition(SkillExecution, "Execution")
            {
                Description = "Enemies below 20% health take +120% damage.",
                Rarity = Rarity.Rare,
                Tags = new[] { "execute" },
                MaxStacks = 2,
                ConditionalAmps = new[]
                {
                    new ConditionalAmpSpec
                    {
                        Condition = AmpCondition.TargetHealthBelow,
                        Threshold = 0.20f,
                        AmpPercent = 1.20f,
                        Label = "Execution"
                    }
                }
            });

            catalog.Add(new RunSkillDefinition(SkillRiftMomentum, "Rift Momentum")
            {
                Description = "Kills grant stacking Attack Speed for the rest of the battle.",
                Rarity = Rarity.Rare,
                Tags = new[] { "speed" },
                MaxStacks = 1,
                Triggers = new[]
                {
                    new TriggeredEffectSpec
                    {
                        Trigger = TriggerKind.OnKill,
                        Label = "Rift Momentum",
                        Effects = new[] { EffectSpec.Status(StatusMomentum, 1, EffectTarget.Self) }
                    }
                }
            });

            catalog.Add(new RunSkillDefinition(SkillBloodExplosion, "Blood Explosion")
            {
                Description = "Bleeding enemies detonate on death, damaging everything nearby.",
                Rarity = Rarity.Epic,
                Tags = new[] { "bleed", "blood" },
                MaxStacks = 1,
                RequiresSkillIds = new[] { SkillBloodEdge },
                Triggers = new[]
                {
                    new TriggeredEffectSpec
                    {
                        Trigger = TriggerKind.OnKill,
                        RequiresTargetStatusId = StatusBleed,
                        Label = "Blood Explosion",
                        Effects = new[]
                        {
                            EffectSpec.Damage(
                                1.6f,
                                DamageType.Physical,
                                DamageTag.Triggered | DamageTag.AreaOfEffect,
                                EffectTarget.AllEnemies,
                                canCrit: false)
                        }
                    }
                }
            });

            catalog.Add(new RunSkillDefinition(SkillShadowClone, "Shadow Clone")
            {
                Description = "Critical hits may tear off a Shadow Clone that fights beside you.",
                Rarity = Rarity.Epic,
                Tags = new[] { "shadow", "summon" },
                MaxStacks = 2,
                Triggers = new[]
                {
                    new TriggeredEffectSpec
                    {
                        Trigger = TriggerKind.OnCrit,
                        Chance = 0.22f,
                        InternalCooldown = 3f,
                        Label = "Shadow Clone",
                        Effects = new[] { EffectSpec.Summon(EnemyShadowClone, 1, 6f, 0.45f) }
                    }
                }
            });

            catalog.Add(new RunSkillDefinition(SkillVoidSurge, "Void Surge")
            {
                Description = "Every 5 seconds, shadow erupts from you and strikes all enemies.",
                Rarity = Rarity.Epic,
                Tags = new[] { "shadow", "aoe" },
                MaxStacks = 1,
                Triggers = new[]
                {
                    new TriggeredEffectSpec
                    {
                        Trigger = TriggerKind.Periodic,
                        Interval = 5f,
                        Label = "Void Surge",
                        Effects = new[]
                        {
                            EffectSpec.Damage(
                                1.5f,
                                DamageType.Shadow,
                                DamageTag.Triggered | DamageTag.AreaOfEffect,
                                EffectTarget.AllEnemies)
                        }
                    }
                }
            });

            catalog.Add(new RunSkillDefinition(SkillUmbralAscension, "Umbral Ascension")
            {
                Description = "+30% Attack, +20% Attack Speed, and every 4th attack strikes twice.",
                Rarity = Rarity.Legendary,
                Tags = new[] { "power", "shadow" },
                MaxStacks = 1,
                MinEncounterIndex = 2,
                Modifiers = new[]
                {
                    StatModifier.Percent(StatType.Attack, 0.30f),
                    StatModifier.Percent(StatType.AttackSpeed, 0.20f)
                },
                Triggers = new[]
                {
                    new TriggeredEffectSpec
                    {
                        Trigger = TriggerKind.OnBasicAttackHit,
                        EveryNth = 4,
                        Label = "Umbral Ascension",
                        Effects = new[]
                        {
                            EffectSpec.Damage(1.0f, DamageType.Shadow, DamageTag.BasicAttack)
                        }
                    }
                }
            });

            catalog.Add(new RunSkillDefinition(SkillRiftReaper, "Rift Reaper")
            {
                Description = "+40% damage to enemies below half health. Kills reset your ability.",
                Rarity = Rarity.Legendary,
                Tags = new[] { "execute", "power" },
                MaxStacks = 1,
                MinEncounterIndex = 3,
                ConditionalAmps = new[]
                {
                    new ConditionalAmpSpec
                    {
                        Condition = AmpCondition.TargetHealthBelow,
                        Threshold = 0.50f,
                        AmpPercent = 0.40f,
                        Label = "Rift Reaper"
                    }
                },
                Triggers = new[]
                {
                    new TriggeredEffectSpec
                    {
                        Trigger = TriggerKind.OnKill,
                        Label = "Rift Reaper",
                        Effects = new[] { EffectSpec.ResetCooldowns() }
                    }
                }
            });
        }

        // ---- Synergies ----

        private static void AddSynergies(ContentCatalog catalog)
        {
            catalog.Add(new SynergyDefinition(SynergyBloodReaper, "Blood Reaper")
            {
                Description = "Three blood cards. Bleeds hit far harder and every wound feeds you.",
                Rarity = Rarity.Legendary,
                RequiredTag = "blood",
                RequiredTagCount = 3,
                ColorHex = "#E4443C",
                Modifiers = new[]
                {
                    StatModifier.Percent(StatType.Attack, 0.25f),
                    StatModifier.Flat(StatType.StatusDamage, 0.50f),
                    StatModifier.Flat(StatType.Lifesteal, 0.10f)
                }
            });
        }

        // ---- Equipment ----

        private static void AddEquipment(ContentCatalog catalog)
        {
            catalog.Add(new EquipmentDefinition("rift_iron_blade", "Rift Iron Blade", EquipmentSlot.Weapon)
            {
                Description = "Standard issue for people who did not expect to need a weapon.",
                Rarity = Rarity.Common,
                BaseStats = new StatBlock().With(StatType.Attack, 12f),
                StatsPerLevel = new StatBlock().With(StatType.Attack, 3f)
            });

            catalog.Add(new EquipmentDefinition("husk_plate", "Husk Plate", EquipmentSlot.Armor)
            {
                Description = "Scavenged carapace. Smells exactly as bad as it looks.",
                Rarity = Rarity.Common,
                BaseStats = new StatBlock()
                    .With(StatType.MaxHealth, 80f)
                    .With(StatType.Defense, 10f),
                StatsPerLevel = new StatBlock()
                    .With(StatType.MaxHealth, 22f)
                    .With(StatType.Defense, 2.5f)
            });

            catalog.Add(new EquipmentDefinition("shadowstep_boots", "Shadowstep Boots", EquipmentSlot.Boots)
            {
                Description = "You arrive slightly before you leave.",
                Rarity = Rarity.Rare,
                BaseStats = new StatBlock()
                    .With(StatType.AttackSpeed, 0.08f)
                    .With(StatType.Dodge, 0.04f),
                StatsPerLevel = new StatBlock().With(StatType.AttackSpeed, 0.015f)
            });

            // The template for what high rarity should mean: this weapon changes how a run is
            // played, not just how large the numbers are.
            catalog.Add(new EquipmentDefinition("vampiric_edge", "Vampiric Edge", EquipmentSlot.Weapon)
            {
                Description = "It drinks first and asks afterwards.",
                Rarity = Rarity.Legendary,
                PassiveText = "Critical hits restore health.",
                UniqueText = "Below 30% health, deal 35% more damage.",
                BaseStats = new StatBlock()
                    .With(StatType.Attack, 38f)
                    .With(StatType.CritChance, 0.07f),
                StatsPerLevel = new StatBlock().With(StatType.Attack, 7f),
                Triggers = new[]
                {
                    new TriggeredEffectSpec
                    {
                        Trigger = TriggerKind.OnCrit,
                        InternalCooldown = 0.5f,
                        Label = "Vampiric Edge",
                        Effects = new[] { EffectSpec.Heal(0.025f) }
                    }
                },
                ConditionalAmps = new[]
                {
                    new ConditionalAmpSpec
                    {
                        Condition = AmpCondition.SelfHealthBelow,
                        Threshold = 0.30f,
                        AmpPercent = 0.35f,
                        Label = "Blood Frenzy"
                    }
                }
            });
        }
    }
}
