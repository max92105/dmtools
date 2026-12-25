using DMTools.Core.Persistence;
using DMTools.Domain.Loot;
using DMTools.Domain.Spells;

namespace DMTools.TestKit.Fakes;

/// <summary>The spells and the treasure tables a test gives (read only, as in the database).</summary>
public sealed class FixedReferenceData(IReadOnlyList<Spell>? spells = null, IReadOnlyList<TreasureTable>? treasureTables = null)
    : ISpellRepository, ITreasureTableRepository
{
    IReadOnlyList<Spell> ISpellRepository.GetAll() => spells ?? [];

    IReadOnlyList<TreasureTable> ITreasureTableRepository.GetAll() => treasureTables ?? [];
}
