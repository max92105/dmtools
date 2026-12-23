using DMTools.Core.Persistence;
using DMTools.Domain.Feats;
using DMTools.Persistence.Documents;

namespace DMTools.Persistence.Repositories;

internal sealed class FeatRepository(DatabaseConnection connection) : IFeatRepository
{
    public IReadOnlyList<Feat> GetAll() =>
        connection.Read(database => database.Feats().FindAll().OrderBy(feat => feat.Name, TextOrder.Names).ToList());

    public void Save(Feat feat) => connection.Write(database => database.Feats().Upsert(feat));

    public void Delete(Guid featId) => connection.Write(database => database.Feats().Delete(featId));
}
