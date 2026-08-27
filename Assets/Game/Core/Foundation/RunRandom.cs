namespace Riftborn.Core.Foundation
{
    /// <summary>
    /// The random streams used during a run, derived from one master seed.
    /// </summary>
    /// <remarks>
    /// Streams are separated on purpose. If combat, drafting and loot shared a
    /// generator, adding a single crit roll to a skill would shift every future
    /// card offer and drop in the run — making balance changes destroy
    /// reproducibility and turning bug reports into guesswork.
    /// </remarks>
    public sealed class RunRandom
    {
        public RunRandom(ulong seed)
        {
            Seed = seed;
            Combat = new DeterministicRng(seed, 1UL);
            Draft = new DeterministicRng(seed, 2UL);
            Loot = new DeterministicRng(seed, 3UL);
            Map = new DeterministicRng(seed, 4UL);
        }

        public ulong Seed { get; }

        /// <summary>Crit rolls, dodge rolls, trigger chances.</summary>
        public DeterministicRng Combat { get; }

        /// <summary>Which run skills are offered.</summary>
        public DeterministicRng Draft { get; }

        /// <summary>Drops and affix rolls.</summary>
        public DeterministicRng Loot { get; }

        /// <summary>Board layout, dice, node contents.</summary>
        public DeterministicRng Map { get; }
    }
}
