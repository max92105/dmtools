using System.Diagnostics;
using System.Globalization;
using DMTools.Core.Monsters;
using DMTools.Domain;
using DMTools.Domain.Monsters;
using DMTools.Migrations.FiveETools.Mapping;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Migrations;

/// <summary>
/// Imports every monster of the 5e.tools bestiary data ("5eTools - Bestiary" folder):
/// resolves "_copy" monsters and templates, converts them to DM Tools objects and inserts them.
/// Monsters whose name already exists in the database are skipped (your SRD / homebrew monsters are untouched).
/// What could not be mapped is written to FiveEToolsImport.log, in the data folder.
/// </summary>
public sealed partial class ImportBestiary : Migration
{
    private const string LogFileName = "FiveEToolsImport.log";

    public override long Version => 1794787200;

    public override string Description => "Import the 5e.tools bestiary (all sources, with lair actions and copies resolved)";

    public override void Up(ILiteDatabase database, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(database);
        var timer = Stopwatch.StartNew();
        string folder = FiveEToolsDataFolder.Find("5eTools - Bestiary", "DMTOOLS_BESTIARY_PATH");
        FiveEToolsImportLog.Folder(logger, "Data", folder);

        List<JObject> entries = [.. FiveEToolsFiles.Entries(folder, "bestiary-*.json", "monster")];
        List<JObject> templates = ReadArray(Path.Combine(folder, "traits.json"), "trait");
        List<JObject> legendaryGroups = ReadArray(Path.Combine(folder, "meta.json"), "legendaryGroup");
        LogLoaded(logger, entries.Count, legendaryGroups.Count, templates.Count);

        var import = new BestiaryImport(
            new FiveEToolsCopyResolver(entries, templates),
            new FiveEToolsCopyResolver(legendaryGroups, null),
            legendaryGroups,
            [.. database.Monsters().FindAll().Select(monster => (monster.Name ?? "").Trim())]);
        import.MapAll(entries);

        UseStoredTypeNames(database, import.Mapped);
        Insert(database, import.Mapped);
        EnsureIndexes(database);

        // The report never fails the migration: the data is already inserted.
        string logPath = WriteLog(import.Report(), folder);
        int actions = import.Mapped.Sum(monster => monster.Actions.Count);
        int traits = import.Mapped.Sum(monster => monster.SpecialAbilities.Count);
        LogImported(logger, import.Mapped.Count, actions, traits);
        LogSkipped(logger, import.Skipped, import.Failed, import.Notes.Count);
        double seconds = Math.Round(timer.Elapsed.TotalSeconds, 1);
        LogDetails(logger, logPath, seconds);
    }

    private static List<JObject> ReadArray(string path, string arrayName) =>
        File.Exists(path) ? [.. FiveEToolsFiles.Entries(path, arrayName)] : [];

    /// <summary>Each type and subtype in the casing of the lists, the new ones added to them.</summary>
    private static void UseStoredTypeNames(ILiteDatabase database, List<MappedMonster> mapped)
    {
        Dictionary<string, string> typeNames = EnsureLookupNames(database.MonsterTypes(), MonsterTypes.Defaults, mapped.Select(monster => monster.Monster.Type));
        Dictionary<string, string> subtypeNames = EnsureLookupNames(database.MonsterSubtypes(), MonsterSubtypes.Defaults, mapped.Select(monster => monster.Monster.Subtype));
        foreach (Monster monster in mapped.Select(monster => monster.Monster))
        {
            monster.Type = typeNames.GetValueOrDefault(monster.Type, monster.Type);
            monster.Subtype = subtypeNames.GetValueOrDefault(monster.Subtype, monster.Subtype);
        }
    }

    /// <summary>
    /// Makes sure every used type / subtype exists in the list (seeding the defaults first if the list
    /// was never created, like the app does). Returns name → stored casing.
    /// </summary>
    private static Dictionary<string, string> EnsureLookupNames(ILiteCollection<LookupEntry> collection, IEnumerable<string> defaults, IEnumerable<string?> used)
    {
        if (collection.Count() == 0)
        {
            collection.InsertBulk(defaults.Where(name => !string.IsNullOrEmpty(name)).Select(name => new LookupEntry { Id = Guid.NewGuid(), Name = name }));
        }

        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in collection.FindAll().Select(entry => entry.Name).Where(name => !string.IsNullOrEmpty(name)))
        {
            names[name] = name;
        }

