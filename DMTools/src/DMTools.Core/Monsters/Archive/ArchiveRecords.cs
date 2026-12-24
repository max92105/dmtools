namespace DMTools.Core.Monsters.Archive;

// The objects of DM Tools 1.x's monster archives, field for field (names, and the computed fields 1.x writes and
// ignores when it reads). Read with any field missing, written with every field.

/// <summary>1.x's state of an object; an archive always holds "unmodified" ones.</summary>
internal static class ArchiveState
{
    public const int Unmodified = 1;
}

internal sealed class ArchiveMonster
{
    public string? Name { get; init; }

    public string? Size { get; init; }

    public string? Type { get; init; }

    public string? Subtype { get; init; }

    public string? Alignment { get; init; }

    public int ArmorClass { get; init; }

    public int HitPoints { get; init; }

    public string? HitDice { get; init; }

    public string? Speed { get; init; }

    public string? DamageVulnerabilities { get; init; }

    public string? DamageResistances { get; init; }

    public string? DamageImmunities { get; init; }

    public string? ConditionImmunities { get; init; }

    public string? Senses { get; init; }

    public string? Languages { get; init; }

    public decimal ChallengeRating { get; init; }

    public int ProficiencyBonus { get; init; }

    public string? Source { get; init; }

    public int LegendaryActionCount { get; init; }

    public string? LairActionsIntro { get; init; }

    public string? RegionalEffects { get; init; }

    public Guid Id { get; init; }

    public int InternalState { get; init; } = ArchiveState.Unmodified;
}

/// <summary>An ability score: 1.x calls it a characteristic, and its saving throw "Save".</summary>
internal sealed class ArchiveAbilityScore
{
    public Guid MonsterId { get; init; }

    public Guid CharacteristicTypeId { get; init; }

    public int Score { get; init; }

    /// <summary>Computed by 1.x, rounding toward zero.</summary>
    public int Modifier { get; init; }

    public int Save { get; init; }

    public Guid Id { get; init; }

    public int InternalState { get; init; } = ArchiveState.Unmodified;
}

/// <summary>A skill: the first archives give only its id; later ones also its name, which import prefers.</summary>
internal sealed class ArchiveSkill
{
    public Guid Id { get; init; }

    public Guid MonsterId { get; init; }

    public Guid SkillTypeId { get; init; }

    public string? SkillTypeName { get; init; }

    public int Save { get; init; }
}

/// <summary>A trait: 1.x calls it a special ability.</summary>
internal sealed class ArchiveTrait
{
    public Guid MonsterId { get; init; }

    public string? Name { get; init; }

    public string? Description { get; init; }

    public int AttackBonus { get; init; }

    public int SortOrder { get; init; }

    public Guid Id { get; init; }

    public int InternalState { get; init; } = ArchiveState.Unmodified;
}

internal sealed class ArchiveAction
{
    public Guid MonsterId { get; init; }

    public string? Name { get; init; }

    public string? Description { get; init; }

    public int AttackBonus { get; init; }

    public string? DamageDice { get; init; }

    public int DamageBonus { get; init; }

    public bool IsLegendary { get; init; }

    public bool IsBonus { get; init; }

    public bool IsReaction { get; init; }

    public bool IsLair { get; init; }

    public string? Range { get; init; }

    public string? DamageType { get; init; }

    public string? AttackAbility { get; init; }

    public bool OverrideAttackBonus { get; init; }

    public int SortOrder { get; init; }

    public Guid Id { get; init; }

    public int InternalState { get; init; } = ArchiveState.Unmodified;
}

internal sealed class ArchiveArmorClass
{
    public Guid MonsterId { get; init; }

    public string? Label { get; init; }

    public int Value { get; init; }

    public int SortOrder { get; init; }

    public string? Display { get; init; }

    public Guid Id { get; init; }

    public int InternalState { get; init; } = ArchiveState.Unmodified;
}

internal sealed class ArchiveSpeed
{
    public Guid MonsterId { get; init; }

    public string? SpeedType { get; init; }

    public int Value { get; init; }

    public int SortOrder { get; init; }

    public string? Display { get; init; }

    public Guid Id { get; init; }

    public int InternalState { get; init; } = ArchiveState.Unmodified;
}

internal sealed class ArchiveSense
{
    public Guid MonsterId { get; init; }

    public string? SenseType { get; init; }

    public int Value { get; init; }

    public int SortOrder { get; init; }

    public string? Display { get; init; }

    public Guid Id { get; init; }

    public int InternalState { get; init; } = ArchiveState.Unmodified;
}

internal sealed class ArchiveDamageModifier
{
    public Guid MonsterId { get; init; }

    public string? DamageType { get; init; }

    public string? ModifierType { get; init; }

    public int DiceCount { get; init; }

    public int DiceSize { get; init; }

    public int SortOrder { get; init; }

    public string? DiceNotation { get; init; }

    public string? Display { get; init; }

    public Guid Id { get; init; }

    public int InternalState { get; init; } = ArchiveState.Unmodified;
}
