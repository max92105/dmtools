using DMTools.Domain.Feats;

namespace DMTools.Core.Persistence;

/// <summary>The feats: imported and homebrew.</summary>
public interface IFeatRepository
{
    /// <summary>Every feat, by name.</summary>
    IReadOnlyList<Feat> GetAll();

    /// <summary>Creates or updates a feat.</summary>
    void Save(Feat feat);

    void Delete(Guid featId);
}
