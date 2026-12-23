namespace DMTools.Domain.Monsters;

/// <summary>A special trait of a monster (Keen Smell, Pack Tactics, Spellcasting...).</summary>
public sealed class MonsterTrait : IMonsterPart, IOrdered
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid MonsterId { get; set; }

    public string Name { get; set; } = "";

    public string Description { get; set; } = "";

    /// <summary>Attack bonus used by the trait's description, when it has one.</summary>
    public int AttackBonus { get; set; }

    /// <summary>Position in the stat block (0 first).</summary>
    public int SortOrder { get; set; }
}
