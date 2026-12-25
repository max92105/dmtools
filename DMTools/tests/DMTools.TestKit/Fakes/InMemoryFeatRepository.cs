using DMTools.Core.Persistence;
using DMTools.Domain.Feats;

namespace DMTools.TestKit.Fakes;

/// <summary>Feats kept in memory, by name as the real repository gives them, as copies.</summary>
public sealed class InMemoryFeatRepository : IFeatRepository
{
    private readonly Dictionary<Guid, Feat> _feats = [];

    public IReadOnlyList<Feat> GetAll() =>
        [.. _feats.Values.OrderBy(feat => feat.Name, StringComparer.OrdinalIgnoreCase).Select(Copy)];

    public void Save(Feat feat) => _feats[feat.Id] = Copy(feat);

    public void Delete(Guid featId) => _feats.Remove(featId);

    /// <summary>The feat as stored; null when there is none with this id.</summary>
    public Feat? Find(Guid featId) => _feats.TryGetValue(featId, out Feat? feat) ? Copy(feat) : null;

    private static Feat Copy(Feat feat) => new()
    {
        Id = feat.Id,
        Name = feat.Name,
        Source = feat.Source,
        Prerequisite = feat.Prerequisite,
        AbilityIncrease = feat.AbilityIncrease,
        Description = feat.Description,
    };
}
