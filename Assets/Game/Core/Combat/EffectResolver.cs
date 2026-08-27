using System.Collections.Generic;
using Riftborn.Core.Content;
using Riftborn.Core.Stats;

namespace Riftborn.Core.Combat
{
    /// <summary>
    /// Turns authored <see cref="EffectSpec"/> data into battle state changes.
    /// </summary>
    /// <remarks>
    /// Abilities, status ticks, triggered effects and item passives all funnel through here.
    /// One resolver means a new effect kind becomes available to every content type at once.
    /// </remarks>
    public static class EffectResolver
    {
        public static void ResolveAll(
            BattleContext context,
            Combatant source,
            Combatant defaultTarget,
            EffectSpec[] specs,
            DamageTag extraTags = DamageTag.None,
            float attackOverride = -1f,
            string fallbackLabel = null)
        {
            if (specs == null)
            {
                return;
            }

            for (int i = 0; i < specs.Length; i++)
            {
                Resolve(context, source, defaultTarget, specs[i], extraTags, attackOverride, fallbackLabel);
            }
        }

        public static void Resolve(
            BattleContext context,
            Combatant source,
            Combatant defaultTarget,
            EffectSpec spec,
            DamageTag extraTags = DamageTag.None,
            float attackOverride = -1f,
            string fallbackLabel = null)
        {
            if (spec == null || source == null)
            {
                return;
            }

            if (spec.Chance < 1f && !context.Rng.Chance(spec.Chance))
            {
                return;
            }

            // Summons have no target; resolve them before touching the target buffer.
            if (spec.Kind == EffectKind.Summon)
            {
                context.Battle.SpawnSummon(source, spec);
                return;
            }

            List<Combatant> targets = context.RentTargetBuffer();
            try
            {
                context.Battle.CollectTargets(source, spec.Target, defaultTarget, targets);
                for (int i = 0; i < targets.Count; i++)
                {
                    ResolveOn(context, source, targets[i], spec, extraTags, attackOverride, fallbackLabel);
                }
            }
            finally
            {
                context.ReturnTargetBuffer(targets);
            }
        }

        private static void ResolveOn(
            BattleContext context,
            Combatant source,
            Combatant target,
            EffectSpec spec,
            DamageTag extraTags,
            float attackOverride,
            string fallbackLabel)
        {
            if (target == null || !target.IsAlive)
            {
                return;
            }

            switch (spec.Kind)
            {
                case EffectKind.Damage:
                {
                    float amount = ComputeAmount(source, target, spec, attackOverride);
                    if (amount <= 0f)
                    {
                        return;
                    }

                    var packet = new DamagePacket(
                        source,
                        target,
                        amount,
                        spec.DamageType,
                        spec.Tags | extraTags,
                        spec.CanCrit,
                        spec.Label ?? fallbackLabel);

                    context.Battle.ApplyDamage(in packet);
                    break;
                }

                case EffectKind.Heal:
                {
                    float amount = ComputeAmount(source, target, spec, attackOverride);
                    context.Battle.ApplyHeal(source, target, amount);
                    break;
                }

                case EffectKind.Shield:
                {
                    float amount = ComputeAmount(source, target, spec, attackOverride);
                    if (amount <= 0f)
                    {
                        return;
                    }

                    target.GrantShield(amount, spec.ShieldDuration, context.Battle.Time);
                    context.Emit(new BattleEvent(
                        BattleEventType.ShieldGained,
                        source.Id,
                        target.Id,
                        amount));
                    break;
                }

                case EffectKind.ApplyStatus:
                {
                    if (!context.Catalog.TryGetStatus(spec.StatusId, out StatusDefinition definition))
                    {
                        return;
                    }

                    context.Battle.ApplyStatusEffect(
                        source,
                        target,
                        definition,
                        spec.StatusStacks,
                        spec.StatusDurationOverride,
                        attackOverride);
                    break;
                }

                case EffectKind.ResetCooldowns:
                    target.ResetAllCooldowns();
                    break;

                case EffectKind.Cleanse:
                    target.CleanseDebuffs();
                    break;
            }
        }

        /// <summary>
        /// Resolves an effect's magnitude from its scaling terms.
        /// <paramref name="attackOverride"/> carries a damage-over-time snapshot; negative means
        /// "use the source's current Attack".
        /// </summary>
        private static float ComputeAmount(Combatant source, Combatant target, EffectSpec spec, float attackOverride)
        {
            float attack = attackOverride >= 0f ? attackOverride : source.Stats.Get(StatType.Attack);

            float amount = spec.FlatAmount;
            amount += attack * spec.AttackScaling;
            amount += source.MaxHealth * spec.SourceMaxHealthScaling;
            amount += target.MaxHealth * spec.TargetMaxHealthScaling;
            return amount;
        }
    }
}
