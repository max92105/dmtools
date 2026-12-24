using DMTools.Domain.Loot;
using DMTools.Domain.Spells;

namespace DMTools.Core.Loot;

/// <summary>A loot catalog over lists, in their order; the lines of a table are asked for when needed.</summary>
public sealed class LootCatalog(
    IReadOnlyList<Item> items,
    IReadOnlyList<Spell> spells,
    IReadOnlyList<LootTable> tables,
    Func<Guid, IReadOnlyList<LootTableEntry>> entriesOf) : ILootCatalog
{
    private readonly Dictionary<Guid, Item> _itemsById = items.DistinctBy(item => item.Id).ToDictionary(item => item.Id);

    public IReadOnlyList<Spell> Spells => spells;

    public Item? FindItem(Guid itemId) => _itemsById.GetValueOrDefault(itemId);

    public Item? FindItemNamed(string name) => items.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));

    public LootTable? FindTableNamed(string name) => tables.FirstOrDefault(table => string.Equals(table.Name, name, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<LootTableEntry> EntriesOf(Guid tableId) => entriesOf(tableId);
}
