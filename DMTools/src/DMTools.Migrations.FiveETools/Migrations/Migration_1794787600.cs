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
using System;
using System.Collections.Generic;
using System.Linq;

namespace DMTools.Migrations.FiveETools.Migrations
{
    /// <summary>
    /// Completes the item library of a database that was filled by the first item import, which read an older
    /// and smaller 5e.tools data set and knew nothing of the magic variants (magicvariants.json): adds every
    /// item of the "5etools - Items" folder that is not in the database yet (same name and source).
    /// Items already present are left untouched, so their ids, loot table links and your edits are kept.
    /// </summary>
    public class Migration_1794787600 : Migration
    {
        public override long Version => 1794787600;
        public override string Description => "Import the missing 5e.tools items (all books, magic variants, mundane item groups)";

        public override void Up(ILiteDatabase db, ILogger logger)
        {
            string folder = FiveEToolsItemLoader.FindDataFolder();
            Console.WriteLine("  Data folder: " + folder);

            var itemsCol = db.GetCollection<Item>("items");
            var existing = new HashSet<string>(itemsCol.FindAll().Select(Key), StringComparer.OrdinalIgnoreCase);
            int before = itemsCol.Count();

            var warnings = new List<string>();
            var loaded = FiveEToolsItemLoader.Load(folder, warnings);

            var missing = new List<Item>();
            int failed = 0;
            foreach (var entry in loaded)
            {
                try
                {
                    var item = FiveEToolsItemMapper.Map(entry);
                    if (!existing.Contains(Key(item))) missing.Add(item);
                }
                catch (Exception ex)
                {
                    failed++;
                    Console.WriteLine($"  {entry["name"]} ({entry["source"]}) NOT IMPORTED: {ex.Message}");
                }
            }
            foreach (string w in warnings) Console.WriteLine("  " + w);

            itemsCol.InsertBulk(missing);
            itemsCol.EnsureIndex(i => i.Name);
            Console.WriteLine($"  5e.tools lists {loaded.Count} items; {before} were already in the database, {missing.Count} added"
                + (failed > 0 ? $", {failed} FAILED" : "") + $". The item library now holds {itemsCol.Count()} items.");
        }


        private static string Key(Item item) => FiveEToolsCopyResolver.Key(item.Name, item.Source);
    }
}
