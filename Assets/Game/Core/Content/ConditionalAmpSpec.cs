using System;

namespace Riftborn.Core.Content
{
    public enum AmpCondition
    {
        Always = 0,

        /// <summary>Target health fraction is below Threshold.</summary>
        TargetHealthBelow = 1,

        /// <summary>Target health fraction is above Threshold.</summary>
        TargetHealthAbove = 2,

        SelfHealthBelow = 3,
        SelfHealthAbove = 4,

        /// <summary>Target carries StatusId.</summary>
        TargetHasStatus = 5,

        TargetIsBoss = 6,
        TargetIsElite = 7
    }

    /// <summary>
    /// A situational damage multiplier evaluated inside the damage pipeline.
    /// </summary>
    /// <remarks>
    /// Cards like Execution ("enemies below 20% HP take massive damage") are not stat bonuses —
    /// they depend on the target's state at the moment of the hit. Expressing them as data
    /// the pipeline reads keeps that logic in exactly one place instead of sprinkling
    /// special cases through combat code.
    ///
    /// All matching amps sum additively, so three execute effects give a predictable total
    /// rather than a multiplicative explosion.
    /// </remarks>
    public sealed class ConditionalAmpSpec
    {
        public AmpCondition Condition { get; set; } = AmpCondition.Always;

        public float Threshold { get; set; }

        public string StatusId { get; set; }

        /// <summary>Damage must carry at least one of these tags. <see cref="DamageTag.None"/> means any.</summary>
        public DamageTag RequiredTags { get; set; } = DamageTag.None;

        /// <summary>0.5 means +50% damage.</summary>
        public float AmpPercent { get; set; }

        public string Label { get; set; } = string.Empty;

        public static readonly ConditionalAmpSpec[] None = Array.Empty<ConditionalAmpSpec>();
    }
}
