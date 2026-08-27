using Riftborn.Core.Content;
using Riftborn.Core.Foundation;
using Riftborn.Core.Stats;

namespace Riftborn.Core.Combat
{
    /// <summary>
    /// The one place damage is computed.
    /// </summary>
    /// <remarks>
    /// Every hit in the game — basic attacks, abilities, bleed ticks, summon strikes, future
    /// reflect damage — goes through <see cref="Compute"/>. Adding a resistance, a new amp
    /// source or a damage school is an edit here and nowhere else. The moment a second place
    /// starts computing damage, balance becomes unknowable.
    ///
    /// Order matters and is fixed:
    ///   dodge -> outgoing amps -> conditional amps -> crit -> incoming amps -> mitigation -> floor
    /// Crit multiplies after amps so that "+50% damage" and "crit" compose predictably.
    /// </remarks>
    public static class DamageCalculator
    {
        private const DamageTag DodgeableTags = DamageTag.BasicAttack | DamageTag.Ability;

        public static DamageResult Compute(BattleContext context, in DamagePacket packet)
        {
            Combatant source = packet.Source;
            Combatant target = packet.Target;

            if (target == null || !target.IsAlive || packet.BaseAmount <= 0f)
            {
                return DamageResult.None;
            }

            // 1. Dodge. Damage over time and triggered effects cannot be dodged, otherwise
            //    a dodge build would silently invalidate every DoT in the game.
            if ((packet.Tags & DodgeableTags) != 0)
            {
                float dodge = target.Stats.Get(StatType.Dodge);
                if (dodge > 0f && context.Rng.Chance(dodge))
                {
                    return new DamageResult(true, false, 0f);
                }
            }

            float amount = packet.BaseAmount;

            // 2. Outgoing amplification from the attacker's stats.
            float amp = 1f;
            if (source != null)
            {
                StatSheet stats = source.Stats;
                amp += stats.Get(StatType.DamageAmp);

                if ((packet.Tags & DamageTag.Ability) != 0)
                {
                    amp += stats.Get(StatType.SkillDamage);
                }

                if ((packet.Tags & DamageTag.DamageOverTime) != 0)
                {
                    amp += stats.Get(StatType.StatusDamage);
                }

                if (target.Rank == CombatantRank.Boss)
                {
                    amp += stats.Get(StatType.BossDamage);
                }
                else if (target.Rank == CombatantRank.Elite)
                {
                    amp += stats.Get(StatType.EliteDamage);
                }

                // 3. Situational amps: Execution, "vs bleeding", "while below 50% health".
                amp += SumConditionalAmps(source, target, packet.Tags);
            }

            amount *= GameMath.Max(0.05f, amp);

            // 4. Crit.
            bool crit = false;
            if (packet.CanCrit && source != null)
            {
                float critChance = source.Stats.Get(StatType.CritChance);
                if (critChance > 0f && context.Rng.Chance(critChance))
                {
                    crit = true;
                    amount *= GameMath.Max(1f, source.Stats.Get(StatType.CritDamage));
                }
            }

            // 5. Incoming amplification on the target (Void Mark and friends).
            float takenAmp = 1f + target.Stats.Get(StatType.DamageTakenAmp);
            amount *= GameMath.Max(0f, takenAmp);

            float preMitigation = amount;

            // 6. Mitigation. True damage skips it entirely.
            if (packet.DamageType != DamageType.True)
            {
                amount *= GameMath.DefenseMultiplier(
                    target.Stats.Get(StatType.Defense),
                    CombatTuning.DefenseCurveConstant);

                amount *= 1f - GameMath.Clamp01(target.Stats.Get(StatType.DamageReduction));
            }

            // 7. Floor. Mitigation can never fully negate a hit, and a landed hit always
            //    shows at least 1 damage — "0" floaters read as a bug to players.
            float floor = preMitigation * CombatTuning.MinimumDamageFraction;
            if (amount < floor)
            {
                amount = floor;
            }

            if (amount < 1f)
            {
                amount = 1f;
            }

            return new DamageResult(false, crit, amount);
        }

        private static float SumConditionalAmps(Combatant source, Combatant target, DamageTag tags)
        {
            var amps = source.ConditionalAmps;
            if (amps.Count == 0)
            {
                return 0f;
            }

            float total = 0f;
            for (int i = 0; i < amps.Count; i++)
            {
                ConditionalAmpSpec spec = amps[i];
                if (Matches(spec, source, target, tags))
                {
                    total += spec.AmpPercent;
                }
            }

            return total;
        }

        /// <summary>Evaluates one conditional amp against the current hit. Exposed for tests and tooltips.</summary>
        public static bool Matches(ConditionalAmpSpec spec, Combatant source, Combatant target, DamageTag tags)
        {
            if (spec == null)
            {
                return false;
            }

            if (spec.RequiredTags != DamageTag.None && (tags & spec.RequiredTags) == 0)
            {
                return false;
            }

            switch (spec.Condition)
            {
                case AmpCondition.Always:
                    return true;
                case AmpCondition.TargetHealthBelow:
                    return target.HealthFraction < spec.Threshold;
                case AmpCondition.TargetHealthAbove:
                    return target.HealthFraction > spec.Threshold;
                case AmpCondition.SelfHealthBelow:
                    return source.HealthFraction < spec.Threshold;
                case AmpCondition.SelfHealthAbove:
                    return source.HealthFraction > spec.Threshold;
                case AmpCondition.TargetHasStatus:
                    return target.HasStatus(spec.StatusId);
                case AmpCondition.TargetIsBoss:
                    return target.Rank == CombatantRank.Boss;
                case AmpCondition.TargetIsElite:
                    return target.Rank == CombatantRank.Elite;
                default:
                    return false;
            }
        }
    }
}
