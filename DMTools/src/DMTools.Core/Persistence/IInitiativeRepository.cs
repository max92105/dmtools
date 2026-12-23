using DMTools.Domain.Combat;

namespace DMTools.Core.Persistence;

/// <summary>The fight in progress, kept so that it survives closing DM Tools.</summary>
public interface IInitiativeRepository
{
    /// <summary>The combatants in initiative order: highest initiative first, then by tie breaker.</summary>
    IReadOnlyList<InitiativeEntry> Load();

    /// <summary>Replaces the saved fight by <paramref name="entries"/>.</summary>
    void Save(IReadOnlyList<InitiativeEntry> entries);

    /// <summary>Forgets the saved fight.</summary>
    void Clear();
}
