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
using System.IO;
using System.Linq;

namespace DMTools.Migrations.FiveETools.Migrations
{
    /// <summary>
    /// Imports the 5e.tools spells ("5etools - Spells", used for spell scrolls) and feats ("5etools - Feats"),
    /// and the Dungeon Master's Guide treasure tables (individual treasure and hoards, from "5etools - Items/loot.json").
    /// Homebrew feats are never touched: only the imported ones are replaced when the migration runs again.
    /// </summary>
    public class ImportSpellsFeatsAndTreasureTables : Migration
    {
        public override long Version => 1794787400;
        public override string Description => "Import the 5e.tools spells and feats, and the DMG treasure tables";

        public override void Up(ILiteDatabase db, ILogger logger)
        {
            ImportSpells(db);
            ImportFeats(db);
            ImportTreasureTables(db);
        }


        // ── Spells ───────────────────────────────────────────────────────────

        private static void ImportSpells(ILiteDatabase db)
        {
            var col = db.GetCollection<Spell>("spells");
            if (col.Count() > 0)
            {
                Console.WriteLine("  Spells already present — skipping.");
                return;
            }

            string folder = FiveEToolsDataFolder.Find("5etools - Spells", "DMTOOLS_SPELLS_PATH");
            Console.WriteLine("  Spells folder: " + folder);

            var spells = new List<Spell>();
            foreach (string file in Directory.GetFiles(folder, "spells-*.json").OrderBy(f => f))
            {
                var json = JObject.Parse(File.ReadAllText(file));
                foreach (var sp in ((json["spell"] as JArray) ?? new JArray()).OfType<JObject>())
                {
                    try { spells.Add(FiveEToolsSpellMapper.Map(sp)); }
                    catch (Exception ex) { Console.WriteLine($"  {sp["name"]} ({sp["source"]}) not imported: {ex.Message}"); }
                }
            }

            col.InsertBulk(spells);
            col.EnsureIndex(s => s.Name);
            col.EnsureIndex(s => s.Level);
            Console.WriteLine($"  Imported {spells.Count} spells.");
        }

        // ── Feats ────────────────────────────────────────────────────────────

        private static void ImportFeats(ILiteDatabase db)
        {
            var col = db.GetCollection<Feat>("feats");
            if (col.Count(f => f.Source != "Homebrew") > 0)
            {
                Console.WriteLine("  Feats already present — skipping.");
                return;
            }

            string folder = FiveEToolsDataFolder.Find("5etools - Feats", "DMTOOLS_FEATS_PATH");
            Console.WriteLine("  Feats folder: " + folder);

            var json = JObject.Parse(File.ReadAllText(Path.Combine(folder, "feats.json")));
            var feats = new List<Feat>();
            foreach (var f in ((json["feat"] as JArray) ?? new JArray()).OfType<JObject>())
            {
                try { feats.Add(FiveEToolsFeatMapper.Map(f)); }
                catch (Exception ex) { Console.WriteLine($"  {f["name"]} ({f["source"]}) not imported: {ex.Message}"); }
            }

            col.InsertBulk(feats);
            col.EnsureIndex(f => f.Name);
            Console.WriteLine($"  Imported {feats.Count} feats.");
        }

        // ── DMG treasure tables ──────────────────────────────────────────────

        private static void ImportTreasureTables(ILiteDatabase db)
        {
            var col = db.GetCollection<TreasureTable>("treasureTables");
            if (col.Count() > 0)
            {
                Console.WriteLine("  Treasure tables already present — skipping.");
                return;
            }

            string folder = FiveEToolsDataFolder.Find("5etools - Items", "DMTOOLS_ITEMS_PATH");
            var loot = JObject.Parse(File.ReadAllText(Path.Combine(folder, "loot.json")));

            var tables = new List<TreasureTable>();
            foreach (var t in ((loot["individual"] as JArray) ?? new JArray()).OfType<JObject>())
                tables.Add(MapTable(t, TreasureTable.IndividualKind));
            foreach (var t in ((loot["hoard"] as JArray) ?? new JArray()).OfType<JObject>())
                tables.Add(MapTable(t, TreasureTable.HoardKind));

            col.InsertBulk(tables);
            Console.WriteLine($"  Imported {tables.Count} treasure tables (individual and hoard).");
        }

        private static TreasureTable MapTable(JObject t, string kind)
        {
            var table = new TreasureTable
            {
                Id = Guid.NewGuid(),
                Kind = kind,
                Name = (string)t["name"],
                MinCr = (int?)t["mincr"] ?? 0,
                MaxCr = (int?)t["maxcr"] ?? 30,
                Coins = MapCoins(t["coins"]),
            };

            var rows = new List<TreasureRow>();
            foreach (var r in ((t["table"] as JArray) ?? new JArray()).OfType<JObject>())
            {
                int min = (int?)r["min"] ?? 1;
                rows.Add(new TreasureRow
                {
                    Min = min,
                    Max = (int?)r["max"] ?? min,
                    Coins = MapCoins(r["coins"]),
                    Gems = MapRolls(r["gems"]).FirstOrDefault(),
                    ArtObjects = MapRolls(r["artobjects"]).FirstOrDefault(),
                    MagicItems = MapRolls(r["magicitems"]),
                });
            }
            table.Rows = rows;
            return table;
        }

        private static Dictionary<string, string> MapCoins(JToken coins)
            => (coins as JObject)?.Properties().ToDictionary(p => p.Name, p => (string)p.Value) ?? new Dictionary<string, string>();

        /// <summary>{"type": "A", "amount": "1d6"}, or an array of them.</summary>
        private static List<TreasureRoll> MapRolls(JToken token)
        {
            var objects = token is JArray a ? a.OfType<JObject>() : token is JObject o ? new[] { o } : Enumerable.Empty<JObject>();
            return objects.Select(x => new TreasureRoll { Type = (string)x["type"], Amount = (string)x["amount"] ?? "1" }).ToList();
        }
    }
}
