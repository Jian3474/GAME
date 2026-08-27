using Riftborn.Core.Content;

namespace Riftborn.Core.Combat
{
    /// <summary>Per-battle bookkeeping for one triggered effect: cooldown, counters, once-per-battle.</summary>
    public sealed class TriggerRuntime
    {
        public TriggerRuntime(TriggeredEffectSpec spec, object source)
        {
            Spec = spec;
            Source = source;
            PeriodicTimer = spec.Interval;
        }

        public TriggeredEffectSpec Spec { get; }

        /// <summary>Whatever granted this trigger — a run skill, an item, a hero passive. Used for removal.</summary>
        public object Source { get; }

        public float CooldownRemaining { get; private set; }

        public float PeriodicTimer { get; private set; }

        public int EventCounter { get; private set; }

        public bool FiredThisBattle { get; private set; }

        public void ResetForBattle()
        {
            CooldownRemaining = 0f;
            PeriodicTimer = Spec.Interval;
            EventCounter = 0;
            FiredThisBattle = false;
        }

        public void Advance(float deltaTime)
        {
            if (CooldownRemaining > 0f)
            {
                CooldownRemaining -= deltaTime;
            }
        }

        /// <summary>Advances the periodic timer. Returns true when the interval elapsed this step.</summary>
        public bool AdvancePeriodic(float deltaTime)
        {
            if (Spec.Trigger != TriggerKind.Periodic)
            {
                return false;
            }

            float interval = Spec.Interval > 0f ? Spec.Interval : 1f;
            PeriodicTimer -= deltaTime;
            if (PeriodicTimer > 0f)
            {
                return false;
            }

            PeriodicTimer += interval;
            return true;
        }

        /// <summary>Once-per-battle and internal cooldown. Checked before the chance roll.</summary>
        public bool PassesCooldownGates()
        {
            if (Spec.OncePerBattle && FiredThisBattle)
            {
                return false;
            }

            return CooldownRemaining <= 0f;
        }

        /// <summary>
        /// The every-Nth counter. Checked last, after the chance roll, so a failed roll does not
        /// eat a count — "every 4th attack" then means every 4th attack that actually qualified.
        /// </summary>
        public bool PassesCounterGate()
        {
            if (Spec.EveryNth <= 1)
            {
                return true;
            }

            EventCounter++;
            if (EventCounter < Spec.EveryNth)
            {
                return false;
            }

            EventCounter = 0;
            return true;
        }

        public void MarkFired()
        {
            FiredThisBattle = true;
            if (Spec.InternalCooldown > 0f)
            {
                CooldownRemaining = Spec.InternalCooldown;
            }
        }
    }
}
