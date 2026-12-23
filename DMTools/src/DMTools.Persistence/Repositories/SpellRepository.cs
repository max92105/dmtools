using DMTools.Core.Persistence;
using DMTools.Domain.Spells;
using DMTools.Persistence.Documents;

namespace DMTools.Persistence.Repositories;

internal sealed class SpellRepository(DatabaseConnection connection) : ISpellRepository
{
    public IReadOnlyList<Spell> GetAll() =>
        connection.Read(database => database.Spells().FindAll()
            .OrderBy(spell => spell.Level)
            .ThenBy(spell => spell.Name, TextOrder.Names)
            .ToList());
}
