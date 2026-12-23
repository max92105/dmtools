using DMTools.Domain;
using DMTools.Domain.Monsters;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Extensions.Logging;

namespace DMTools.Migrations.Migrations;

/// <summary>
/// Writes each monster's type and subtype as the lists of monster types and subtypes write them ("beast" becomes
/// "Beast"), and starts those lists with the books' types when they are empty. DM Tools 1.x did this at every start.
/// Only the type and subtype fields of a monster are written.
/// </summary>
public sealed partial class CanonicalMonsterTypeCasing : Migration
{
    private const string TypeField = nameof(Monster.Type);
    private const string SubtypeField = nameof(Monster.Subtype);

    public override long Version => 1794788300;

    public override string Description => "Monster types and subtypes written as in their lists";

    public override void Up(ILiteDatabase database, ILogger logger)
    {
        Dictionary<string, string> types = CanonicalNames(StartIfEmpty(database.MonsterTypes(), MonsterTypes.Defaults));
        Dictionary<string, string> subtypes = CanonicalNames(StartIfEmpty(database.MonsterSubtypes(), MonsterSubtypes.Defaults));

        ILiteCollection<BsonDocument> monsters = database.GetCollection(database.Monsters().Name);
        List<BsonDocument> changed = [.. monsters.FindAll().Where(monster => Recase(monster, TypeField, types) | Recase(monster, SubtypeField, subtypes))];
        monsters.Update(changed);

        LogChanged(logger, changed.Count);
    }

    private static List<LookupEntry> StartIfEmpty(ILiteCollection<LookupEntry> list, IReadOnlyList<string> defaults)
    {
        if (list.Count() == 0)
        {
            list.InsertBulk(defaults.Select(name => new LookupEntry { Name = name }));
        }

        return [.. list.FindAll()];
    }

    // Names that differ only by case were possible in DM Tools 1.x; the first in alphabetical order wins.
    private static Dictionary<string, string> CanonicalNames(List<LookupEntry> entries) =>
        entries
            .Where(entry => entry.Name.Length > 0)
            .OrderBy(entry => entry.Name, StringComparer.Ordinal)
            .GroupBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Name, StringComparer.OrdinalIgnoreCase);

    private static bool Recase(BsonDocument monster, string field, Dictionary<string, string> canonicalNames)
    {
        if (!monster.TryGetValue(field, out BsonValue? value) || !value.IsString
            || !canonicalNames.TryGetValue(value.AsString, out string? canonical) || canonical == value.AsString)
        {
            return false;
        }

        monster[field] = canonical;
        return true;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Monster types: {Changed} monsters written as in the lists")]
    private static partial void LogChanged(ILogger logger, int changed);
}
