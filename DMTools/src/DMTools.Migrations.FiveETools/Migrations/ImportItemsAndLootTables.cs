using DMTools.Domain.Loot;
using DMTools.Migrations.FiveETools.Mapping;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Extensions.Logging;

namespace DMTools.Migrations.FiveETools.Migrations;

/// <summary>
/// Imports the 5e.tools item data ("5etools - Items" folder): every item the site lists (see
/// <see cref="FiveEToolsItemLoader"/>), plus the Dungeon Master's Guide loot tables (Magic Item Tables A-I,
/// gemstones, art objects). Each part is skipped when the database already has it.
/// </summary>
public sealed partial class ImportItemsAndLootTables : Migration
{
    public override long Version => 1794787300;

    public override string Description => "Import the 5e.tools items and the DMG loot tables";

    public override void Up(ILiteDatabase database, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(database);
        string folder = FiveEToolsItemLoader.FindDataFolder();
        LogFolder(logger, folder);

        List<Item> items = ImportItems(database, folder, logger);
        if (database.LootTables().Count(table => table.Source == LootTable.DungeonMastersGuideSource) > 0)
        {
            LogLootTablesPresent(logger);
            return;
        }

        string loot = Path.Combine(folder, "loot.json");
        if (File.Exists(loot))
        {
            ImportLootTables(database, loot, items, logger);
        }
    }

    /// <summary>The items of the data folder, imported when the database has none; otherwise the database's items.</summary>
    private static List<Item> ImportItems(ILiteDatabase database, string folder, ILogger logger)
    {
        ILiteCollection<Item> collection = database.Items();
        if (collection.Count() > 0)
        {
            LogItemsPresent(logger);
            return [.. collection.FindAll()];
        }

        var warnings = new List<string>();
        List<Item> items = SkipBadEntry.MapAll(
            FiveEToolsItemLoader.Load(folder, warnings),
            FiveEToolsItemMapper.Map,
            (entry, reason) => LogItemNotImported(logger, (string?)entry["name"], (string?)entry["source"], reason));
        warnings.ForEach(warning => LogLoaderWarning(logger, warning));

        collection.InsertBulk(items);
        collection.EnsureIndex(item => item.Name);
        int magic = items.Count(item => item.IsMagic);
        LogItemsImported(logger, items.Count, magic);
        return items;
    }

    private static void ImportLootTables(ILiteDatabase database, string loot, List<Item> items, ILogger logger)
    {
        var builder = new FiveEToolsLootTableBuilder(items);
        builder.AddMagicItemTables(FiveEToolsFiles.Entries(loot, "magicitems"));
        builder.AddListTables(FiveEToolsFiles.Entries(loot, "gemstones"), "Gemstones");
        builder.AddListTables(FiveEToolsFiles.Entries(loot, "artobjects"), "Art Objects");

        database.LootTables().InsertBulk(builder.Tables);
        database.LootTableEntries().InsertBulk(builder.Entries);
        database.LootTableEntries().EnsureIndex(entry => entry.LootTableId);
        int linked = builder.Entries.Count(entry => entry.HasItem());
        LogLootTablesCreated(logger, builder.Tables.Count, builder.Entries.Count, linked);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Data folder: {Folder}")]
    private static partial void LogFolder(ILogger logger, string folder);

    [LoggerMessage(Level = LogLevel.Information, Message = "Items already present: item import skipped")]
    private static partial void LogItemsPresent(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Name} ({Source}) not imported: {Reason}")]
    private static partial void LogItemNotImported(ILogger logger, string? name, string? source, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Warning}")]
    private static partial void LogLoaderWarning(ILogger logger, string warning);

    [LoggerMessage(Level = LogLevel.Information, Message = "Imported {Count} items ({Magic} magic)")]
    private static partial void LogItemsImported(ILogger logger, int count, int magic);

    [LoggerMessage(Level = LogLevel.Information, Message = "DMG loot tables already present: skipped")]
    private static partial void LogLootTablesPresent(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Created {Tables} DMG loot tables ({Entries} entries, {Linked} linked to items)")]
    private static partial void LogLootTablesCreated(ILogger logger, int tables, int entries, int linked);
}
