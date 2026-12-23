using DMTools.Core.Persistence;
using DMTools.Domain.Loot;
using DMTools.Persistence.Documents;

namespace DMTools.Persistence.Repositories;

internal sealed class LootTableRepository(DatabaseConnection connection) : ILootTableRepository
{
    public IReadOnlyList<LootTable> GetTables() =>
        connection.Read(database => database.LootTables().FindAll()
            .OrderBy(table => table.IsUserMade() ? 0 : 1)
            .ThenBy(table => table.Name, TextOrder.Names)
            .ToList());

    public void SaveTable(LootTable table) => connection.Write(database => database.LootTables().Upsert(table));

    public void DeleteTable(Guid tableId) =>
        connection.Write(database =>
        {
            database.LootTableEntries().DeleteMany(entry => entry.LootTableId == tableId);
            database.LootTables().Delete(tableId);
        });

    public IReadOnlyList<LootTableEntry> GetEntries(Guid tableId) =>
        connection.Read(database => database.LootTableEntries()
            .Find(entry => entry.LootTableId == tableId)
            .OrderBy(entry => entry.SortOrder)
            .ToList());

    public void SaveEntry(LootTableEntry entry) => connection.Write(database => database.LootTableEntries().Upsert(entry));

    public void DeleteEntry(Guid entryId) => connection.Write(database => database.LootTableEntries().Delete(entryId));
}
