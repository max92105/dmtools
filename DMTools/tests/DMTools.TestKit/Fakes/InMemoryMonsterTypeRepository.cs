using DMTools.Core.Persistence;
using DMTools.Domain;

namespace DMTools.TestKit.Fakes;

/// <summary>Monster types and subtypes kept in memory.</summary>
public sealed class InMemoryMonsterTypeRepository : IMonsterTypeRepository
{
    public List<LookupEntry> Types { get; } = [];

    public List<LookupEntry> Subtypes { get; } = [];

    public IReadOnlyList<LookupEntry> GetTypes() => Types;

    public IReadOnlyList<LookupEntry> GetSubtypes() => Subtypes;

    public void SaveType(LookupEntry type) => Types.Add(type);

    public void SaveSubtype(LookupEntry subtype) => Subtypes.Add(subtype);

    public void DeleteType(Guid typeId) => Types.RemoveAll(type => type.Id == typeId);

    public void DeleteSubtype(Guid subtypeId) => Subtypes.RemoveAll(subtype => subtype.Id == subtypeId);
}
