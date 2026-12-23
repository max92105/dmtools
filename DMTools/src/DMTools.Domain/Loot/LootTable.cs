namespace DMTools.Domain.Loot;

/// <summary>A loot table: weighted entries (<see cref="LootTableEntry"/>) to roll on.</summary>
public sealed class LootTable : IEntity
{
    /// <summary>The <see cref="Source"/> of the tables imported from the Dungeon Master's Guide.</summary>
    public const string DungeonMastersGuideSource = "DMG";

    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "";

    public string Description { get; set; } = "";

    /// <summary><see cref="DungeonMastersGuideSource"/> for an imported table; empty for the user's own.</summary>
    public string Source { get; set; } = "";

    /// <summary>True for a table the user made.</summary>
    public bool IsUserMade() => Source.Length == 0;
}
