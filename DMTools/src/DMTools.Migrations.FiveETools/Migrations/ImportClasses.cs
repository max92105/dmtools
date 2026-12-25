using DMTools.Domain.Classes;
using DMTools.Migrations.FiveETools.Mapping;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Migrations;

/// <summary>
/// Imports the 5e.tools classes and subclasses ("5etools - Classes" folder): hit die, proficiencies,
/// class table (with spell slots) and every class / subclass feature. Skipped when the database has a class from a book.
/// </summary>
public sealed partial class ImportClasses : Migration
{
    public override long Version => 1794787500;

    public override string Description => "Import the 5e.tools classes and subclasses";

    public override void Up(ILiteDatabase database, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(database);
        if (database.CharacterClasses().Count(characterClass => characterClass.Source != "Homebrew") > 0)
        {
            LogAlreadyPresent(logger);
            return;
        }

        string folder = FiveEToolsDataFolder.Find("5etools - Classes", "DMTOOLS_CLASSES_PATH");
        LogFolder(logger, folder);

        var classes = new List<CharacterClass>();
        var subclasses = new List<Subclass>();
        foreach (JObject fiveEToolsClass in Directory.GetFiles(folder, "class-*.json").Order(StringComparer.Ordinal)
            .SelectMany(file => FiveEToolsText.ArrayOf(JObject.Parse(File.ReadAllText(file))["class"]).OfType<JObject>()))
        {
            CharacterClass? characterClass = SkipBadEntry.Map(
                () => FiveEToolsClassMapper.MapClass(fiveEToolsClass),
                reason => LogClassFailed(logger, (string?)fiveEToolsClass["name"], (string?)fiveEToolsClass["source"], reason));
            if (characterClass != null)
            {
                classes.Add(characterClass);
                subclasses.AddRange(FiveEToolsText.ArrayOf(fiveEToolsClass["subclasses"]).OfType<JObject>()
                    .Select(subclass => SkipBadEntry.Map(
                        () => FiveEToolsClassMapper.MapSubclass(subclass, characterClass),
                        reason => LogSubclassFailed(logger, characterClass.Name, (string?)subclass["name"], (string?)subclass["source"], reason)))
                    .OfType<Subclass>());
            }
        }

        database.CharacterClasses().InsertBulk(classes);
        database.Subclasses().InsertBulk(subclasses);
        database.CharacterClasses().EnsureIndex(characterClass => characterClass.Name);
        database.Subclasses().EnsureIndex(subclass => subclass.ClassId);
        LogImported(logger, classes.Count, subclasses.Count);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Classes already present: skipped")]
    private static partial void LogAlreadyPresent(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Classes folder: {Folder}")]
    private static partial void LogFolder(ILogger logger, string folder);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Name} ({Source}) not imported: {Reason}")]
    private static partial void LogClassFailed(ILogger logger, string? name, string? source, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{ClassName}: {Name} ({Source}) not imported: {Reason}")]
    private static partial void LogSubclassFailed(ILogger logger, string className, string? name, string? source, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "Imported {Classes} classes and {Subclasses} subclasses")]
    private static partial void LogImported(ILogger logger, int classes, int subclasses);
}
