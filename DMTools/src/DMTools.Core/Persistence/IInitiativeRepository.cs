using DMTools.Domain.Combat;

namespace DMTools.Core.Persistence;

/// <summary>The fight in progress, kept so that it survives closing DM Tools.</summary>
public interface IInitiativeRepository
{
    /// <summary>The combatants in initiative order: highest initiative first, then by tie breaker.</summary>
    IReadOnlyList<InitiativeEntry> Load();

    /// <summary>Replaces the saved fight by <paramref name="entries"/>.</summary>
    /// <exception cref="ArgumentException">A number the WPF app keeps in 16 bits does not fit (<see cref="Monsters.DmTools1NumberLimits"/>).</exception>
    void Save(IReadOnlyList<InitiativeEntry> entries);

    /// <summary>Forgets the saved fight.</summary>
    void Clear();
}
