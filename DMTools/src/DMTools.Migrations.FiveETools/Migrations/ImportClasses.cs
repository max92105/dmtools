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
            FiveEToolsImportLog.AlreadyPresent(logger, "Classes");
            return;
        }

        string folder = FiveEToolsDataFolder.Find("5etools - Classes", "DMTOOLS_CLASSES_PATH");
        FiveEToolsImportLog.Folder(logger, "Classes", folder);

        var classes = new List<CharacterClass>();
        var subclasses = new List<Subclass>();
        foreach (JObject fiveEToolsClass in FiveEToolsFiles.Entries(folder, "class-*.json", "class"))
        {
            CharacterClass? characterClass = SkipBadEntry.Map(
                () => FiveEToolsClassMapper.MapClass(fiveEToolsClass),
                reason => FiveEToolsImportLog.NotImported(logger, FiveEToolsText.Label(fiveEToolsClass), reason));
            if (characterClass != null)
            {
                classes.Add(characterClass);
                subclasses.AddRange(FiveEToolsText.ArrayOf(fiveEToolsClass["subclasses"]).OfType<JObject>()
                    .Select(subclass => SkipBadEntry.Map(
                        () => FiveEToolsClassMapper.MapSubclass(subclass, characterClass),
                        reason => FiveEToolsImportLog.NotImported(logger, characterClass.Name + ": " + FiveEToolsText.Label(subclass), reason)))
                    .OfType<Subclass>());
            }
        }

        database.CharacterClasses().InsertBulk(classes);
        database.Subclasses().InsertBulk(subclasses);
        database.CharacterClasses().EnsureIndex(characterClass => characterClass.Name);
        database.Subclasses().EnsureIndex(subclass => subclass.ClassId);
        LogImported(logger, classes.Count, subclasses.Count);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Imported {Classes} classes and {Subclasses} subclasses")]
    private static partial void LogImported(ILogger logger, int classes, int subclasses);
}
