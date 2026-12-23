using Data.Objects;
using DatabaseCreationTool.FiveETools;
using LiteDB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DatabaseCreationTool.Migrations
{
    /// <summary>
    /// Completes the item library of a database that was filled by the first item import, which read an older
    /// and smaller 5e.tools data set and knew nothing of the magic variants (magicvariants.json): adds every
    /// item of the "5etools - Items" folder that is not in the database yet (same name and source).
    /// Items already present are left untouched, so their ids, loot table links and your edits are kept.
    /// </summary>
    public class Migration_1794787600 : LiteDbMigration
    {
        public override long Version => 1794787600;
        public override string Description => "Import the missing 5e.tools items (all books, magic variants, mundane item groups)";

        // Reads source files on disk (5e.tools data): only the DatabaseCreationTool runs it.
        public override bool NeedsSourceFiles => true;

        public override void Up(LiteDatabase db)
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

        public override void Down(LiteDatabase db)
        {
            // The added items cannot be told apart from the ones of the first import, whose rollback drops the
            // whole collection: nothing to do here.
        }

        private static string Key(Item item) => FiveEToolsCopyResolver.Key(item.Name, item.Source);
    }
}
