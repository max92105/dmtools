using DMTools.Core.Monsters;
using DMTools.Core.Persistence;
using DMTools.Domain.Monsters;

namespace DMTools.Core.Tests.Fakes;

/// <summary>Monsters kept in memory, with the 16-bit rule of the real repository.</summary>
internal sealed class InMemoryMonsterRepository : IMonsterRepository
{
    private readonly Dictionary<Guid, MonsterStatBlock> _statBlocks = [];

    public IReadOnlyList<Monster> GetAll() => [.. _statBlocks.Values.Select(statBlock => statBlock.Monster).OrderBy(monster => monster.Name, StringComparer.Ordinal)];

    public IReadOnlyList<Monster> SearchByName(string text) =>
        [.. GetAll().Where(monster => monster.Name.Contains(text, StringComparison.OrdinalIgnoreCase))];

    public MonsterStatBlock? FindStatBlock(Guid monsterId) => _statBlocks.GetValueOrDefault(monsterId);

    public void Save(MonsterStatBlock statBlock)
    {
        DmTools1NumberLimits.EnsureFits(statBlock);
        _statBlocks[statBlock.Monster.Id] = statBlock;
    }

    public void SaveAll(IReadOnlyList<MonsterStatBlock> statBlocks)
    {
        foreach (MonsterStatBlock statBlock in statBlocks)
        {
            DmTools1NumberLimits.EnsureFits(statBlock);
        }

        foreach (MonsterStatBlock statBlock in statBlocks)
        {
            _statBlocks[statBlock.Monster.Id] = statBlock;
        }
    }

    public void Delete(Guid monsterId) => _statBlocks.Remove(monsterId);
}
