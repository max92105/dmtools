using DMTools.Domain;

namespace DMTools.Core.Persistence;

/// <summary>The user's lists of monster types and subtypes.</summary>
public interface IMonsterTypeRepository
{
    /// <summary>The monster types, by name.</summary>
    IReadOnlyList<LookupEntry> GetTypes();

    /// <summary>The monster subtypes, by name.</summary>
    IReadOnlyList<LookupEntry> GetSubtypes();

    /// <summary>Creates or updates a monster type.</summary>
    void SaveType(LookupEntry type);

    /// <summary>Creates or updates a monster subtype.</summary>
    void SaveSubtype(LookupEntry subtype);

    void DeleteType(Guid typeId);

    void DeleteSubtype(Guid subtypeId);
}
