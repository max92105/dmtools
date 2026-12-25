using System.Text.Json;
using DMTools.Core.Monsters;
using DMTools.Core.Persistence;
using DMTools.Domain.Monsters;

namespace DMTools.TestKit.Fakes;

/// <summary>
/// Monsters kept in memory, with the 16-bit rule of the real repository. Like a database, it keeps a copy of what is
/// saved and gives a copy of what is found: a test that changes an object after saving it does not change what is kept.
/// </summary>
public sealed class InMemoryMonsterRepository : IMonsterRepository
{
    private readonly Dictionary<Guid, MonsterStatBlock> _statBlocks = [];

    /// <summary>How many times <see cref="Save"/> or <see cref="SaveAll"/> wrote something.</summary>
    public int SaveCount { get; private set; }

    public IReadOnlyList<Monster> GetAll() =>
        [.. _statBlocks.Values.Select(statBlock => Copy(statBlock).Monster).OrderBy(monster => monster.Name, StringComparer.Ordinal)];

    public IReadOnlyList<Monster> SearchByName(string text) =>
        [.. GetAll().Where(monster => monster.Name.Contains(text, StringComparison.OrdinalIgnoreCase))];

    public MonsterStatBlock? FindStatBlock(Guid monsterId) =>
        _statBlocks.TryGetValue(monsterId, out MonsterStatBlock? statBlock) ? Copy(statBlock) : null;

    public void Save(MonsterStatBlock statBlock) => SaveAll([statBlock]);

    public void SaveAll(IReadOnlyList<MonsterStatBlock> statBlocks)
    {
        ArgumentNullException.ThrowIfNull(statBlocks);
        foreach (MonsterStatBlock statBlock in statBlocks)
        {
            DmTools1NumberLimits.EnsureFits(statBlock);
        }

        foreach (MonsterStatBlock statBlock in statBlocks)
        {
            _statBlocks[statBlock.Monster.Id] = Copy(statBlock);
        }

        SaveCount++;
    }

    public IReadOnlyList<LibraryEntry<MonsterAction>> GetActionLibrary() =>
        LibraryOf(statBlock => statBlock.Actions, action => action.Name);

    public IReadOnlyList<LibraryEntry<MonsterTrait>> GetTraitLibrary() =>
        LibraryOf(statBlock => statBlock.Traits, trait => trait.Name);

    public void Delete(Guid monsterId) => _statBlocks.Remove(monsterId);

    private List<LibraryEntry<TPart>> LibraryOf<TPart>(Func<MonsterStatBlock, IEnumerable<TPart>> partsOf, Func<TPart, string> nameOf) =>
    [
        .. _statBlocks.Values.Select(Copy)
            .SelectMany(statBlock => partsOf(statBlock).Select(part => new LibraryEntry<TPart>(statBlock.Monster.Name, part)))
            .OrderBy(entry => entry.MonsterName, StringComparer.Ordinal)
            .ThenBy(entry => nameOf(entry.Part), StringComparer.Ordinal),
    ];

    private static MonsterStatBlock Copy(MonsterStatBlock statBlock) =>
        JsonSerializer.Deserialize<MonsterStatBlock>(JsonSerializer.Serialize(statBlock))!;
}
