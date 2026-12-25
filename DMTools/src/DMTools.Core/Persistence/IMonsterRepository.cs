using DMTools.Core.Monsters;
using DMTools.Domain.Monsters;

namespace DMTools.Core.Persistence;

/// <summary>The monsters and their stat blocks.</summary>
public interface IMonsterRepository
{
    /// <summary>Every monster (without its parts), by name.</summary>
    IReadOnlyList<Monster> GetAll();

    /// <summary>The monsters whose name contains <paramref name="text"/>, ignoring case, by name.</summary>
    IReadOnlyList<Monster> SearchByName(string text);

    /// <summary>The monster with all its parts, or null when there is no such monster.</summary>
    MonsterStatBlock? FindStatBlock(Guid monsterId);

    /// <summary>
    /// Creates or replaces the monster and all its parts: parts no longer in the stat block are deleted. The order of
    /// each list is kept (Multiattack first among the actions), and the monster's armor class becomes the first armor
    /// class entry's.
    /// </summary>
    /// <exception cref="ArgumentException">A part belongs to another monster, or a number does not fit 16 bits (<see cref="Monsters.DmTools1NumberLimits"/>).</exception>
    void Save(MonsterStatBlock statBlock);

    /// <summary>Saves the stat blocks as <see cref="Save"/> does, all of them or none (one transaction).</summary>
    /// <exception cref="ArgumentException">A part belongs to another monster, or a number does not fit 16 bits; nothing is saved.</exception>
    void SaveAll(IReadOnlyList<MonsterStatBlock> statBlocks);

    /// <summary>Every monster's actions, with the monster's name ("" when it has none), by monster and then by name.</summary>
    IReadOnlyList<LibraryEntry<MonsterAction>> GetActionLibrary();

    /// <summary>Every monster's traits, with the monster's name ("" when it has none), by monster and then by name.</summary>
    IReadOnlyList<LibraryEntry<MonsterTrait>> GetTraitLibrary();

    /// <summary>Deletes the monster and all its parts.</summary>
    void Delete(Guid monsterId);
}
