using Riftborn.Core.Content;
using Riftborn.Core.Foundation;

namespace Riftborn.Core.Combat
{
    /// <summary>Per-battle state for one ability on one combatant.</summary>
    public sealed class AbilityRuntime
    {
        public AbilityRuntime(AbilityDefinition definition)
        {
            Definition = definition;
            CooldownRemaining = definition.InitialCooldown;
        }

        public AbilityDefinition Definition { get; }

        public float CooldownRemaining { get; private set; }

        public bool IsReady => CooldownRemaining <= 0f;

        /// <summary>Progress toward being ready, 0..1. Drives the cooldown ring in the HUD.</summary>
        public float ChargeFraction
        {
            get
            {
                if (Definition.Cooldown <= 0f)
                {
                    return 1f;
                }

                return GameMath.Clamp01(1f - CooldownRemaining / Definition.Cooldown);
            }
        }

        public void Advance(float deltaTime)
        {
            if (CooldownRemaining > 0f)
            {
                CooldownRemaining -= deltaTime;
                if (CooldownRemaining < 0f)
                {
                    CooldownRemaining = 0f;
                }
            }
        }

        public void PutOnCooldown(float cooldownReduction)
        {
            float multiplier = GameMath.Clamp01(1f - cooldownReduction);
            CooldownRemaining = Definition.Cooldown * multiplier;
        }

        public void Reset()
        {
            CooldownRemaining = 0f;
        }

        public void ResetToInitial()
        {
            CooldownRemaining = Definition.InitialCooldown;
        }
    }
}
