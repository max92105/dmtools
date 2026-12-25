using System.Text.Json;
using DMTools.Core.Monsters;
using DMTools.Core.Persistence;
using DMTools.Domain.Combat;

namespace DMTools.TestKit.Fakes;

/// <summary>The fight kept in memory, with the 16-bit rule of the real repository, as copies; it counts the saves.</summary>
public sealed class InMemoryInitiativeRepository : IInitiativeRepository
{
    private List<InitiativeEntry> _entries = [];

    /// <summary>How many times the fight was saved.</summary>
    public int SaveCount { get; private set; }

    /// <summary>Whether saving fails, as a database held by another program would.</summary>
    public bool FailSaves { get; set; }

    public IReadOnlyList<InitiativeEntry> Load() =>
        [.. _entries.OrderByDescending(entry => entry.Initiative).ThenBy(entry => entry.TieBreaker).Select(Copy)];

    public void Save(IReadOnlyList<InitiativeEntry> entries)
    {
        if (FailSaves)
        {
            throw new IOException("The database is in use.");
        }

        DmTools1NumberLimits.EnsureFits(entries);
        _entries = [.. entries.Select(Copy)];
        SaveCount++;
    }

    public void Clear() => _entries.Clear();

    private static InitiativeEntry Copy(InitiativeEntry entry) => JsonSerializer.Deserialize<InitiativeEntry>(JsonSerializer.Serialize(entry))!;
}
