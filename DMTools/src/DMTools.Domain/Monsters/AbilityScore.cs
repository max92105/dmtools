namespace DMTools.Domain.Monsters;

/// <summary>A monster's score in one of the six abilities, and its saving throw.</summary>
public sealed class AbilityScore : IMonsterPart
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid MonsterId { get; set; }

    /// <summary>The ability: one of <see cref="Abilities.All"/>.</summary>
    public Guid AbilityId { get; set; }

    public int Score { get; set; } = Rules.AbilityModifier.AverageScore;

    /// <summary>The saving throw bonus shown in the stat block; 0 when the monster has no saving throw listed.</summary>
    public int SavingThrowBonus { get; set; }
}
