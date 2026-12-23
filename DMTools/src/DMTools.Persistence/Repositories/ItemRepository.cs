using DMTools.Core.Persistence;
using DMTools.Domain.Loot;
using DMTools.Persistence.Documents;

namespace DMTools.Persistence.Repositories;

internal sealed class ItemRepository(DatabaseConnection connection) : IItemRepository
{
    public IReadOnlyList<Item> GetAll() =>
        connection.Read(database => database.Items().FindAll().OrderBy(item => item.Name, TextOrder.Names).ToList());

    public void Save(Item item) =>
        connection.Write(database =>
        {
            database.Items().Upsert(item);
            List<LootTableEntry> renamed = [.. database.LootTableEntries()
                .Find(entry => entry.ItemId == item.Id)
                .Where(entry => entry.Name != item.Name)];
            renamed.ForEach(entry => entry.Name = item.Name);
            database.LootTableEntries().Update(renamed);
        });

    public void Delete(Guid itemId) =>
        connection.Write(database =>
        {
            List<LootTableEntry> unlinked = [.. database.LootTableEntries().Find(entry => entry.ItemId == itemId)];
            unlinked.ForEach(entry => entry.ItemId = Guid.Empty);
            database.LootTableEntries().Update(unlinked);
            database.Items().Delete(itemId);
        });
}
