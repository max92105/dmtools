using DMTools.Domain.Loot;

namespace DMTools.Core.Persistence;

/// <summary>The loot tables and their lines.</summary>
public interface ILootTableRepository
{
    /// <summary>Every table: the user's own first, then by name.</summary>
    IReadOnlyList<LootTable> GetTables();

    /// <summary>Creates or updates a table.</summary>
    void SaveTable(LootTable table);

    /// <summary>Deletes the table and all its lines.</summary>
    void DeleteTable(Guid tableId);

    /// <summary>The lines of a table, in order.</summary>
    IReadOnlyList<LootTableEntry> GetEntries(Guid tableId);

    /// <summary>Creates or updates a line.</summary>
    void SaveEntry(LootTableEntry entry);

    void DeleteEntry(Guid entryId);
}
