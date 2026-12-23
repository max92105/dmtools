using DMTools.Domain.Loot;

namespace DMTools.Core.Persistence;

/// <summary>The item library.</summary>
public interface IItemRepository
{
    /// <summary>Every item, by name.</summary>
    IReadOnlyList<Item> GetAll();

    /// <summary>Creates or updates an item; the loot table lines linked to it take its name.</summary>
    void Save(Item item);

    /// <summary>
    /// Deletes an item. The loot table lines linked to it stay, as lines that are only a name, so that tables don't
    /// silently lose lines.
    /// </summary>
    void Delete(Guid itemId);
}
