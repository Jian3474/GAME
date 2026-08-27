namespace Riftborn.Core.Content
{
    /// <summary>
    /// What kind of participant a combatant is. Drives rewards, amp conditions
    /// (Boss Damage, Elite Damage) and presentation scale.
    /// </summary>
    public enum CombatantRank
    {
        Hero = 0,
        Normal = 1,
        Elite = 2,
        Boss = 3,

        /// <summary>Temporary, summoned. Grants no rewards and does not block victory.</summary>
        Summon = 4
    }
}
