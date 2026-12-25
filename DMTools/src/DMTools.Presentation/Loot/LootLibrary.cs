using DMTools.Domain.Loot;
using DMTools.Domain.Spells;

namespace DMTools.Presentation.Loot;

/// <summary>
/// What the Loot Generator read from the database when it was shown: items, spells, loot tables and treasure tables. The
/// parts of the page all use the same one, read again after any change, so nothing old is ever written back.
/// </summary>
public sealed class LootLibrary(IReadOnlyList<Item> items, IReadOnlyList<Spell> spells, IReadOnlyList<LootTable> tables, IReadOnlyList<TreasureTable> treasureTables)
{
    private readonly Dictionary<Guid, Item> _itemsById = items.DistinctBy(item => item.Id).ToDictionary(item => item.Id);

    public static LootLibrary Empty { get; } = new([], [], [], []);

    /// <summary>Every item, by name.</summary>
    public IReadOnlyList<Item> Items => items;

    public IReadOnlyList<Spell> Spells => spells;

    /// <summary>The loot tables: the user's own first.</summary>
    public IReadOnlyList<LootTable> Tables => tables;

    public IReadOnlyList<TreasureTable> TreasureTables => treasureTables;

    /// <summary>The item as read last; null when it no longer exists.</summary>
    public Item? FindItem(Guid itemId) => _itemsById.GetValueOrDefault(itemId);
}
