using Controllers.Helpers;
using Data.Objects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Controllers.Controllers
{
    /// <summary>
    /// Item library and loot tables (collections "items", "lootTables", "lootTableEntries"),
    /// plus the read-only data the treasure generator rolls on ("spells", "treasureTables").
    /// </summary>
    public static class LootGeneratorDataController
    {
        private const string Items = "items";
        private const string Tables = "lootTables";
        private const string Entries = "lootTableEntries";
        private const string Spells = "spells";
        private const string TreasureTables = "treasureTables";

        // ── Spells / DMG treasure tables ─────────────────────────────────────

        public static List<Spell> LoadSpells()
        {
            using (var db = DatabaseHelper.GetDatabase())
                return db.GetCollection<Spell>(Spells).FindAll().OrderBy(s => s.Level).ThenBy(s => s.Name).ToList();
        }

        public static List<TreasureTable> LoadTreasureTables()
        {
            using (var db = DatabaseHelper.GetDatabase())
                return db.GetCollection<TreasureTable>(TreasureTables).FindAll()
                    .OrderBy(t => t.Kind).ThenBy(t => t.MinCr).ToList();
        }

        // ── Items ────────────────────────────────────────────────────────────

        public static List<Item> LoadItems()
        {
            using (var db = DatabaseHelper.GetDatabase())
                return db.GetCollection<Item>(Items).FindAll().OrderBy(i => i.Name).ToList();
        }

        /// <summary>Creates or updates an item. Loot table entries linked to it take its (new) name.</summary>
        public static void SaveItem(Item item)
        {
            using (var db = DatabaseHelper.GetDatabase())
            {
                db.GetCollection<Item>(Items).Upsert(item);

                var entries = db.GetCollection<LootTableEntry>(Entries);
                foreach (var entry in entries.Find(e => e.ItemId == item.Id).Where(e => e.Name != item.Name).ToList())
                {
                    entry.Name = item.Name;
                    entries.Update(entry);
                }
            }
        }

        /// <summary>
        /// Deletes an item. Loot table entries that used it are kept as name-only entries,
        /// so the tables don't silently lose lines.
        /// </summary>
        public static void DeleteItem(Guid itemId)
        {
            using (var db = DatabaseHelper.GetDatabase())
            {
                var entries = db.GetCollection<LootTableEntry>(Entries);
                foreach (var entry in entries.Find(e => e.ItemId == itemId).ToList())
                {
                    entry.ItemId = Guid.Empty;
                    entries.Update(entry);
                }
                db.GetCollection<Item>(Items).Delete(itemId);
            }
        }

        // ── Loot tables ──────────────────────────────────────────────────────

        public static List<LootTable> LoadTables()
        {
            using (var db = DatabaseHelper.GetDatabase())
                return db.GetCollection<LootTable>(Tables).FindAll()
                    .OrderBy(t => string.IsNullOrEmpty(t.Source) ? 0 : 1) // your own tables first
                    .ThenBy(t => t.Name)
                    .ToList();
        }

        public static void SaveTable(LootTable table)
        {
            using (var db = DatabaseHelper.GetDatabase())
                db.GetCollection<LootTable>(Tables).Upsert(table);
        }

        /// <summary>Deletes the table and all its entries.</summary>
        public static void DeleteTable(Guid tableId)
        {
            using (var db = DatabaseHelper.GetDatabase())
            {
                db.GetCollection<LootTableEntry>(Entries).DeleteMany(e => e.LootTableId == tableId);
                db.GetCollection<LootTable>(Tables).Delete(tableId);
            }
        }

        // ── Entries ──────────────────────────────────────────────────────────

        public static List<LootTableEntry> LoadEntries(Guid tableId)
        {
            using (var db = DatabaseHelper.GetDatabase())
                return db.GetCollection<LootTableEntry>(Entries)
                    .Find(e => e.LootTableId == tableId)
                    .OrderBy(e => e.SortOrder)
                    .ToList();
        }

        public static void SaveEntry(LootTableEntry entry)
        {
            using (var db = DatabaseHelper.GetDatabase())
                db.GetCollection<LootTableEntry>(Entries).Upsert(entry);
        }

        public static void DeleteEntry(Guid entryId)
        {
            using (var db = DatabaseHelper.GetDatabase())
                db.GetCollection<LootTableEntry>(Entries).Delete(entryId);
        }
    }
}
