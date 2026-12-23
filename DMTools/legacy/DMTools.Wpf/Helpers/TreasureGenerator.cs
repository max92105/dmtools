using Data.Objects;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace DMTools.Helpers
{
    /// <summary>One line of rolled loot: coins, an item, or a spell scroll with its spell.</summary>
    public class RolledLoot
    {
        public string Name { get; set; }
        public Item Item { get; set; }

        /// <summary>The spell written on a spell scroll.</summary>
        public Spell Spell { get; set; }

        /// <summary>"cp", "sp", "ep", "gp" or "pp" for coins (Quantity is then the number of coins).</summary>
        public string Coin { get; set; }

        public int Quantity { get; set; }

        /// <summary>Value of one, when not the item's own (gems and art objects of the DMG tables, coins).</summary>
        public decimal? UnitValueGp { get; set; }
    }

    /// <summary>
    /// Rolls loot: entries of a loot table, the Dungeon Master's Guide treasure tables (individual / hoard),
    /// coins and spell scrolls. Table entries named like "3d6*10 gp" give coins, and entries named
    /// "Spell Scroll (3rd Level)" get a random spell of that level.
    /// </summary>
    public class TreasureGenerator
    {
        public static readonly string[] CoinOrder = { "pp", "gp", "ep", "sp", "cp" };

        private static readonly Regex CoinEntry = new Regex(@"^\s*(" + LootRoller.DicePattern + @")\s*(cp|sp|ep|gp|pp)\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex ScrollEntry = new Regex(@"^\s*spell\s+scroll\s*\(\s*(?:(cantrip)|(\d)(?:st|nd|rd|th)?[\s-]*level)\s*\)\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly IDictionary<Guid, Item> _itemsById;
        private readonly List<Spell> _spells;
        private readonly List<LootTable> _tables;
        private readonly Func<Guid, List<LootTableEntry>> _loadEntries;
        private readonly Dictionary<Guid, List<LootTableEntry>> _entriesCache = new Dictionary<Guid, List<LootTableEntry>>();

        public TreasureGenerator(IDictionary<Guid, Item> itemsById, List<Spell> spells, List<LootTable> tables,
            Func<Guid, List<LootTableEntry>> loadEntries)
        {
            _itemsById = itemsById;
            _spells = spells ?? new List<Spell>();
            _tables = tables ?? new List<LootTable>();
            _loadEntries = loadEntries;
        }

        /// <summary>"1,800": same number format as the gp values in the loot generator.</summary>
        private static string N(decimal n) => n.ToString("#,0", CultureInfo.InvariantCulture);

        // ── Coins ────────────────────────────────────────────────────────────

        public static decimal CoinValueGp(string coin)
        {
            switch ((coin ?? "").ToLowerInvariant())
            {
                case "cp": return 0.01m;
                case "sp": return 0.1m;
                case "ep": return 0.5m;
                case "pp": return 10m;
                default: return 1m;
            }
        }

        public static string CoinName(string coin)
        {
            switch ((coin ?? "").ToLowerInvariant())
            {
                case "cp": return "copper pieces";
                case "sp": return "silver pieces";
                case "ep": return "electrum pieces";
                case "pp": return "platinum pieces";
                default: return "gold pieces";
            }
        }

        /// <summary>Rolls "3d6*10" coins of one denomination.</summary>
        public RolledLoot RollCoins(string dice, string coin, List<string> log)
        {
            coin = (coin ?? "gp").ToLowerInvariant();
            int amount = LootRoller.RollQuantity(dice);
            log?.Add($"{dice} {coin} → {N(amount)} {coin}");
            return Coins(coin, amount);
        }

        private static RolledLoot Coins(string coin, int amount) => new RolledLoot
        {
            Name = CoinName(coin), Coin = coin, Quantity = amount, UnitValueGp = CoinValueGp(coin)
        };

        /// <summary>True for a table entry such as "150 gp" or "3d6*10 sp".</summary>
        public static bool TryParseCoinEntry(string name, out string dice, out string coin)
        {
            var m = CoinEntry.Match(name ?? "");
            dice = m.Success ? m.Groups[1].Value : null;
            coin = m.Success ? m.Groups[2].Value.ToLowerInvariant() : null;
            return m.Success;
        }

        // ── Spell scrolls ────────────────────────────────────────────────────

        /// <summary>Level of a "Spell Scroll (3rd Level)" / "Spell Scroll (Cantrip)" entry, else null.</summary>
        public static int? ParseScrollLevel(string name)
        {
            var m = ScrollEntry.Match(name ?? "");
            if (!m.Success) return null;
            return m.Groups[1].Success ? 0 : int.Parse(m.Groups[2].Value);
        }

        public static string ScrollName(int level)
            => level == 0 ? "Spell Scroll (Cantrip)" : $"Spell Scroll ({Spell.Ordinal(level)} Level)";

        /// <summary>
        /// Classes found on the spells, for the spell scroll class filter
        /// (playtest classes such as "Artificer (Revisited)" left out, like the playtest spells).
        /// </summary>
        public List<string> SpellClasses()
            => _spells.Where(s => IsStandardSource(s.Source))
                      .SelectMany(s => (s.Classes ?? "").Split(',')).Select(c => c.Trim())
                      .Where(c => c.Length > 0 && !c.Contains("(")).Distinct().OrderBy(c => c).ToList();

        /// <summary>
        /// A spell scroll of the level with a random spell (official books only: Unearthed Arcana is left out).
        /// <paramref name="className"/> limits the spell to that class's list (null for any).
        /// </summary>
        public RolledLoot SpellScroll(int level, string className, List<string> log)
        {
            var pool = _spells.Where(s => s.Level == level && IsStandardSource(s.Source)
                                       && (string.IsNullOrEmpty(className) || HasClass(s, className))).ToList();
            var spell = pool.Count > 0 ? LootRoller.PickDistinct(pool, 1)[0] : null;
            string scrollName = ScrollName(level);
            var item = FindItem(scrollName);

            if (spell == null)
                log?.Add($"{scrollName}: no {Spell.GetLevelText(level).ToLowerInvariant()} spell" +
                         (string.IsNullOrEmpty(className) ? "" : " for " + className) + " in the spell list");

            return new RolledLoot
            {
                Name = scrollName + (spell != null ? ": " + spell.Name : ""),
                Item = item,
                Spell = spell,
                Quantity = 1,
            };
        }

        private static bool HasClass(Spell s, string className)
            => (s.Classes ?? "").Split(',').Any(c => string.Equals(c.Trim(), className, StringComparison.OrdinalIgnoreCase));

        /// <summary>Unearthed Arcana and stream spells are playtest material.</summary>
        private static bool IsStandardSource(string source)
            => !string.IsNullOrEmpty(source) && !source.StartsWith("UA", StringComparison.OrdinalIgnoreCase)
               && !string.Equals(source, "Stream", StringComparison.OrdinalIgnoreCase);

        private Item FindItem(string name)
            => _itemsById.Values.FirstOrDefault(i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase));

        // ── Loot tables ──────────────────────────────────────────────────────

        /// <summary>Rolls <paramref name="rolls"/> times on the entries (weighted), resolving coins and spell scrolls.</summary>
        public List<RolledLoot> RollEntries(IList<LootTableEntry> entries, int rolls, List<string> log)
        {
            var results = new List<RolledLoot>();
            if (entries == null || entries.Count == 0) return results;

            for (int i = 0; i < rolls; i++)
            {
                var picked = LootRoller.PickWeighted(entries, x => x.Weight);
                if (picked == null) break;
                int quantity = LootRoller.RollQuantity(picked.Quantity);
                if (quantity <= 0) continue;

                _itemsById.TryGetValue(picked.ItemId, out Item item);

                if (item == null && TryParseCoinEntry(picked.Name, out string dice, out string coin))
                {
                    int amount = 0;
                    for (int q = 0; q < quantity; q++) amount += LootRoller.RollQuantity(dice);
                    log?.Add($"{picked.Name} → {N(amount)} {coin}");
                    results.Add(Coins(coin, amount));
                    continue;
                }

                int? scrollLevel = ParseScrollLevel(picked.Name);
                if (scrollLevel.HasValue)
                {
                    for (int q = 0; q < quantity; q++)
                    {
                        var scroll = SpellScroll(scrollLevel.Value, null, log);
                        scroll.Item = scroll.Item ?? item;
                        results.Add(scroll);
                        log?.Add($"{scroll.Name}");
                    }
                    continue;
                }

                log?.Add($"{(quantity > 1 ? quantity + " × " : "")}{picked.Name}");
                results.Add(new RolledLoot { Name = picked.Name, Item = item, Quantity = quantity });
            }
            return results;
        }

        private List<RolledLoot> RollOnTable(string tableName, int rolls, List<string> log, decimal? unitValue = null)
        {
            var table = _tables.FirstOrDefault(t => string.Equals(t.Name, tableName, StringComparison.OrdinalIgnoreCase));
            if (table == null) return null;

            if (!_entriesCache.TryGetValue(table.Id, out var entries))
                _entriesCache[table.Id] = entries = _loadEntries(table.Id);

            var lines = new List<string>();
            var results = RollEntries(entries, rolls, lines);
            log?.AddRange(lines.Select(l => "    " + l));
            if (unitValue.HasValue)
                foreach (var r in results.Where(r => r.Coin == null && r.Item?.ValueGp == null)) r.UnitValueGp = unitValue;
            return results;
        }

        // ── DMG treasure ─────────────────────────────────────────────────────

        /// <summary>
        /// Individual treasure: one d100 roll per creature. Hoard: the coins, then one d100 roll for
        /// gems / art objects / magic items — <paramref name="count"/> times.
        /// </summary>
        public List<RolledLoot> RollTreasure(TreasureTable table, int count, List<string> log)
        {
            var results = new List<RolledLoot>();
            bool hoard = table.Kind == TreasureTable.HoardKind;

            for (int n = 0; n < count; n++)
            {
                log.Add((hoard ? "Hoard" : "Individual treasure") + $" — {table.Name}" + (count > 1 ? $" (#{n + 1})" : ""));
                var lines = new List<string>(); // indented under the header

                if (hoard)
                    foreach (var kv in table.Coins)
                        results.Add(RollCoins(kv.Value, kv.Key, lines));

                int d100 = LootRoller.RollQuantity("1d100");
                var row = table.Rows.FirstOrDefault(r => d100 >= r.Min && d100 <= r.Max);
                lines.Add($"d100 = {d100}" + (row == null || IsEmpty(row) ? " → nothing more" : ""));

                if (row != null)
                {
                    foreach (var kv in row.Coins)
                        results.Add(RollCoins(kv.Value, kv.Key, lines));

                    if (row.Gems != null) results.AddRange(RollValuables(row.Gems, "Gemstones", "Gemstone", lines));
                    if (row.ArtObjects != null) results.AddRange(RollValuables(row.ArtObjects, "Art Objects", "Art object", lines));

                    foreach (var magic in row.MagicItems)
                    {
                        int rolls = LootRoller.RollQuantity(magic.Amount);
                        string tableName = $"DMG Magic Item Table {magic.Type}";
                        lines.Add($"{magic.Amount} = {rolls} roll{(rolls == 1 ? "" : "s")} on {tableName}");
                        var items = RollOnTable(tableName, rolls, lines);
                        if (items != null) results.AddRange(items);
                        else
                        {
                            lines.Add($"    ({tableName} not found — run the database tool)");
                            results.Add(new RolledLoot { Name = $"Roll on Magic Item Table {magic.Type}", Quantity = rolls });
                        }
                    }
                }

                log.AddRange(lines.Select(l => "  " + l));
            }
            return results;
        }

        private static bool IsEmpty(TreasureRow row)
            => row.Coins.Count == 0 && row.Gems == null && row.ArtObjects == null && row.MagicItems.Count == 0;

        /// <summary>Gems / art objects: "2d6" rolls on the "DMG Gemstones (50 gp)" table, each worth 50 gp.</summary>
        private List<RolledLoot> RollValuables(TreasureRoll roll, string tableLabel, string singular, List<string> log)
        {
            int count = LootRoller.RollQuantity(roll.Amount);
            decimal.TryParse(roll.Type, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value);
            log.Add($"  {roll.Amount} = {count} × {singular.ToLowerInvariant()}s worth {N(value)} gp");

            var results = RollOnTable($"DMG {tableLabel} ({roll.Type} gp)", count, log, value);
            return results ?? new List<RolledLoot>
            {
                new RolledLoot { Name = $"{singular} ({N(value)} gp)", Quantity = count, UnitValueGp = value }
            };
        }
    }
}
