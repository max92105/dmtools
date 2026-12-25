using System.Globalization;
using DMTools.Domain.Loot;
using DMTools.Domain.Spells;

namespace DMTools.Core.Loot;

/// <summary>
/// Rolls loot: the lines of a loot table, the Dungeon Master's Guide treasure tables (individual and hoard), coins and
/// spell scrolls. A table line named like "3d6*10 gp" gives coins; one named "Spell Scroll (3rd Level)" gets a random
/// spell of that level. Each roll adds what it did to the log, in plain words.
/// </summary>
public sealed class TreasureRoller(ILootCatalog catalog, IDiceRoller dice)
{
    private const string MagicItemTablePrefix = "DMG Magic Item Table ";
    private const string Indent = "  ";

    private readonly Dictionary<Guid, IReadOnlyList<LootTableEntry>> _entriesByTable = [];

    /// <summary>The classes found on the spells, for the spell scroll filter (playtest classes left out).</summary>
    public IReadOnlyList<string> SpellClasses() =>
        [.. catalog.Spells
            .Where(spell => IsFromABook(spell.Source))
            .SelectMany(spell => spell.Classes.Split(','))
            .Select(name => name.Trim())
            .Where(name => name.Length > 0 && !name.Contains('(', StringComparison.Ordinal))
            .Distinct()
            .Order(StringComparer.InvariantCulture)];

    /// <summary>Rolls "3d6*10" coins of one denomination.</summary>
    public RolledLoot RollCoins(string diceExpression, string coin, ICollection<string> log)
    {
        coin = coin.ToLowerInvariant();
        int amount = DiceExpression.Roll(diceExpression, dice);
        log.Add($"{diceExpression} {coin} → {Gold(amount)} {coin}");
        return CoinsOf(coin, amount);
    }

    /// <summary>
    /// A spell scroll of the level with a random spell from the books (Unearthed Arcana left out), of
    /// <paramref name="className"/>'s list when it is not empty.
    /// </summary>
    public RolledLoot SpellScroll(int level, string className, ICollection<string> log)
    {
        List<Spell> pool = [.. catalog.Spells.Where(spell => spell.Level == level && IsFromABook(spell.Source)
            && (className.Length == 0 || HasClass(spell, className)))];
        Spell? spell = pool.Count > 0 ? RandomPicks.PickDistinct(pool, 1, dice)[0] : null;
        string scrollName = SpellScrolls.NameOf(level);
        if (spell is null)
        {
            log.Add($"{scrollName}: no {Spell.LevelText(level).ToLowerInvariant()} spell" + (className.Length == 0 ? "" : " for " + className) + " in the spell list");
        }

        return new RolledLoot
        {
            Name = scrollName + (spell is null ? "" : ": " + spell.Name),
            Item = catalog.FindItemNamed(scrollName),
            Spell = spell,
            Quantity = 1,
        };
    }

    /// <summary>Rolls <paramref name="rolls"/> times on the lines (weighted), resolving coins and spell scrolls.</summary>
    public List<RolledLoot> RollEntries(IReadOnlyList<LootTableEntry> entries, int rolls, ICollection<string> log)
    {
        List<RolledLoot> results = [];
        for (int roll = 0; roll < rolls && entries.Count > 0; roll++)
        {
            LootTableEntry? picked = RandomPicks.PickWeighted(entries, entry => entry.Weight, dice);
            if (picked is null)
            {
                break;
            }

            int quantity = DiceExpression.Roll(picked.Quantity, dice);
            if (quantity > 0)
            {
                results.AddRange(Resolve(picked, quantity, log));
            }
        }

        return results;
    }

    /// <summary>
    /// Individual treasure: one d100 roll per creature. Hoard: the coins, then one d100 roll for gems, art objects and
    /// magic items. <paramref name="count"/> times.
    /// </summary>
    public List<RolledLoot> RollTreasure(TreasureTable table, int count, ICollection<string> log)
    {
        List<RolledLoot> results = [];
        bool hoard = table.Kind == TreasureTable.HoardKind;
        for (int number = 1; number <= count; number++)
        {
            log.Add((hoard ? "Hoard" : "Individual treasure") + $" — {table.Name}" + (count > 1 ? $" (#{number})" : ""));
            List<string> lines = [];
            if (hoard)
            {
                results.AddRange(table.Coins.Select(coins => RollCoins(coins.Value, coins.Key, lines)));
            }

            results.AddRange(RollRow(table, lines));
            foreach (string line in lines)
            {
                log.Add(Indent + line);
            }
        }

        return results;
    }

