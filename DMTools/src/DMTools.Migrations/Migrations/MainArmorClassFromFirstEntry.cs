using DMTools.Domain.Monsters;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Extensions.Logging;

namespace DMTools.Migrations.Migrations;

/// <summary>
/// Gives each monster the armor class of its first armor class entry: the monster's own armor class is only a copy of
/// it, for lists. DM Tools 1.x did this at every start. Only that field of the monster is written.
/// </summary>
public sealed partial class MainArmorClassFromFirstEntry : Migration
{
    private const string ArmorClassField = nameof(Monster.ArmorClass);

    public override long Version => 1794788200;

    public override string Description => "Monster armor class copied from its first armor class entry";

    public override void Up(ILiteDatabase database, ILogger logger)
    {
        Dictionary<Guid, int> firstEntryValue = database.ArmorClassEntries().FindAll()
            .GroupBy(entry => entry.MonsterId)
            .ToDictionary(group => group.Key, group => group.OrderBy(entry => entry.SortOrder).First().Value);

        ILiteCollection<BsonDocument> monsters = database.GetCollection(database.Monsters().Name);
        List<BsonDocument> changed = [.. monsters.FindAll().Where(monster => DiffersFromFirstEntry(monster, firstEntryValue))];
        changed.ForEach(monster => monster[ArmorClassField] = firstEntryValue[monster["_id"].AsGuid]);
        monsters.Update(changed);

        LogChanged(logger, changed.Count);
    }

    private static bool DiffersFromFirstEntry(BsonDocument monster, Dictionary<Guid, int> firstEntryValue) =>
        firstEntryValue.TryGetValue(monster["_id"].AsGuid, out int value) && monster[ArmorClassField].AsInt32 != value;

    [LoggerMessage(Level = LogLevel.Information, Message = "Monster armor classes: {Changed} copied from their first entry")]
    private static partial void LogChanged(ILogger logger, int changed);
}
