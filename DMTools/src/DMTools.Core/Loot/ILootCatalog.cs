using DMTools.Domain.Loot;
using DMTools.Domain.Spells;

namespace DMTools.Core.Loot;

/// <summary>What loot is rolled from: the item library, the spells, the loot tables and their lines.</summary>
public interface ILootCatalog
{
    /// <summary>Every spell, for spell scrolls.</summary>
    IReadOnlyList<Spell> Spells { get; }

    Item? FindItem(Guid itemId);

    /// <summary>The first item with this name, ignoring case.</summary>
    Item? FindItemNamed(string name);

    /// <summary>The loot table with this name, ignoring case: the Dungeon Master's Guide's when there are several.</summary>
    LootTable? FindTableNamed(string name);

    /// <summary>The lines of a table, in order.</summary>
    IReadOnlyList<LootTableEntry> EntriesOf(Guid tableId);
}
