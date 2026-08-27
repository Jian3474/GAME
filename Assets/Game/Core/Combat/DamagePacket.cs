using Riftborn.Core.Content;

namespace Riftborn.Core.Combat
{
    /// <summary>Everything the damage pipeline needs to resolve one hit.</summary>
    public readonly struct DamagePacket
    {
        public DamagePacket(
            Combatant source,
            Combatant target,
            float baseAmount,
            DamageType damageType,
            DamageTag tags,
            bool canCrit = true,
            string label = null)
        {
            Source = source;
            Target = target;
            BaseAmount = baseAmount;
            DamageType = damageType;
            Tags = tags;
            CanCrit = canCrit;
            Label = label;
        }

        public Combatant Source { get; }

        public Combatant Target { get; }

        /// <summary>Damage before any amplification or mitigation.</summary>
        public float BaseAmount { get; }

        public DamageType DamageType { get; }

        public DamageTag Tags { get; }

        public bool CanCrit { get; }

        /// <summary>What produced this hit. Surfaces in the battle log and floating text.</summary>
        public string Label { get; }
    }

    public readonly struct DamageResult
    {
        public DamageResult(bool dodged, bool crit, float amount)
        {
            Dodged = dodged;
            Crit = crit;
            Amount = amount;
            AbsorbedByShield = 0f;
            HealthLost = 0f;
            Killed = false;
        }

        private DamageResult(bool dodged, bool crit, float amount, float absorbedByShield, float healthLost, bool killed)
        {
            Dodged = dodged;
            Crit = crit;
            Amount = amount;
            AbsorbedByShield = absorbedByShield;
            HealthLost = healthLost;
            Killed = killed;
        }

        public static readonly DamageResult None = new DamageResult(false, false, 0f);

        public bool Dodged { get; }

        public bool Crit { get; }

        /// <summary>Final damage after amps and mitigation, before shields.</summary>
        public float Amount { get; }

        public float AbsorbedByShield { get; }

        public float HealthLost { get; }

        public bool Killed { get; }

        public DamageResult WithApplication(float absorbedByShield, float healthLost, bool killed)
        {
            return new DamageResult(Dodged, Crit, Amount, absorbedByShield, healthLost, killed);
        }
    }
}
