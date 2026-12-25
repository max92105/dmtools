using DMTools.Domain.Loot;
using DMTools.Migrations.FiveETools.Mapping;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Migrations;

/// <summary>
/// Completes the item library of a database that was filled by the first item import, which read an older
/// and smaller 5e.tools data set and knew nothing of the magic variants (magicvariants.json): adds every
/// item of the "5etools - Items" folder that is not in the database yet (same name and source).
/// Items already present are left untouched, so their ids, loot table links and your edits are kept.
/// </summary>
public sealed partial class ImportMissingItems : Migration
{
    public override long Version => 1794787600;

    public override string Description => "Import the missing 5e.tools items (all books, magic variants, mundane item groups)";

    public override void Up(ILiteDatabase database, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(database);
        string folder = FiveEToolsItemLoader.FindDataFolder();
        LogFolder(logger, folder);

        ILiteCollection<Item> items = database.Items();
        var existing = new HashSet<string>(items.FindAll().Select(Key), StringComparer.OrdinalIgnoreCase);
        int before = items.Count();

        var warnings = new List<string>();
        List<JObject> loaded = FiveEToolsItemLoader.Load(folder, warnings);
        var missing = new List<Item>();
        int failed = 0;
        foreach (JObject entry in loaded)
        {
            Item? item = SkipBadEntry.Map(
                () => FiveEToolsItemMapper.Map(entry),
                reason => LogItemFailed(logger, (string?)entry["name"], (string?)entry["source"], reason));
            if (item == null)
            {
                failed++;
            }
            else if (!existing.Contains(Key(item)))
            {
                missing.Add(item);
            }
        }

        warnings.ForEach(warning => LogLoaderWarning(logger, warning));
        items.InsertBulk(missing);
        items.EnsureIndex(item => item.Name);
        int total = items.Count();
        LogImported(logger, loaded.Count, before, missing.Count, failed, total);
    }

    private static string Key(Item item) => FiveEToolsCopyResolver.Key(item.Name, item.Source);

    [LoggerMessage(Level = LogLevel.Information, Message = "Data folder: {Folder}")]
    private static partial void LogFolder(ILogger logger, string folder);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Name} ({Source}) NOT IMPORTED: {Reason}")]
    private static partial void LogItemFailed(ILogger logger, string? name, string? source, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Warning}")]
    private static partial void LogLoaderWarning(ILogger logger, string warning);

    [LoggerMessage(Level = LogLevel.Information, Message = "5e.tools lists {Listed} items; {Present} were already in the database, {Added} added, {Failed} failed. The item library now holds {Total} items")]
    private static partial void LogImported(ILogger logger, int listed, int present, int added, int failed, int total);
}
