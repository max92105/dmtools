namespace DMTools.Domain.Loot;

/// <summary>A line of a loot table: an item of the library, or just a name ("Weapon +1").</summary>
public sealed class LootTableEntry : IEntity, IOrdered
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid LootTableId { get; set; }

    /// <summary>The item, or <see cref="Guid.Empty"/> for a line that is only a name.</summary>
    public Guid ItemId { get; set; }

    public string Name { get; set; } = "";

    /// <summary>Relative chance of being rolled: a d100 range of 51-60 is a weight of 10.</summary>
    public int Weight { get; set; } = 1;

    /// <summary>How many: "1", "2", "1d4", "2d6+1"...</summary>
    public string Quantity { get; set; } = "1";

    /// <summary>Position in the table (0 first).</summary>
    public int SortOrder { get; set; }

    /// <summary>True when the line is linked to an item of the library.</summary>
    public bool HasItem() => ItemId != Guid.Empty;
}
