using System;
using System.Collections.Generic;
using Riftborn.Core.Combat;
using Riftborn.Core.Content;
using Riftborn.Core.Foundation;
using Riftborn.Core.Progression;
using Riftborn.Core.Run;
using Riftborn.Core.Stats;

namespace Riftborn.CoreTests
{
    /// <summary>
    /// Simulates many complete runs headlessly and reports the numbers that decide whether the
    /// loop works: encounter pacing, clear rate, and how much stronger a finished build is.
    /// </summary>
    /// <remarks>
    /// This exists because balance guesses are worthless. Every tuning change to
    /// <see cref="StarterContent"/> should be validated here before it is committed, and the
    /// targets it prints come straight from docs/MVP_SCOPE.md.
    ///
    /// It is only possible because the rules layer has no Unity dependency — a thousand runs
    /// resolve in under a second in a console process.
    /// </remarks>
    public static class BalanceProbe
    {
        private const int DefaultRuns = 400;

        public static void Run(int runCount = DefaultRuns, bool verbose = false)
        {
            Console.WriteLine("RIFTBORN — balance probe (" + runCount + " runs per strategy)");
            Console.WriteLine(new string('=', 76));

            // Two players, same content. Random picks are the floor; a player who actually reads
            // the cards is the ceiling. A loop is only healthy when both land inside the target
            // band — if only the synergy-seeker clears, the game is punishing rather than deep.
            Measure(runCount, verbose, synergySeeking: false);
            Console.WriteLine();
            Measure(runCount, verbose, synergySeeking: true);
        }

        private static void Measure(int runCount, bool verbose, bool synergySeeking)
        {
            ContentCatalog catalog = StarterContent.Build();

            Console.WriteLine(new string('-', 76));
            Console.WriteLine(synergySeeking ? "STRATEGY: synergy-seeking player" : "STRATEGY: random picks");
            Console.WriteLine(new string('-', 76));

            var durations = new Dictionary<EncounterKind, List<float>>
            {
                { EncounterKind.NormalBattle, new List<float>() },
                { EncounterKind.EliteBattle, new List<float>() },
                { EncounterKind.Boss, new List<float>() }
            };

            int cleared = 0;
            var failedAt = new int[16];
            var firstEncounterDps = new List<float>();
            var lastEncounterDps = new List<float>();
            var bossEntryHealth = new List<float>();
            var cardsTaken = new Dictionary<string, int>(StringComparer.Ordinal);
            var synergyHits = 0;

            for (ulong seed = 1; seed <= (ulong)runCount; seed++)
            {
                var heroState = new HeroState(StarterContent.HeroVaryn);
                var random = new RunRandom(seed);
                var source = new LinearEncounterSource(
                    LinearEncounterSource.DefaultPattern,
                    StarterContent.NormalEnemyIds,
                    StarterContent.EliteEnemyIds,
                    StarterContent.BossEnemyIds,
                    random.Map);

                var run = new RunController(catalog, heroState, source, random);
                run.Start();

                int guard = 0;
                while (!run.IsOver && guard++ < 64)
                {
                    if (run.Phase == RunPhase.EncounterReady)
                    {
                        EncounterKind kind = run.CurrentEncounter.Kind;

                        if (kind == EncounterKind.Boss)
                        {
                            bossEntryHealth.Add(run.HeroHealthFraction);
                        }

                        BattleResult result = run.FastForwardEncounter();
                        durations[kind].Add(result.Duration);

                        if (run.EncounterIndex == 0)
                        {
                            firstEncounterDps.Add(result.DamagePerSecond);
                        }

                        if (kind == EncounterKind.Boss && result.IsVictory)
                        {
                            lastEncounterDps.Add(result.DamagePerSecond);
                        }
                    }
                    else if (run.Phase == RunPhase.ChoosingSkill)
                    {
                        int choice = synergySeeking
                            ? PickSynergistically(run, random.Draft)
                            : random.Draft.NextInt(run.PendingOffers.Count);
                        string id = run.PendingOffers[choice].Id;
                        cardsTaken.TryGetValue(id, out int count);
                        cardsTaken[id] = count + 1;
                        run.ChooseSkill(choice);
                    }
                }

                if (run.Phase == RunPhase.Completed)
                {
                    cleared++;
                }
                else
                {
                    failedAt[Math.Min(run.EncounterIndex, failedAt.Length - 1)]++;
                }

                if (run.Loadout.ActiveSynergies.Count > 0)
                {
                    synergyHits++;
                }
            }

            Console.WriteLine();
            Console.WriteLine("Encounter pacing              avg      p10      p90     target");
            Report("Normal battle", durations[EncounterKind.NormalBattle], 7f, 13f);
            Report("Elite battle ", durations[EncounterKind.EliteBattle], 16f, 30f);
            Report("Boss         ", durations[EncounterKind.Boss], 22f, 50f);

            Console.WriteLine();
            Console.WriteLine("Run outcome");
            Console.WriteLine("  clear rate           " + Pct(cleared / (double)runCount) +
                              (synergySeeking ? "   (target 35-65%)" : "   (floor, target >= 15%)"));
            Console.WriteLine("  runs with a synergy  " + Pct(synergyHits / (double)runCount));

            Console.Write("  failures by encounter ");
            for (int i = 0; i < LinearEncounterSource.DefaultPattern.Length; i++)
            {
                Console.Write(" [" + i + "]" + failedAt[i]);
            }

            Console.WriteLine();

            double openingDps = Average(firstEncounterDps);
            double finalDps = Average(lastEncounterDps);
            Console.WriteLine();
            Console.WriteLine("Build growth");
            Console.WriteLine("  encounter 1 DPS      " + openingDps.ToString("F1"));
            Console.WriteLine("  boss DPS (cleared)   " + finalDps.ToString("F1"));
            Console.WriteLine("  growth               " + (openingDps <= 0 ? "n/a" : (finalDps / openingDps).ToString("F2") + "x   (target >= 2.5x)"));
            Console.WriteLine("  health entering boss " + Pct(Average(bossEntryHealth)));

            if (verbose)
            {
                Console.WriteLine();
                Console.WriteLine("Card pick counts");
                var ordered = new List<KeyValuePair<string, int>>(cardsTaken);
                ordered.Sort((a, b) => b.Value.CompareTo(a.Value));
                foreach (KeyValuePair<string, int> pair in ordered)
                {
                    Console.WriteLine("  " + pair.Key.PadRight(22) + pair.Value);
                }
            }

            if (!synergySeeking)
            {
                Console.WriteLine();
                PrintSoloMatchups(catalog);
            }
        }

