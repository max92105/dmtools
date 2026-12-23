namespace DMTools.Domain.Races;

/// <summary>A race of the Race Points system (Elf, Dwarf...): it unlocks its own traits.</summary>
public sealed class Race : IEntity, IOrdered
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "";

    public string Description { get; set; } = "";

    /// <summary>Position in the list (0 first).</summary>
    public int SortOrder { get; set; }
}
