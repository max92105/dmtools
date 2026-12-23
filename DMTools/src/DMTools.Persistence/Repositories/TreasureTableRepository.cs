using DMTools.Core.Persistence;
using DMTools.Domain.Loot;
using DMTools.Persistence.Documents;

namespace DMTools.Persistence.Repositories;

internal sealed class TreasureTableRepository(DatabaseConnection connection) : ITreasureTableRepository
{
    public IReadOnlyList<TreasureTable> GetAll() =>
        connection.Read(database => database.TreasureTables().FindAll()
            .OrderBy(table => table.Kind, StringComparer.Ordinal)
            .ThenBy(table => table.MinCr)
            .ToList());
}
