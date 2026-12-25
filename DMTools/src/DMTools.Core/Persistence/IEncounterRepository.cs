using DMTools.Domain.Encounters;

namespace DMTools.Core.Persistence;

/// <summary>The saved encounters.</summary>
public interface IEncounterRepository
{
    /// <summary>Every encounter, by name.</summary>
    IReadOnlyList<Encounter> GetAll();

    /// <summary>The monsters of an encounter, in their order (<see cref="EncounterEntry.SortOrder"/>, then by name).</summary>
    IReadOnlyList<EncounterEntry> GetEntries(Guid encounterId);

    /// <summary>Creates or updates the encounter and replaces its monsters by <paramref name="entries"/>.</summary>
    /// <exception cref="ArgumentException">An entry belongs to another encounter.</exception>
    void Save(Encounter encounter, IReadOnlyList<EncounterEntry> entries);

    /// <summary>Deletes the encounter and its monsters.</summary>
    void Delete(Guid encounterId);
}
