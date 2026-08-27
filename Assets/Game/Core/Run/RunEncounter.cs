using System;

namespace Riftborn.Core.Run
{
    /// <summary>
    /// Node types a run can present.
    /// </summary>
    /// <remarks>
    /// The full board vocabulary is declared here even though only the three battle kinds are
    /// implemented. Naming them up front keeps the board work additive: a Treasure node becomes
    /// a new handler in the run controller, not a change to the encounter model.
    /// </remarks>
    public enum EncounterKind
    {
        NormalBattle = 0,
        EliteBattle = 1,
        Boss = 2,
        Treasure = 3,
        Merchant = 4,
        Mystery = 5,
        Rift = 6,
        Shrine = 7,
        Rest = 8,
        SpecialEvent = 9
    }

    public static class EncounterKindExtensions
    {
        public static bool IsBattle(this EncounterKind kind)
        {
            return kind == EncounterKind.NormalBattle
                   || kind == EncounterKind.EliteBattle
                   || kind == EncounterKind.Boss;
        }

        public static string DisplayName(this EncounterKind kind)
        {
            switch (kind)
            {
                case EncounterKind.NormalBattle: return "Battle";
                case EncounterKind.EliteBattle: return "Elite";
                case EncounterKind.Boss: return "Boss";
                case EncounterKind.Treasure: return "Treasure";
                case EncounterKind.Merchant: return "Merchant";
                case EncounterKind.Mystery: return "Mystery";
                case EncounterKind.Rift: return "Rift";
                case EncounterKind.Shrine: return "Shrine";
                case EncounterKind.Rest: return "Rest";
                default: return "Event";
            }
        }
    }

    /// <summary>One step of a run: what the player is about to face.</summary>
    public sealed class RunEncounter
    {
        public RunEncounter(
            int index,
            EncounterKind kind,
            string[] enemyIds,
            int enemyLevel,
            Content.EnemyScaling scaling)
        {
            Index = index;
            Kind = kind;
            EnemyIds = enemyIds ?? Array.Empty<string>();
            EnemyLevel = enemyLevel;
            Scaling = scaling;
        }

        public int Index { get; }

        public EncounterKind Kind { get; }

        public string[] EnemyIds { get; }

        /// <summary>
        /// Meta difficulty: which stage this run belongs to. Constant across a run — within-run
        /// difficulty comes from <see cref="Scaling"/> instead, so the two are tuned independently.
        /// </summary>
        public int EnemyLevel { get; }

        /// <summary>Within-run difficulty ramp for this position on the ladder.</summary>
        public Content.EnemyScaling Scaling { get; }

        public string Title { get; set; } = string.Empty;
    }
}
