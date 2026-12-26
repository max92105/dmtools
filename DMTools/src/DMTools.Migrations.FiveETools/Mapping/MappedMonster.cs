using DMTools.Domain.Monsters;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>A 5e.tools monster converted to DM Tools documents: the monster, its parts, and what could not be mapped.</summary>
public sealed class MappedMonster
{
    public required Monster Monster { get; init; }

    public List<AbilityScore> Characteristics { get; } = [];

    public List<MonsterSkill> Skills { get; } = [];

    public List<MonsterTrait> SpecialAbilities { get; } = [];

    /// <summary>Multiattack first, then in the order of the stat block.</summary>
    public List<MonsterAction> Actions { get; } = [];

    public List<ArmorClassEntry> ArmorClassEntries { get; } = [];

    public List<MonsterSpeed> Speeds { get; } = [];

    public List<MonsterSense> Senses { get; } = [];

    public List<DamageModifier> DamageModifiers { get; } = [];

    /// <summary>What the import log notes about the monster ("Sense not mapped: ...").</summary>
    public List<string> Warnings { get; } = [];

    /// <summary>The monster and its parts, as DM Tools loads and saves them.</summary>
    public MonsterStatBlock StatBlock() => new(Monster)
    {
        AbilityScores = Characteristics,
        Skills = Skills,
        Traits = SpecialAbilities,
        Actions = Actions,
        Speeds = Speeds,
        Senses = Senses,
        DamageModifiers = DamageModifiers,
        ArmorClasses = ArmorClassEntries,
    };
}
