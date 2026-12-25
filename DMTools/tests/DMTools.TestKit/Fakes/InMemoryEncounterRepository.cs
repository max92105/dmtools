using System.Text.Json;
using DMTools.Core.Persistence;
using DMTools.Domain.Encounters;

namespace DMTools.TestKit.Fakes;

/// <summary>Encounters kept in memory, as the real repository gives them (by name; entries in their order), as copies.</summary>
public sealed class InMemoryEncounterRepository : IEncounterRepository
{
    private readonly Dictionary<Guid, Encounter> _encounters = [];
    private readonly List<EncounterEntry> _entries = [];

    public IReadOnlyList<Encounter> GetAll() =>
        [.. _encounters.Values.OrderBy(encounter => encounter.Name, StringComparer.OrdinalIgnoreCase).Select(Copy)];

    public IReadOnlyList<EncounterEntry> GetEntries(Guid encounterId) =>
        [.. _entries.Where(entry => entry.EncounterId == encounterId)
            .OrderBy(entry => entry.SortOrder).ThenBy(entry => entry.MonsterName, StringComparer.OrdinalIgnoreCase).Select(Copy)];

    /// <summary>Whether saving fails, as a database held by another program would.</summary>
    public bool FailSaves { get; set; }

    public void Save(Encounter encounter, IReadOnlyList<EncounterEntry> entries)
    {
        if (FailSaves)
        {
            throw new IOException("The database is in use.");
        }

        if (entries.Any(entry => entry.EncounterId != encounter.Id))
        {
            throw new ArgumentException($"Every entry must belong to the encounter {encounter.Id}.", nameof(entries));
        }

        _encounters[encounter.Id] = Copy(encounter);
        _entries.RemoveAll(entry => entry.EncounterId == encounter.Id);
        _entries.AddRange(entries.Select(Copy));
    }

    public void Delete(Guid encounterId)
    {
        _encounters.Remove(encounterId);
        _entries.RemoveAll(entry => entry.EncounterId == encounterId);
    }

    private static T Copy<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value))!;
}
