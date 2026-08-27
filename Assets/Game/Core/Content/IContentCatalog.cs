using System.Collections.Generic;

namespace Riftborn.Core.Content
{
    /// <summary>
    /// The single lookup surface for authored content.
    /// </summary>
    /// <remarks>
    /// Everything in the rules layer resolves content through this interface, never through a
    /// static singleton or a ScriptableObject reference. That is what lets the same code run
    /// against code-defined starter content in tests, ScriptableObjects on device, and a
    /// downloaded catalog later — without a single call-site change.
    /// </remarks>
    public interface IContentCatalog
    {
        IReadOnlyList<HeroDefinition> Heroes { get; }

        IReadOnlyList<EnemyDefinition> Enemies { get; }

        IReadOnlyList<RunSkillDefinition> RunSkills { get; }

        IReadOnlyList<SynergyDefinition> Synergies { get; }

        IReadOnlyList<EquipmentDefinition> Equipment { get; }

        HeroDefinition GetHero(string id);

        EnemyDefinition GetEnemy(string id);

        AbilityDefinition GetAbility(string id);

        StatusDefinition GetStatus(string id);

        RunSkillDefinition GetRunSkill(string id);

        EquipmentDefinition GetEquipment(string id);

        bool TryGetStatus(string id, out StatusDefinition definition);

        bool TryGetAbility(string id, out AbilityDefinition definition);
    }
}
