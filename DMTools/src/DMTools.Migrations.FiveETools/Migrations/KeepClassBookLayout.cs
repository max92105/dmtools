using DMTools.Domain.Classes;
using DMTools.Migrations.FiveETools.Mapping;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Migrations;

/// <summary>
/// Gives the text of the 5e.tools classes and subclasses (imported by 1794787500) the layout of the book, for the
/// PDF export: "## " / "### " headings in the class lore, "Sidebar: " boxes, "&gt; " quotes and *spell names*
/// (FiveEToolsText.RenderBook). The first import flattened all of these into plain lines.
/// A text is replaced only while it is still exactly as 1794787500 imported it: text edited in DM Tools is kept.
/// </summary>
public sealed partial class KeepClassBookLayout : Migration
{
    public override long Version => 1794788000;

    public override string Description => "Classes: keep the book layout of their text (headings, sidebars, quotes)";

    public override void Up(ILiteDatabase database, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(database);
        List<CharacterClass> classes = [.. database.CharacterClasses().FindAll()];
        if (!classes.Any(characterClass => characterClass.Source != "Homebrew"))
        {
            LogNothingToDo(logger);
            return;
        }

        var stored = new StoredClasses(database, classes, [.. database.Subclasses().FindAll()]);
        var texts = new ImportedTextReplacer();
        string folder = FiveEToolsDataFolder.Find("5etools - Classes", "DMTOOLS_CLASSES_PATH");
        foreach (JObject fiveEToolsClass in Directory.GetFiles(folder, "class-*.json").Order(StringComparer.Ordinal)
            .SelectMany(file => FiveEToolsText.ArrayOf(JObject.Parse(File.ReadAllText(file))["class"]).OfType<JObject>()))
        {
            UpdateClass(fiveEToolsClass, stored, texts, logger);
        }

        LogDone(logger, texts.Updated, texts.Same, texts.Kept);
    }

    private static void UpdateClass(JObject fiveEToolsClass, StoredClasses stored, ImportedTextReplacer texts, ILogger logger)
    {
        PlainAndBook<CharacterClass>? mapped = SkipBadEntry.Map(
            () => new PlainAndBook<CharacterClass>(FiveEToolsClassMapper.MapClass(fiveEToolsClass, bookText: false), FiveEToolsClassMapper.MapClass(fiveEToolsClass, bookText: true)),
            reason => LogClassSkipped(logger, (string?)fiveEToolsClass["name"], (string?)fiveEToolsClass["source"], reason));
        CharacterClass? storedClass = mapped == null ? null : stored.Class(mapped.Plain);
        if (mapped == null || storedClass == null)
        {
            return;
        }

        if (ReplaceTexts(storedClass, mapped, texts))
        {
            stored.Update(storedClass);
        }

        foreach (JObject fiveEToolsSubclass in FiveEToolsText.ArrayOf(fiveEToolsClass["subclasses"]).OfType<JObject>())
        {
            UpdateSubclass(fiveEToolsSubclass, mapped.Plain, storedClass, stored, texts, logger);
        }
    }

    private static void UpdateSubclass(
        JObject fiveEToolsSubclass, CharacterClass plainClass, CharacterClass storedClass, StoredClasses stored, ImportedTextReplacer texts, ILogger logger)
    {
        PlainAndBook<Subclass>? mapped = SkipBadEntry.Map(
            () => new PlainAndBook<Subclass>(
                FiveEToolsClassMapper.MapSubclass(fiveEToolsSubclass, plainClass, bookText: false),
                FiveEToolsClassMapper.MapSubclass(fiveEToolsSubclass, plainClass, bookText: true)),
            reason => LogSubclassSkipped(logger, plainClass.Name, (string?)fiveEToolsSubclass["name"], (string?)fiveEToolsSubclass["source"], reason));
        Subclass? storedSubclass = mapped == null ? null : stored.Subclass(storedClass, mapped.Plain);
        if (mapped != null && storedSubclass != null && ReplaceTexts(storedSubclass, mapped, texts))
        {
            stored.Update(storedSubclass);
        }
    }

    private static bool ReplaceTexts(CharacterClass stored, PlainAndBook<CharacterClass> mapped, ImportedTextReplacer texts)
    {
        bool descriptionReplaced = texts.TryReplace(stored.Description, mapped.Plain.Description, mapped.Book.Description, out string? description);
        bool featuresReplaced = texts.TryReplaceFeatures(stored.Features, mapped.Plain.Features, mapped.Book.Features, out List<ClassFeature>? features);
        stored.Description = description ?? stored.Description;
        stored.Features = features ?? stored.Features;
        return descriptionReplaced || featuresReplaced;
    }

    private static bool ReplaceTexts(Subclass stored, PlainAndBook<Subclass> mapped, ImportedTextReplacer texts)
    {
        bool descriptionReplaced = texts.TryReplace(stored.Description, mapped.Plain.Description, mapped.Book.Description, out string? description);
        bool featuresReplaced = texts.TryReplaceFeatures(stored.Features, mapped.Plain.Features, mapped.Book.Features, out List<ClassFeature>? features);
        stored.Description = description ?? stored.Description;
        stored.Features = features ?? stored.Features;
        return descriptionReplaced || featuresReplaced;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "No imported classes: nothing to do")]
    private static partial void LogNothingToDo(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Name} ({Source}) skipped: {Reason}")]
    private static partial void LogClassSkipped(ILogger logger, string? name, string? source, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{ClassName}: {Name} ({Source}) skipped: {Reason}")]
    private static partial void LogSubclassSkipped(ILogger logger, string className, string? name, string? source, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Updated} texts updated, {Same} already right, {Kept} edited in DM Tools and kept as they are")]
    private static partial void LogDone(ILogger logger, int updated, int same, int kept);

    /// <summary>A class or subclass mapped twice: with the plain text of the first import, and with the book's layout.</summary>
    private sealed record PlainAndBook<T>(T Plain, T Book);

    /// <summary>The classes and subclasses of the database, found by name and source as the import wrote them.</summary>
    private sealed class StoredClasses(ILiteDatabase database, List<CharacterClass> classes, List<Subclass> subclasses)
    {
        public CharacterClass? Class(CharacterClass imported) =>
            classes.FirstOrDefault(stored => stored.Name == imported.Name && stored.Source == imported.Source);

        public Subclass? Subclass(CharacterClass storedClass, Subclass imported) =>
            subclasses.FirstOrDefault(stored => stored.ClassId == storedClass.Id && stored.Name == imported.Name && stored.Source == imported.Source);

        public void Update(CharacterClass characterClass) => database.CharacterClasses().Update(characterClass);

        public void Update(Subclass subclass) => database.Subclasses().Update(subclass);
    }
}