        /// <summary>
        /// Stand-in for a player who reads the cards: prefer higher rarity, then prefer the card
        /// that shares the most tags with what is already owned.
        /// </summary>
        private static int PickSynergistically(RunController run, DeterministicRng rng)
        {
            var offers = run.PendingOffers;
            int best = 0;
            float bestScore = float.MinValue;

            for (int i = 0; i < offers.Count; i++)
            {
                RunSkillDefinition offer = offers[i];
                float score = (int)offer.Rarity * 2f;

                for (int t = 0; t < offer.Tags.Length; t++)
                {
                    score += run.Loadout.CountWithTag(offer.Tags[t]) * 1.5f;
                }

                // A hair of noise so identical scores do not always resolve the same way.
                score += rng.NextFloat() * 0.1f;

                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }

            return best;
        }

        private static void PrintSoloMatchups(ContentCatalog catalog)
        {
            Console.WriteLine("Solo matchups (no cards, Varyn level 1)");
            Console.WriteLine("  enemy            lvl   avg dur   win rate   hero hp left");

            string[] enemies =
            {
                StarterContent.EnemyRiftHusk,
                StarterContent.EnemyHuskRavager,
                StarterContent.EnemyVoidStalker,
                StarterContent.EnemyRiftWarden
            };

            foreach (string enemyId in enemies)
            {
                foreach (int level in new[] { 1, 4, 8 })
                {
                    double duration = 0d;
                    double health = 0d;
                    int wins = 0;
                    const int samples = 40;

                    for (ulong seed = 1; seed <= samples; seed++)
                    {
                        var battle = new BattleSimulation(catalog, new DeterministicRng(seed));
                        var heroState = new HeroState(StarterContent.HeroVaryn);

                        Combatant hero = CombatantFactory.CreateHero(battle.NextCombatantId(), heroState, catalog);
                        battle.Add(hero);
                        battle.Add(CombatantFactory.CreateEnemy(
                            battle.NextCombatantId(),
                            catalog.GetEnemy(enemyId),
                            level,
                            catalog));

                        BattleResult result = battle.RunToCompletion();
                        duration += result.Duration;
                        if (result.IsVictory)
                        {
                            wins++;
                        }

                        health += result.HeroMaxHealth > 0f ? result.HeroHealthRemaining / result.HeroMaxHealth : 0f;
                    }

                    Console.WriteLine(
                        "  " + enemyId.PadRight(17) + level.ToString().PadRight(6) +
                        (duration / samples).ToString("F1").PadLeft(6) + "s" +
                        Pct(wins / (double)samples).PadLeft(11) +
                        Pct(health / samples).PadLeft(15));
                }
            }
        }

        private static void Report(string label, List<float> values, float targetLow, float targetHigh)
        {
            if (values.Count == 0)
            {
                Console.WriteLine("  " + label + "  (no samples)");
                return;
            }

            values.Sort();
            double average = Average(values);
            float p10 = values[(int)(values.Count * 0.10)];
            float p90 = values[(int)(values.Count * 0.90)];

            string flag = average >= targetLow && average <= targetHigh ? "  ok" : "  OFF TARGET";

            Console.WriteLine(
                "  " + label +
                average.ToString("F1").PadLeft(8) + "s" +
                p10.ToString("F1").PadLeft(8) + "s" +
                p90.ToString("F1").PadLeft(8) + "s" +
                ("  " + targetLow.ToString("F0") + "-" + targetHigh.ToString("F0") + "s").PadLeft(11) +
                flag);
        }

        private static double Average(List<float> values)
        {
            if (values.Count == 0)
            {
                return 0d;
            }

            double total = 0d;
            for (int i = 0; i < values.Count; i++)
            {
                total += values[i];
            }

            return total / values.Count;
        }

        private static string Pct(double value)
        {
            return (value * 100d).ToString("F1") + "%";
        }
    }
}
