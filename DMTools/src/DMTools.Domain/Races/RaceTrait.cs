namespace DMTools.Domain.Races;

/// <summary>A trait bought with Race Points: common to all races, or locked to one race.</summary>
public sealed class RaceTrait : IEntity, IOrdered
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>The race it belongs to, or <see cref="Guid.Empty"/> for a common trait.</summary>
    public Guid RaceId { get; set; }

    public string Name { get; set; } = "";

    /// <summary>Race Points it costs; negative for a drawback that gives points back.</summary>
    public int Cost { get; set; }

    public string Description { get; set; } = "";

    /// <summary>Position in the list (0 first).</summary>
    public int SortOrder { get; set; }

    /// <summary>True for a trait every race can take.</summary>
    public bool IsCommon() => RaceId == Guid.Empty;
}
