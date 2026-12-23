namespace DMTools.Domain.Monsters;

/// <summary>One of a monster's speeds ("fly 60 ft.").</summary>
public sealed class MonsterSpeed : IMonsterPart, IOrdered
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid MonsterId { get; set; }

    /// <summary>One of <see cref="SpeedTypes"/> (free text).</summary>
    public string SpeedType { get; set; } = SpeedTypes.Walk;

    /// <summary>In feet.</summary>
    public int Value { get; set; }

    /// <summary>Position in the stat block (0 first).</summary>
    public int SortOrder { get; set; }
}
