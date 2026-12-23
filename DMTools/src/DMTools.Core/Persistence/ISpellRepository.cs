using DMTools.Domain.Spells;

namespace DMTools.Core.Persistence;

/// <summary>The spells imported from the books (read only).</summary>
public interface ISpellRepository
{
    /// <summary>Every spell, by level then name.</summary>
    IReadOnlyList<Spell> GetAll();
}
