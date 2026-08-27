using System.Collections.Generic;
using Riftborn.Core.Content;
using Riftborn.Core.Foundation;

namespace Riftborn.Core.Run
{
    /// <summary>
    /// Builds the set of cards offered after an encounter.
    /// </summary>
    /// <remarks>
    /// Rarity is rolled first, then a card is chosen inside that rarity. Rolling rarity first is
    /// what keeps a Legendary feeling rare no matter how many Commons we add later — with a
    /// single flat weighted pool, every new Common would quietly dilute the Legendary rate.
    /// </remarks>
    public static class RunSkillDraft
    {
        private static readonly float[] BaseRarityWeights =
        {
            100f, // Common
            46f,  // Rare
            15f,  // Epic
            3.6f, // Legendary
            0f,   // Mythic — reserved for equipment
            0f,   // S
            0f    // SS
        };

        /// <summary>
        /// Offers <paramref name="count"/> distinct, eligible cards.
        /// May return fewer if the pool is exhausted.
        /// </summary>
        public static List<RunSkillDefinition> Offer(
            IContentCatalog catalog,
            RunLoadout loadout,
            DeterministicRng rng,
            int encounterIndex,
            int count = 3,
            float luck = 0f)
        {
            var offers = new List<RunSkillDefinition>(count);
            var pool = new List<RunSkillDefinition>();

            var all = catalog.RunSkills;
            for (int i = 0; i < all.Count; i++)
            {
                if (loadout.CanTake(all[i], encounterIndex))
                {
                    pool.Add(all[i]);
                }
            }

            float[] weights = BuildRarityWeights(luck);
            var bucket = new List<RunSkillDefinition>();
            var bucketWeights = new List<float>();

            while (offers.Count < count && pool.Count > 0)
            {
                RunSkillDefinition chosen = DrawOne(pool, rng, weights, bucket, bucketWeights);
                if (chosen == null)
                {
                    break;
                }

                offers.Add(chosen);
                pool.Remove(chosen);
            }

            return offers;
        }

        private static RunSkillDefinition DrawOne(
            List<RunSkillDefinition> pool,
            DeterministicRng rng,
            float[] rarityWeights,
            List<RunSkillDefinition> bucket,
            List<float> bucketWeights)
        {
            // Zero out rarities the remaining pool cannot satisfy, so an empty Legendary bucket
            // rolls into the next best tier instead of returning nothing.
            var availableWeights = new float[RarityCatalog.Count];
            for (int i = 0; i < pool.Count; i++)
            {
                availableWeights[(int)pool[i].Rarity] = rarityWeights[(int)pool[i].Rarity];
            }

            int rarityIndex = rng.PickWeighted(availableWeights);
            if (rarityIndex < 0)
            {
                return null;
            }

            var rarity = (Rarity)rarityIndex;

            bucket.Clear();
            bucketWeights.Clear();
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i].Rarity == rarity)
                {
                    bucket.Add(pool[i]);
                    bucketWeights.Add(pool[i].DraftWeight <= 0f ? 0.01f : pool[i].DraftWeight);
                }
            }

            int index = rng.PickWeighted(bucketWeights);
            return index < 0 ? null : bucket[index];
        }

        private static float[] BuildRarityWeights(float luck)
        {
            var weights = new float[RarityCatalog.Count];
            System.Array.Copy(BaseRarityWeights, weights, RarityCatalog.Count);

            if (luck <= 0f)
            {
                return weights;
            }

            // Luck shifts weight up the ladder rather than adding it, so total offers stay
            // the same and high luck genuinely trades Commons for Epics.
            float shift = GameMath.Clamp(luck * 0.01f, 0f, 0.6f);
            float movedFromCommon = weights[(int)Rarity.Common] * shift;
            weights[(int)Rarity.Common] -= movedFromCommon;
            weights[(int)Rarity.Rare] += movedFromCommon * 0.55f;
            weights[(int)Rarity.Epic] += movedFromCommon * 0.35f;
            weights[(int)Rarity.Legendary] += movedFromCommon * 0.10f;

            return weights;
        }
    }
}
