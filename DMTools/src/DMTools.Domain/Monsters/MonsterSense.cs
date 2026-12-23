namespace DMTools.Domain.Monsters;

/// <summary>One of a monster's senses ("darkvision 60 ft.", "passive Perception 12").</summary>
public sealed class MonsterSense : IMonsterPart, IOrdered
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid MonsterId { get; set; }

    /// <summary>One of <see cref="SenseTypes"/> (free text).</summary>
    public string SenseType { get; set; } = "";

    /// <summary>In feet, or the score for <see cref="SenseTypes.PassivePerception"/>.</summary>
    public int Value { get; set; }

    /// <summary>Position in the stat block (0 first).</summary>
    public int SortOrder { get; set; }
}
