using DMTools.Core.Persistence;
using DMTools.Domain.Encounters;
using DMTools.Persistence.Documents;

namespace DMTools.Persistence.Repositories;

internal sealed class EncounterRepository(DatabaseConnection connection) : IEncounterRepository
{
    public IReadOnlyList<Encounter> GetAll() =>
        connection.Read(database => database.Encounters().FindAll().OrderBy(encounter => encounter.Name, TextOrder.Names).ToList());

    public IReadOnlyList<EncounterEntry> GetEntries(Guid encounterId) =>
        connection.Read(database => database.EncounterEntries().Find(entry => entry.EncounterId == encounterId)
            .OrderBy(entry => entry.SortOrder).ThenBy(entry => entry.MonsterName, TextOrder.Names).ToList());

    public void Save(Encounter encounter, IReadOnlyList<EncounterEntry> entries)
    {
        if (entries.Any(entry => entry.EncounterId != encounter.Id))
        {
            throw new ArgumentException($"Every entry must belong to the encounter {encounter.Id}.", nameof(entries));
        }

        connection.Write(database =>
        {
            database.Encounters().Upsert(encounter);
            database.EncounterEntries().DeleteMany(entry => entry.EncounterId == encounter.Id);
            database.EncounterEntries().Insert(entries);
        });
    }

    public void Delete(Guid encounterId) =>
        connection.Write(database =>
        {
            database.EncounterEntries().DeleteMany(entry => entry.EncounterId == encounterId);
            database.Encounters().Delete(encounterId);
        });
}
