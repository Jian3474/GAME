using Riftborn.Core.Content;
using Riftborn.Core.Stats;

namespace Riftborn.Core.Combat
{
    /// <summary>One active instance of a status on one combatant.</summary>
    public sealed class StatusRuntime
    {
        public StatusRuntime(StatusDefinition definition, Combatant owner, Combatant source, float snapshotAttack)
        {
            Definition = definition;
            Owner = owner;
            Source = source;
            SnapshotAttack = snapshotAttack;
            Stacks = 0;
            Remaining = definition.Duration;
            TickTimer = definition.TickInterval;
        }

        public StatusDefinition Definition { get; }

        public Combatant Owner { get; }

        /// <summary>Who applied it. Kept so kill credit and reflected damage attribute correctly.</summary>
        public Combatant Source { get; private set; }

        public int Stacks { get; private set; }

        public float Remaining { get; private set; }

        public float TickTimer { get; private set; }

        /// <summary>
        /// The applier's Attack at the moment of application.
        /// </summary>
        /// <remarks>
        /// Damage-over-time snapshots its scaling source, as in most ARPGs. Without this, a buff
        /// expiring mid-bleed would retroactively weaken damage already "paid for", which reads
        /// as a bug to players and makes DoT builds feel unreliable.
        /// </remarks>
        public float SnapshotAttack { get; private set; }

        public bool IsExpired => Remaining <= 0f;

        public float DurationFraction
        {
            get
            {
                if (Definition.Duration <= 0f)
                {
                    return 1f;
                }

                return Foundation.GameMath.Clamp01(Remaining / Definition.Duration);
            }
        }

        /// <summary>Advances timers. Returns true when a tick is due this step.</summary>
        public bool Advance(float deltaTime)
        {
            Remaining -= deltaTime;

            if (Definition.TickInterval <= 0f)
            {
                return false;
            }

            TickTimer -= deltaTime;
            if (TickTimer > 0f)
            {
                return false;
            }

            TickTimer += Definition.TickInterval;

            // Never tick after expiry: a bleed with 0.1s left must not land a full tick.
            return Remaining > 0f;
        }

        public void Apply(int stacks, float snapshotAttack, Combatant source, float durationOverride)
        {
            int maxStacks = Definition.StackMode == StatusStackMode.Stack
                ? System.Math.Max(1, Definition.MaxStacks)
                : 1;

            Stacks = Foundation.GameMath.Clamp(Stacks + stacks, 1, maxStacks);
            Remaining = durationOverride > 0f ? durationOverride : Definition.Duration;
            Source = source;

            // Refreshing with a stronger applier should not weaken existing damage.
            if (snapshotAttack > SnapshotAttack)
            {
                SnapshotAttack = snapshotAttack;
            }

            if (Definition.TickInterval > 0f && TickTimer <= 0f)
            {
                TickTimer = Definition.TickInterval;
            }
        }

        public void ForceExpire()
        {
            Remaining = 0f;
        }

        /// <summary>
        /// Re-registers this status's stat modifiers, scaled by stack count.
        /// Called whenever stacks change, so a 5-stack Enrage is exactly 5x a 1-stack Enrage.
        /// </summary>
        public void RefreshModifiers(StatSheet sheet)
        {
            sheet.RemoveModifiersFrom(this);

            StatModifier[] modifiers = Definition.Modifiers;
            if (modifiers == null || modifiers.Length == 0)
            {
                return;
            }

            float scale = Definition.ModifiersScaleWithStacks ? Stacks : 1f;
            for (int i = 0; i < modifiers.Length; i++)
            {
                StatModifier modifier = modifiers[i];
                sheet.AddModifier(new StatModifier(modifier.Stat, modifier.Op, modifier.Value * scale), this);
            }
        }

        public void RemoveModifiers(StatSheet sheet)
        {
            sheet.RemoveModifiersFrom(this);
        }
    }
}
