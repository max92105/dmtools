using DMTools.Core.Persistence;
using DMTools.Domain;

namespace DMTools.TestKit.Fakes;

/// <summary>Monster types and subtypes kept in memory; saving an entry adds it or, by its id, renames it.</summary>
public sealed class InMemoryMonsterTypeRepository : IMonsterTypeRepository
{
    public List<LookupEntry> Types { get; } = [];

    public List<LookupEntry> Subtypes { get; } = [];

    public IReadOnlyList<LookupEntry> GetTypes() => Ordered(Types);

    public IReadOnlyList<LookupEntry> GetSubtypes() => Ordered(Subtypes);

    public void SaveType(LookupEntry type) => Upsert(Types, type);

    public void SaveSubtype(LookupEntry subtype) => Upsert(Subtypes, subtype);

    public void DeleteType(Guid typeId) => Types.RemoveAll(type => type.Id == typeId);

    public void DeleteSubtype(Guid subtypeId) => Subtypes.RemoveAll(subtype => subtype.Id == subtypeId);

    private static List<LookupEntry> Ordered(List<LookupEntry> entries) =>
        [.. entries.OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase).Select(entry => new LookupEntry { Id = entry.Id, Name = entry.Name })];

    private static void Upsert(List<LookupEntry> entries, LookupEntry entry)
    {
        entries.RemoveAll(kept => kept.Id == entry.Id);
        entries.Add(new LookupEntry { Id = entry.Id, Name = entry.Name });
    }
}