    private List<RolledLoot> Resolve(LootTableEntry picked, int quantity, ICollection<string> log)
    {
        Item? item = catalog.FindItem(picked.ItemId);
        if (item is null && Coins.TryParseEntry(picked.Name, out string coinDice, out string coin))
        {
            int amount = 0;
            for (int roll = 0; roll < quantity; roll++)
            {
                amount += DiceExpression.Roll(coinDice, dice);
            }

            log.Add($"{picked.Name} → {Gold(amount)} {coin}");
            return [CoinsOf(coin, amount)];
        }

        if (SpellScrolls.LevelOf(picked.Name) is { } level)
        {
            List<RolledLoot> scrolls = [];
            for (int scroll = 0; scroll < quantity; scroll++)
            {
                RolledLoot rolled = SpellScroll(level, "", log);
                scrolls.Add(rolled with { Item = rolled.Item ?? item });
                log.Add(rolled.Name);
            }

            return scrolls;
        }

        log.Add($"{(quantity > 1 ? quantity + " × " : "")}{picked.Name}");
        return [new RolledLoot { Name = picked.Name, Item = item, Quantity = quantity }];
    }

    /// <summary>The d100 roll of a treasure table and what its row gives.</summary>
    private List<RolledLoot> RollRow(TreasureTable table, List<string> lines)
    {
        int d100 = DiceExpression.Roll("1d100", dice);
        TreasureRow? row = table.Rows.FirstOrDefault(found => d100 >= found.Min && d100 <= found.Max);
        lines.Add($"d100 = {d100}" + (row is null || IsEmpty(row) ? " → nothing more" : ""));
        if (row is null)
        {
            return [];
        }

        List<RolledLoot> results = [.. row.Coins.Select(coins => RollCoins(coins.Value, coins.Key, lines))];
        if (row.Gems is not null)
        {
            results.AddRange(RollValuables(row.Gems, "Gemstones", "Gemstone", lines));
        }

        if (row.ArtObjects is not null)
        {
            results.AddRange(RollValuables(row.ArtObjects, "Art Objects", "Art object", lines));
        }

        foreach (TreasureRoll magic in row.MagicItems)
        {
            results.AddRange(RollMagicItems(magic, lines));
        }

        return results;
    }

    private List<RolledLoot> RollMagicItems(TreasureRoll magic, List<string> lines)
    {
        int rolls = DiceExpression.Roll(magic.Amount, dice);
        string tableName = MagicItemTablePrefix + magic.Type;
        lines.Add($"{magic.Amount} = {rolls} roll{(rolls == 1 ? "" : "s")} on {tableName}");
        if (RollOnTable(tableName, rolls, lines) is { } items)
        {
            return items;
        }

        lines.Add($"    ({tableName} is not among the loot tables: renamed or deleted?)");
        return [new RolledLoot { Name = $"Roll on Magic Item Table {magic.Type}", Quantity = rolls }];
    }

    /// <summary>Gems or art objects: "2d6" rolls on the "DMG Gemstones (50 gp)" table, each worth 50 gp.</summary>
    private List<RolledLoot> RollValuables(TreasureRoll roll, string tableLabel, string singular, List<string> lines)
    {
        int count = DiceExpression.Roll(roll.Amount, dice);
        decimal.TryParse(roll.Type, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value);
        lines.Add($"  {roll.Amount} = {count} × {singular.ToLowerInvariant()}s worth {Gold(value)} gp");

        return RollOnTable($"DMG {tableLabel} ({roll.Type} gp)", count, lines, value)
            ?? [new RolledLoot { Name = $"{singular} ({Gold(value)} gp)", Quantity = count, UnitValueGp = value }];
    }

    /// <summary>Rolls on a table of the catalog; null when there is no such table.</summary>
    private List<RolledLoot>? RollOnTable(string tableName, int rolls, List<string> lines, decimal? unitValue = null)
    {
        LootTable? table = catalog.FindTableNamed(tableName);
        if (table is null)
        {
            return null;
        }

        if (!_entriesByTable.TryGetValue(table.Id, out IReadOnlyList<LootTableEntry>? entries))
        {
            _entriesByTable[table.Id] = entries = catalog.EntriesOf(table.Id);
        }

        List<string> tableLines = [];
        List<RolledLoot> results = RollEntries(entries, rolls, tableLines);
        lines.AddRange(tableLines.Select(line => "    " + line));
        return unitValue is null
            ? results
            : [.. results.Select(rolled => !rolled.IsCoins() && rolled.Item?.ValueGp is null ? rolled with { UnitValueGp = unitValue } : rolled)];
    }

    private static RolledLoot CoinsOf(string coin, int amount) =>
        new() { Name = Coins.NameOf(coin), Coin = coin, Quantity = amount, UnitValueGp = Coins.ValueInGold(coin) };

    private static bool IsEmpty(TreasureRow row) =>
        row.Coins.Count == 0 && row.Gems is null && row.ArtObjects is null && row.MagicItems.Count == 0;

    private static bool HasClass(Spell spell, string className) =>
        spell.Classes.Split(',').Any(name => string.Equals(name.Trim(), className, StringComparison.OrdinalIgnoreCase));

    /// <summary>Unearthed Arcana and stream spells are playtest material.</summary>
    private static bool IsFromABook(string source) =>
        source.Length > 0
        && !source.StartsWith("UA", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(source, "Stream", StringComparison.OrdinalIgnoreCase);

    /// <summary>"1,800": the number format of the gold values of the loot generator.</summary>
    private static string Gold(decimal amount) => amount.ToString("#,0", CultureInfo.InvariantCulture);
}
