using System.Collections.Generic;
using Riftborn.Core.Content;
using Riftborn.Core.Foundation;

namespace Riftborn.Core.Combat
{
    /// <summary>
    /// Services shared by everything resolving inside a battle: content lookup, randomness,
    /// the event sink, and reusable target buffers.
    /// </summary>
    /// <remarks>
    /// Passed explicitly rather than reached for through a singleton. That is what allows two
    /// battles to be simulated at once (idle catch-up while the player fights) without them
    /// stealing each other's random stream.
    /// </remarks>
    public sealed class BattleContext
    {
        private readonly Stack<List<Combatant>> _bufferPool = new Stack<List<Combatant>>(4);

        public BattleContext(
            BattleSimulation battle,
            IContentCatalog catalog,
            DeterministicRng rng,
            IBattleEventSink events)
        {
            Battle = battle;
            Catalog = catalog;
            Rng = rng;
            Events = events ?? NullBattleEventSink.Instance;
        }

        public BattleSimulation Battle { get; }

        public IContentCatalog Catalog { get; }

        public DeterministicRng Rng { get; }

        public IBattleEventSink Events { get; }

        /// <summary>How deep the current trigger chain is. Capped by <see cref="CombatTuning.MaxTriggerDepth"/>.</summary>
        public int TriggerDepth { get; internal set; }

        public void Emit(in BattleEvent battleEvent)
        {
            Events.OnBattleEvent(in battleEvent);
        }

        /// <summary>
        /// Borrows a target list. Pooled because effect resolution nests (a trigger fires an
        /// effect that damages, which fires another trigger) and a single shared buffer would
        /// be corrupted by the inner call.
        /// </summary>
        public List<Combatant> RentTargetBuffer()
        {
            if (_bufferPool.Count > 0)
            {
                List<Combatant> buffer = _bufferPool.Pop();
                buffer.Clear();
                return buffer;
            }

            return new List<Combatant>(8);
        }

        public void ReturnTargetBuffer(List<Combatant> buffer)
        {
            if (buffer == null)
            {
                return;
            }

            buffer.Clear();
            if (_bufferPool.Count < 8)
            {
                _bufferPool.Push(buffer);
            }
        }
    }
}