        List<string> added = [.. used.OfType<string>().Where(name => !string.IsNullOrWhiteSpace(name) && !names.ContainsKey(name)).Distinct(StringComparer.OrdinalIgnoreCase)];
        collection.InsertBulk(added.Select(name => new LookupEntry { Id = Guid.NewGuid(), Name = name }));
        added.ForEach(name => names[name] = name);
        return names;
    }

    private static void Insert(ILiteDatabase database, List<MappedMonster> mapped)
    {
        database.Monsters().InsertBulk(mapped.Select(monster => monster.Monster));
        database.AbilityScores().InsertBulk(mapped.SelectMany(monster => monster.Characteristics));
        database.MonsterSkills().InsertBulk(mapped.SelectMany(monster => monster.Skills));
        database.MonsterTraits().InsertBulk(mapped.SelectMany(monster => monster.SpecialAbilities));
        database.MonsterActions().InsertBulk(mapped.SelectMany(monster => monster.Actions));
        database.ArmorClassEntries().InsertBulk(mapped.SelectMany(monster => monster.ArmorClassEntries));
        database.MonsterSpeeds().InsertBulk(mapped.SelectMany(monster => monster.Speeds));
        database.MonsterSenses().InsertBulk(mapped.SelectMany(monster => monster.Senses));
        database.DamageModifiers().InsertBulk(mapped.SelectMany(monster => monster.DamageModifiers));
    }

    private static void EnsureIndexes(ILiteDatabase database)
    {
        database.Monsters().EnsureIndex(monster => monster.Name);
        database.AbilityScores().EnsureIndex(part => part.MonsterId);
        database.MonsterSkills().EnsureIndex(part => part.MonsterId);
        database.MonsterTraits().EnsureIndex(part => part.MonsterId);
        database.MonsterActions().EnsureIndex(part => part.MonsterId);
        database.ArmorClassEntries().EnsureIndex(part => part.MonsterId);
        database.MonsterSpeeds().EnsureIndex(part => part.MonsterId);
        database.MonsterSenses().EnsureIndex(part => part.MonsterId);
        database.DamageModifiers().EnsureIndex(part => part.MonsterId);
    }

    /// <summary>The log in the data folder, else in the temporary folder; the path written, or why there is none.</summary>
    private static string WriteLog(List<string> lines, string dataFolder)
    {
        foreach (string folder in new[] { dataFolder, Path.GetTempPath() })
        {
            string path = Path.Combine(folder, LogFileName);
            try
            {
                File.WriteAllLines(path, lines);
                return path;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Try the next folder.
            }
        }

        return "(log could not be written)";
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{Monsters} monster entries, {Groups} legendary groups, {Templates} templates")]
    private static partial void LogLoaded(ILogger logger, int monsters, int groups, int templates);

    [LoggerMessage(Level = LogLevel.Information, Message = "Imported {Monsters} monsters ({Actions} actions, {Traits} traits)")]
    private static partial void LogImported(ILogger logger, int monsters, int actions, int traits);

    [LoggerMessage(Level = LogLevel.Information, Message = "Skipped {Skipped} (already in database), failed {Failed}, {Notes} notes")]
    private static partial void LogSkipped(ILogger logger, int skipped, int failed, int notes);

    [LoggerMessage(Level = LogLevel.Information, Message = "Details: {LogPath}; done in {Seconds} s")]
    private static partial void LogDetails(ILogger logger, string logPath, double seconds);

    /// <summary>The monsters mapped from the bestiary, and what the import log says about them.</summary>
    private sealed class BestiaryImport(
        FiveEToolsCopyResolver resolver, FiveEToolsCopyResolver groupResolver, List<JObject> legendaryGroups, HashSet<string> existingNames)
    {
        private readonly Dictionary<string, JObject> _legendaryGroups = ResolvedGroups(groupResolver, legendaryGroups);
        private readonly HashSet<string> _existingNames = new(existingNames, StringComparer.OrdinalIgnoreCase);

        public List<MappedMonster> Mapped { get; } = [];

        /// <summary>Warnings and failures, one line each ("Goblin (MM): Sense not mapped: ...").</summary>
        public List<string> Notes { get; } = [];

        public int Skipped { get; private set; }

        public int Failed { get; private set; }

        public void MapAll(IEnumerable<JObject> entries)
        {
            foreach (JObject entry in entries)
            {
                Map(entry);
            }

            Notes.AddRange(resolver.Warnings);
            Notes.AddRange(groupResolver.Warnings);
        }

        /// <summary>The lines of the import log: when, the counts, then the notes.</summary>
        public List<string> Report() =>
        [
            $"5e.tools import — {DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}",
            $"Imported: {Mapped.Count}   Skipped (name already in database): {Skipped}   Failed: {Failed}",
            "",
            .. Notes,
        ];

        private static Dictionary<string, JObject> ResolvedGroups(FiveEToolsCopyResolver groupResolver, List<JObject> legendaryGroups)
        {
            var groups = new Dictionary<string, JObject>(StringComparer.OrdinalIgnoreCase);
            foreach (JObject group in legendaryGroups)
            {
                groups[FiveEToolsCopyResolver.Key((string?)group["name"], (string?)group["source"])] = groupResolver.Resolve(group);
            }

            return groups;
        }

        private void Map(JObject entry)
        {
            if (_existingNames.Contains(((string?)entry["name"] ?? "").Trim()))
            {
                Skipped++;
                return;
            }

            string label = FiveEToolsText.Label(entry);
            MappedMonster? mapped = SkipBadEntry.Map(
                () =>
                {
                    JObject monster = resolver.Resolve(entry);
                    return FiveEToolsMonsterMapper.Map(monster, LegendaryGroup(monster, label));
                },
                reason =>
                {
                    Failed++;
                    Notes.Add($"{label}: NOT IMPORTED — {reason}");
                });
            if (mapped == null)
            {
                return;
            }

            // A number DM Tools cannot keep (it could not be saved, nor given to a friend in an archive): left out.
            IReadOnlyList<string> outOfRange = ArchiveNumberLimits.Problems(mapped.StatBlock());
            if (outOfRange.Count > 0)
            {
                Failed++;
                Notes.Add($"{label}: NOT IMPORTED — {ArchiveNumberLimits.Describe(outOfRange)}");
            }
            else
            {
                Mapped.Add(mapped);
                Notes.AddRange(mapped.Warnings.Select(warning => label + ": " + warning));
            }
        }

        /// <summary>The monster's legendary group (lair actions, regional effects), or null; a group not found is noted.</summary>
        private JObject? LegendaryGroup(JObject monster, string label)
        {
            if (monster["legendaryGroup"] is not JObject reference)
            {
                return null;
            }

            JObject? group = _legendaryGroups.GetValueOrDefault(FiveEToolsCopyResolver.Key((string?)reference["name"], (string?)reference["source"]));
            if (group == null)
            {
                Notes.Add($"{label}: legendary group \"{FiveEToolsText.ValueText(reference["name"])}\" not found.");
            }

            return group;
        }
    }
}
