using DMTools.Core.Monsters;
using DMTools.Core.Persistence;
using DMTools.Domain.Combat;
using DMTools.Persistence.Documents;

namespace DMTools.Persistence.Repositories;

internal sealed class InitiativeRepository(DatabaseConnection connection) : IInitiativeRepository
{
    public IReadOnlyList<InitiativeEntry> Load() =>
        connection.Read(database => database.InitiativeEntries().FindAll()
            .OrderByDescending(entry => entry.Initiative)
            .ThenBy(entry => entry.TieBreaker)
            .ToList());

    public void Save(IReadOnlyList<InitiativeEntry> entries)
    {
        // The WPF app shares the database until it is replaced, and keeps some of these numbers in 16 bits.
        DmTools1NumberLimits.EnsureFits(entries);
        connection.Write(database =>
        {
            database.InitiativeEntries().DeleteAll();
            database.InitiativeEntries().Insert(entries);
        });
    }

    public void Clear() => connection.Write(database => database.InitiativeEntries().DeleteAll());
}
