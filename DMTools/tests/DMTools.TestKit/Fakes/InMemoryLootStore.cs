using DMTools.Core.Persistence;
using DMTools.Domain.Loot;

namespace DMTools.TestKit.Fakes;

/// <summary>
/// Items and loot tables kept in memory together, as the real repositories keep them in one database: saving an item
/// renames its lines, deleting it leaves its lines as names only. Everything given and read is a copy.
/// </summary>
public sealed class InMemoryLootStore : IItemRepository, ILootTableRepository
{
    private readonly Dictionary<Guid, Item> _items = [];
    private readonly Dictionary<Guid, LootTable> _tables = [];
    private readonly Dictionary<Guid, LootTableEntry> _entries = [];

    IReadOnlyList<Item> IItemRepository.GetAll() => [.. _items.Values.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).Select(Copy)];

    public void Save(Item item)
    {
        _items[item.Id] = Copy(item);
        foreach (LootTableEntry entry in _entries.Values.Where(entry => entry.ItemId == item.Id))
        {
            entry.Name = item.Name;
        }
    }

    public void Delete(Guid itemId)
    {
        foreach (LootTableEntry entry in _entries.Values.Where(entry => entry.ItemId == itemId))
        {
            entry.ItemId = Guid.Empty;
        }

        _items.Remove(itemId);
    }

    /// <summary>The item as stored; null when there is none.</summary>
    public Item? FindItem(Guid itemId) => _items.TryGetValue(itemId, out Item? item) ? Copy(item) : null;

    public IReadOnlyList<LootTable> GetTables() =>
        [.. _tables.Values.OrderBy(table => table.IsUserMade() ? 0 : 1).ThenBy(table => table.Name, StringComparer.OrdinalIgnoreCase).Select(Copy)];

    public void SaveTable(LootTable table) => _tables[table.Id] = Copy(table);

    public void DeleteTable(Guid tableId)
    {
        foreach (LootTableEntry entry in _entries.Values.Where(entry => entry.LootTableId == tableId).ToList())
        {
            _entries.Remove(entry.Id);
        }

        _tables.Remove(tableId);
    }

    public IReadOnlyList<LootTableEntry> GetEntries(Guid tableId) =>
        [.. _entries.Values.Where(entry => entry.LootTableId == tableId).OrderBy(entry => entry.SortOrder).Select(Copy)];

    public void SaveEntry(LootTableEntry entry) => _entries[entry.Id] = Copy(entry);

    public void DeleteEntry(Guid entryId) => _entries.Remove(entryId);

    private static Item Copy(Item item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Source = item.Source,
        Category = item.Category,
        Rarity = item.Rarity,
        IsMagic = item.IsMagic,
        RequiresAttunement = item.RequiresAttunement,
        AttunementNote = item.AttunementNote,
        ValueGp = item.ValueGp,
        Weight = item.Weight,
        Properties = item.Properties,
        Description = item.Description,
    };

    private static LootTable Copy(LootTable table) => new() { Id = table.Id, Name = table.Name, Description = table.Description, Source = table.Source };

    private static LootTableEntry Copy(LootTableEntry entry) => new()
    {
        Id = entry.Id,
        LootTableId = entry.LootTableId,
        ItemId = entry.ItemId,
        Name = entry.Name,
        Weight = entry.Weight,
        Quantity = entry.Quantity,
        SortOrder = entry.SortOrder,
    };
}
