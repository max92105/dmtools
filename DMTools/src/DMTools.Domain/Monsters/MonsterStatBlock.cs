namespace DMTools.Domain.Monsters;

/// <summary>Everything that makes a monster's stat block: the monster and all its parts, loaded and saved together.</summary>
/// <param name="Monster">The monster; every part's <see cref="IMonsterPart.MonsterId"/> is its id.</param>
public sealed record MonsterStatBlock(Monster Monster)
{
    public IReadOnlyList<AbilityScore> AbilityScores { get; init; } = [];

    public IReadOnlyList<MonsterSkill> Skills { get; init; } = [];

    public IReadOnlyList<MonsterTrait> Traits { get; init; } = [];

    public IReadOnlyList<MonsterAction> Actions { get; init; } = [];

    public IReadOnlyList<MonsterSpeed> Speeds { get; init; } = [];

    public IReadOnlyList<MonsterSense> Senses { get; init; } = [];

    public IReadOnlyList<DamageModifier> DamageModifiers { get; init; } = [];

    public IReadOnlyList<ArmorClassEntry> ArmorClasses { get; init; } = [];

    /// <summary>Every part, of every kind.</summary>
    public IEnumerable<IMonsterPart> AllParts() =>
        AbilityScores.Cast<IMonsterPart>()
            .Concat(Skills).Concat(Traits).Concat(Actions).Concat(Speeds)
            .Concat(Senses).Concat(DamageModifiers).Concat(ArmorClasses);
}
