using DMTools.Core.Persistence;
using DMTools.Domain;
using DMTools.Persistence.Documents;

namespace DMTools.Persistence.Repositories;

internal sealed class MonsterTypeRepository(DatabaseConnection connection) : IMonsterTypeRepository
{
    public IReadOnlyList<LookupEntry> GetTypes() =>
        connection.Read(database => database.MonsterTypes().FindAll().OrderBy(type => type.Name, TextOrder.Names).ToList());

    public IReadOnlyList<LookupEntry> GetSubtypes() =>
        connection.Read(database => database.MonsterSubtypes().FindAll().OrderBy(subtype => subtype.Name, TextOrder.Names).ToList());

    public void SaveType(LookupEntry type) => connection.Write(database => database.MonsterTypes().Upsert(type));

    public void SaveSubtype(LookupEntry subtype) => connection.Write(database => database.MonsterSubtypes().Upsert(subtype));

    public void DeleteType(Guid typeId) => connection.Write(database => database.MonsterTypes().Delete(typeId));

    public void DeleteSubtype(Guid subtypeId) => connection.Write(database => database.MonsterSubtypes().Delete(subtypeId));
}
