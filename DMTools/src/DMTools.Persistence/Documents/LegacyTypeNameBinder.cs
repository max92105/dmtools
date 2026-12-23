using System.Collections.Frozen;
using DMTools.Domain.Monsters;
using LiteDB;

namespace DMTools.Persistence.Documents;

/// <summary>
/// Resolves the .NET type names LiteDB stored in some documents (<c>_type</c>). DM Tools 1.x saved a screen object that
/// derives from a stored one (a skill as shown in the skill editor), so LiteDB wrote its type name; reading those
/// documents must give the domain type instead.
/// </summary>
internal sealed class LegacyTypeNameBinder : ITypeNameBinder
{
    private static readonly FrozenDictionary<string, Type> DomainTypeOfLegacyName = new Dictionary<string, Type>
    {
        ["Data.VirtualObject.DisplaySkill, Data"] = typeof(MonsterSkill),
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private readonly DefaultTypeNameBinder _defaultBinder = DefaultTypeNameBinder.Instance;

    public string GetName(Type type) => _defaultBinder.GetName(type);

    public Type GetType(string name) =>
        DomainTypeOfLegacyName.TryGetValue(name, out Type? domainType) ? domainType : _defaultBinder.GetType(name);
}
