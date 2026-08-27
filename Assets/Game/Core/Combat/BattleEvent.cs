using Riftborn.Core.Content;

namespace Riftborn.Core.Combat
{
    public enum BattleEventType
    {
        BattleStart = 0,
        BattleEnd = 1,
        BasicAttack = 2,
        AbilityCast = 3,
        Damage = 4,
        Heal = 5,
        ShieldGained = 6,
        ShieldBroken = 7,
        StatusApplied = 8,
        StatusStacked = 9,
        StatusExpired = 10,
        Dodge = 11,
        Summon = 12,
        Death = 13
    }

    /// <summary>
    /// Something the presentation layer may want to react to.
    /// </summary>
    /// <remarks>
    /// A <c>readonly struct</c> passed by <c>in</c>: a busy fight produces hundreds of these per
    /// second, and allocating a class per damage number is exactly how mobile builds acquire
    /// GC hitches during the most visually important moment in the game.
    /// </remarks>
    public readonly struct BattleEvent
    {
        public BattleEvent(
            BattleEventType type,
            int sourceId,
            int targetId,
            float amount = 0f,
            bool isCrit = false,
            DamageType damageType = DamageType.Physical,
            string label = null,
            DamageTag tags = DamageTag.None)
        {
            Type = type;
            SourceId = sourceId;
            TargetId = targetId;
            Amount = amount;
            IsCrit = isCrit;
            DamageType = damageType;
            Label = label;
            Tags = tags;
        }

        public BattleEventType Type { get; }

        /// <summary>Combatant id that caused the event, or -1.</summary>
        public int SourceId { get; }

        /// <summary>Combatant id the event happened to, or -1.</summary>
        public int TargetId { get; }

        public float Amount { get; }

        public bool IsCrit { get; }

        public DamageType DamageType { get; }

        /// <summary>Ability name, status name, or outcome text. May be null.</summary>
        public string Label { get; }

        /// <summary>
        /// How the damage was classified. Presentation styles a bleed tick differently from a
        /// basic attack, and reading the tags is exact where matching on the label was guesswork.
        /// </summary>
        public DamageTag Tags { get; }
    }

    public interface IBattleEventSink
    {
        void OnBattleEvent(in BattleEvent battleEvent);
    }

    /// <summary>Discards everything. Used by headless simulation, where juice costs time for nothing.</summary>
    public sealed class NullBattleEventSink : IBattleEventSink
    {
        public static readonly NullBattleEventSink Instance = new NullBattleEventSink();

        private NullBattleEventSink()
        {
        }

        public void OnBattleEvent(in BattleEvent battleEvent)
        {
        }
    }

    /// <summary>Keeps every event. Used by tests and the debug battle log.</summary>
    public sealed class RecordingBattleEventSink : IBattleEventSink
    {
        private readonly System.Collections.Generic.List<BattleEvent> _events =
            new System.Collections.Generic.List<BattleEvent>(256);

        public System.Collections.Generic.IReadOnlyList<BattleEvent> Events => _events;

        public void OnBattleEvent(in BattleEvent battleEvent)
        {
            _events.Add(battleEvent);
        }

        public void Clear()
        {
            _events.Clear();
        }

        public int CountOf(BattleEventType type)
        {
            int count = 0;
            for (int i = 0; i < _events.Count; i++)
            {
                if (_events[i].Type == type)
                {
                    count++;
                }
            }

            return count;
        }

        public float TotalAmount(BattleEventType type)
        {
            float total = 0f;
            for (int i = 0; i < _events.Count; i++)
            {
                if (_events[i].Type == type)
                {
                    total += _events[i].Amount;
                }
            }

            return total;
        }
    }
}
