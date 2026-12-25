using DMTools.Domain.Feats;
using DMTools.Domain.Loot;
using DMTools.Domain.Spells;
using DMTools.Migrations.FiveETools.Mapping;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Migrations;

/// <summary>
/// Imports the 5e.tools spells ("5etools - Spells", used for spell scrolls) and feats ("5etools - Feats"),
/// and the Dungeon Master's Guide treasure tables (individual treasure and hoards, from "5etools - Items/loot.json").
/// Each part is skipped when the database already has it; homebrew feats do not count, and are never touched.
/// </summary>
public sealed partial class ImportSpellsFeatsAndTreasureTables : Migration
{
    public override long Version => 1794787400;

    public override string Description => "Import the 5e.tools spells and feats, and the DMG treasure tables";

    public override void Up(ILiteDatabase database, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(database);
        ImportSpells(database, logger);
        ImportFeats(database, logger);
        ImportTreasureTables(database, logger);
    }

    private static void ImportSpells(ILiteDatabase database, ILogger logger)
    {
        ILiteCollection<Spell> collection = database.Spells();
        if (collection.Count() > 0)
        {
            LogAlreadyPresent(logger, "Spells");
            return;
        }

        string folder = FiveEToolsDataFolder.Find("5etools - Spells", "DMTOOLS_SPELLS_PATH");
        LogFolder(logger, "Spells", folder);
        List<Spell> spells = SkipBadEntry.MapAll(
            FiveEToolsFiles.Entries(folder, "spells-*.json", "spell"), FiveEToolsSpellMapper.Map, (entry, reason) => LogNotImported(logger, entry, reason));

        collection.InsertBulk(spells);
        collection.EnsureIndex(spell => spell.Name);
        collection.EnsureIndex(spell => spell.Level);
        LogImported(logger, spells.Count, "spells");
    }

    private static void ImportFeats(ILiteDatabase database, ILogger logger)
    {
        ILiteCollection<Feat> collection = database.Feats();
        if (collection.Count(feat => feat.Source != "Homebrew") > 0)
        {
            LogAlreadyPresent(logger, "Feats");
            return;
        }

        string folder = FiveEToolsDataFolder.Find("5etools - Feats", "DMTOOLS_FEATS_PATH");
        LogFolder(logger, "Feats", folder);
        List<Feat> feats = SkipBadEntry.MapAll(
            FiveEToolsFiles.Entries(Path.Combine(folder, "feats.json"), "feat"), FiveEToolsFeatMapper.Map, (entry, reason) => LogNotImported(logger, entry, reason));

        collection.InsertBulk(feats);
        collection.EnsureIndex(feat => feat.Name);
        LogImported(logger, feats.Count, "feats");
    }

    private static void ImportTreasureTables(ILiteDatabase database, ILogger logger)
    {
        ILiteCollection<TreasureTable> collection = database.TreasureTables();
        if (collection.Count() > 0)
        {
            LogAlreadyPresent(logger, "Treasure tables");
            return;
        }

        string loot = Path.Combine(FiveEToolsDataFolder.Find("5etools - Items", "DMTOOLS_ITEMS_PATH"), "loot.json");
        List<TreasureTable> tables =
        [
            .. FiveEToolsFiles.Entries(loot, "individual").Select(table => FiveEToolsTreasureTableMapper.Map(table, TreasureTable.IndividualKind)),
            .. FiveEToolsFiles.Entries(loot, "hoard").Select(table => FiveEToolsTreasureTableMapper.Map(table, TreasureTable.HoardKind)),
        ];

        collection.InsertBulk(tables);
        LogImported(logger, tables.Count, "treasure tables (individual and hoard)");
    }

    private static void LogNotImported(ILogger logger, JObject entry, string reason) =>
        LogNotImported(logger, (string?)entry["name"], (string?)entry["source"], reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Part} already present: skipped")]
    private static partial void LogAlreadyPresent(ILogger logger, string part);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Part} folder: {Folder}")]
    private static partial void LogFolder(ILogger logger, string part, string folder);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Name} ({Source}) not imported: {Reason}")]
    private static partial void LogNotImported(ILogger logger, string? name, string? source, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "Imported {Count} {What}")]
    private static partial void LogImported(ILogger logger, int count, string what);
}
