using DMTools.Domain.Loot;

namespace DMTools.Core.Persistence;

/// <summary>The treasure tables of the Dungeon Master's Guide (read only).</summary>
public interface ITreasureTableRepository
{
    /// <summary>Every table, by kind then lowest challenge rating.</summary>
    IReadOnlyList<TreasureTable> GetAll();
}
