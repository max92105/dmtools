// Not yet brought to the standards (phase 7, file by file): this line goes when it is.
#nullable disable
#pragma warning disable

using DMTools.Migrations.FiveETools.Mapping;
using DMTools.Domain;
using DMTools.Domain.Classes;
using DMTools.Domain.Feats;
using DMTools.Domain.HouseRules;
using DMTools.Domain.Loot;
using DMTools.Domain.Monsters;
using DMTools.Domain.Races;
using DMTools.Domain.Rules;
using DMTools.Domain.Spells;
using DMTools.Migrations;
using DMTools.Persistence.Documents;
using Microsoft.Extensions.Logging;
using DMTools.Migrations.FiveETools;
using LiteDB;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace DMTools.Migrations.FiveETools.Migrations
{
    /// <summary>
    /// Imports every monster of the 5e.tools bestiary data ("5eTools - Bestiary" folder):
    /// resolves "_copy" monsters and templates, converts them to DM Tools objects and inserts them.
    /// Monsters whose name already exists in the database are skipped (your SRD / homebrew monsters are untouched).
    /// </summary>
    public class Migration_1794787200 : Migration
    {
        public override long Version => 1794787200;
        public override string Description => "Import the 5e.tools bestiary (all sources, with lair actions and copies resolved)";

        private const string DataFolderName = "5eTools - Bestiary";
        private const string LogFileName = "FiveEToolsImport.log";

        public override void Up(ILiteDatabase db, ILogger logger)
        {
            var timer = Stopwatch.StartNew();
            string folder = FindDataFolder();
            Console.WriteLine("  Data folder: " + folder);

            // ── Load raw data ──
            var raw = new List<JObject>();
            foreach (string file in Directory.GetFiles(folder, "bestiary-*.json").OrderBy(f => f))
                raw.AddRange(((JObject.Parse(File.ReadAllText(file))["monster"] as JArray) ?? new JArray()).OfType<JObject>());

            var templates = ReadArray(Path.Combine(folder, "traits.json"), "trait");
            var legendaryGroupsRaw = ReadArray(Path.Combine(folder, "meta.json"), "legendaryGroup");
            Console.WriteLine($"  {raw.Count} monster entries, {legendaryGroupsRaw.Count} legendary groups, {templates.Count} templates.");

            var resolver = new FiveEToolsCopyResolver(raw, templates);
            var groupResolver = new FiveEToolsCopyResolver(legendaryGroupsRaw, null);
            var legendaryGroups = new Dictionary<string, JObject>(StringComparer.OrdinalIgnoreCase);
            foreach (var g in legendaryGroupsRaw)
                legendaryGroups[FiveEToolsCopyResolver.Key((string)g["name"], (string)g["source"])] = groupResolver.Resolve(g);

            // ── Existing monsters are kept as they are ──
            var monstersCol = db.GetCollection<Monster>("monsters");
            var existingNames = new HashSet<string>(monstersCol.FindAll().Select(m => (m.Name ?? "").Trim()), StringComparer.OrdinalIgnoreCase);

            var log = new List<string>();
            var mapped = new List<MappedMonster>();
            int skipped = 0, failed = 0;

            foreach (var entry in raw)
            {
                string label = $"{entry["name"]} ({entry["source"]})";
                if (existingNames.Contains(((string)entry["name"] ?? "").Trim())) { skipped++; continue; }

                try
                {
                    JObject mon = resolver.Resolve(entry);
                    JObject group = null;
                    if (mon["legendaryGroup"] is JObject lg)
                    {
                        legendaryGroups.TryGetValue(FiveEToolsCopyResolver.Key((string)lg["name"], (string)lg["source"]), out group);
                        if (group == null) log.Add($"{label}: legendary group \"{lg["name"]}\" not found.");
                    }

                    var m = FiveEToolsMonsterMapper.Map(mon, group);
                    mapped.Add(m);
                    log.AddRange(m.Warnings.Select(w => label + ": " + w));
                }
                catch (Exception ex)
                {
                    failed++;
                    log.Add($"{label}: NOT IMPORTED — {ex.Message}");
                }
            }
            log.AddRange(resolver.Warnings);
            log.AddRange(groupResolver.Warnings);

            // ── Configuration lists (types / subtypes) ──
            var typeNames = EnsureConfigList(db, "monster_types", MonsterTypes.Defaults, mapped.Select(m => m.Monster.Type));
            var subtypeNames = EnsureConfigList(db, "monster_subtypes", MonsterSubtypes.Defaults, mapped.Select(m => m.Monster.Subtype));
            foreach (var m in mapped)
            {
                if (m.Monster.Type != null && typeNames.TryGetValue(m.Monster.Type, out string t)) m.Monster.Type = t;
                if (m.Monster.Subtype != null && subtypeNames.TryGetValue(m.Monster.Subtype, out string s)) m.Monster.Subtype = s;
            }

            // ── Insert everything in bulk ──
            monstersCol.InsertBulk(mapped.Select(m => m.Monster));
            db.GetCollection<AbilityScore>("characteristics").InsertBulk(mapped.SelectMany(m => m.Characteristics));
            db.GetCollection<MonsterSkill>("skills").InsertBulk(mapped.SelectMany(m => m.Skills));
            db.GetCollection<MonsterTrait>("specialAbilities").InsertBulk(mapped.SelectMany(m => m.SpecialAbilities));
            db.GetCollection<MonsterAction>("actions").InsertBulk(mapped.SelectMany(m => m.Actions));
            db.GetCollection<ArmorClassEntry>("armorClassEntries").InsertBulk(mapped.SelectMany(m => m.ArmorClassEntries));
            db.GetCollection<MonsterSpeed>("speeds").InsertBulk(mapped.SelectMany(m => m.Speeds));
            db.GetCollection<MonsterSense>("senses").InsertBulk(mapped.SelectMany(m => m.Senses));
            db.GetCollection<DamageModifier>("damageModifiers").InsertBulk(mapped.SelectMany(m => m.DamageModifiers));

            EnsureIndexes(db);

            // ── Report (never fails the migration: the data is already inserted) ──
            var report = new[]
            {
                $"5e.tools import — {DateTime.Now}",
                $"Imported: {mapped.Count}   Skipped (name already in database): {skipped}   Failed: {failed}",
                ""
            }.Concat(log).ToList();
            string logPath = WriteLog(report, folder);

            Console.WriteLine($"  Imported {mapped.Count} monsters ({mapped.Sum(m => m.Actions.Count)} actions, {mapped.Sum(m => m.SpecialAbilities.Count)} traits).");
            Console.WriteLine($"  Skipped {skipped} (already in database), failed {failed}, {log.Count} notes.");
            Console.WriteLine($"  Details: {logPath}");
            Console.WriteLine($"  Done in {timer.Elapsed.TotalSeconds:0.0}s.");
        }


        // ── Helpers ──────────────────────────────────────────────────────────

        /// <summary>Data folder: DMTOOLS_BESTIARY_PATH if set, else next to the tool or in a parent folder.</summary>
        private static string FindDataFolder() => FiveEToolsDataFolder.Find(DataFolderName, "DMTOOLS_BESTIARY_PATH");

        private static string WriteLog(List<string> lines, string dataFolder)
        {
            foreach (string dir in new[] { dataFolder, Path.GetTempPath() })
            {
                try
                {
                    string path = Path.Combine(dir, LogFileName);
                    File.WriteAllLines(path, lines);
                    return path;
                }
                catch { /* try the next location */ }
            }
            return "(log could not be written)";
        }

        private static List<JObject> ReadArray(string path, string prop)
        {
            if (!File.Exists(path)) return new List<JObject>();
            return ((JObject.Parse(File.ReadAllText(path))[prop] as JArray) ?? new JArray()).OfType<JObject>().ToList();
        }

        /// <summary>
        /// Makes sure every used type / subtype exists in the configuration list (seeding the defaults first if the list
        /// was never created, like the app does). Returns name → stored casing.
        /// </summary>
        private static Dictionary<string, string> EnsureConfigList(ILiteDatabase db, string collectionName, IEnumerable<string> defaults, IEnumerable<string> used)
        {
            var col = db.GetCollection<LookupEntry>(collectionName);
            if (col.Count() == 0)
                col.InsertBulk(defaults.Where(n => !string.IsNullOrEmpty(n)).Select(n => new LookupEntry { Id = Guid.NewGuid(), Name = n }));

            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in col.FindAll()) if (!string.IsNullOrEmpty(t.Name)) names[t.Name] = t.Name;

            var toAdd = used.Where(n => !string.IsNullOrWhiteSpace(n) && !names.ContainsKey(n))
                            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            col.InsertBulk(toAdd.Select(n => new LookupEntry { Id = Guid.NewGuid(), Name = n }));
            foreach (string n in toAdd) names[n] = n;
            return names;
        }

        private static void EnsureIndexes(ILiteDatabase db)
        {
            db.GetCollection<Monster>("monsters").EnsureIndex(m => m.Name);
            db.GetCollection<AbilityScore>("characteristics").EnsureIndex(x => x.MonsterId);
            db.GetCollection<MonsterSkill>("skills").EnsureIndex(x => x.MonsterId);
            db.GetCollection<MonsterTrait>("specialAbilities").EnsureIndex(x => x.MonsterId);
            db.GetCollection<MonsterAction>("actions").EnsureIndex(x => x.MonsterId);
            db.GetCollection<ArmorClassEntry>("armorClassEntries").EnsureIndex(x => x.MonsterId);
            db.GetCollection<MonsterSpeed>("speeds").EnsureIndex(x => x.MonsterId);
            db.GetCollection<MonsterSense>("senses").EnsureIndex(x => x.MonsterId);
            db.GetCollection<DamageModifier>("damageModifiers").EnsureIndex(x => x.MonsterId);
        }
    }
}
