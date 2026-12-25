using DMTools.Domain.Loot;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>
/// Builds the Dungeon Master's Guide loot tables of 5e.tools (data/loot.json): Magic Item Tables A-I, gemstones and
/// art objects. An entry is linked to the item of the same name, the Dungeon Master's Guide one when several books have it.
/// </summary>
/// <param name="items">The items the entries can link to.</param>
public sealed class FiveEToolsLootTableBuilder(IEnumerable<Item> items)
{
    private readonly Dictionary<string, Item> _itemsByName = items
        .GroupBy(item => item.Name.ToLowerInvariant())
        .ToDictionary(sameName => sameName.Key, sameName => sameName.OrderBy(item => item.Source == LootTable.DungeonMastersGuideSource ? 0 : 1).First());

    public List<LootTable> Tables { get; } = [];

    public List<LootTableEntry> Entries { get; } = [];

    /// <summary>Magic Item Tables A-I: a d100 table, each row the chance of its range.</summary>
    public void AddMagicItemTables(IEnumerable<JObject> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        foreach (JObject table in tables)
        {
            LootTable lootTable = AddTable(
                "DMG " + (string?)table["name"],
                $"Dungeon Master's Guide p. {FiveEToolsText.ValueText(table["page"])} — roll d100.");
            AddEntries(lootTable, FiveEToolsText.ArrayOf(table["table"]).OfType<JObject>().Select(MagicItemRow).OfType<Row>());
        }
    }

    /// <summary>Gemstone / art object tables: a plain list, every line equally likely.</summary>
    /// <param name="tables">The tables, one per value.</param>
    /// <param name="label">"Gemstones" or "Art Objects".</param>
    public void AddListTables(IEnumerable<JObject> tables, string label)
    {
        ArgumentNullException.ThrowIfNull(tables);
        foreach (JObject table in tables)
        {
            string value = FiveEToolsText.ValueText(table["type"]);
            LootTable lootTable = AddTable(
                $"DMG {label} ({value} gp)",
                $"Dungeon Master's Guide p. {FiveEToolsText.ValueText(table["page"])} — each worth {value} gp.");
            AddEntries(lootTable, FiveEToolsText.ArrayOf(table["table"]).Select(ListRow));
        }
    }

    /// <summary>The row's item and weight; null for a row that names no item.</summary>
    private Row? MagicItemRow(JObject row)
    {
        string? name = row["item"] != null ? FiveEToolsText.StripTags((string?)row["item"])
            : row["choose"]?["fromGeneric"] is JArray generic ? Alternatives(generic)
            : row["choose"]?["fromGroup"] is JArray group ? Alternatives(group)
            : null;
        if (name == null)
        {
            return null;
        }

        int min = (int?)row["min"] ?? 1;
        int max = (int?)row["max"] ?? min;
        Item? linked = _itemsByName.GetValueOrDefault(name.ToLowerInvariant());
        return new Row(linked?.Id ?? Guid.Empty, linked?.Name ?? name, Math.Max(1, max - min + 1));
    }

    /// <summary>"Azurite (opaque mottled deep blue)", linked to the item "Azurite" when there is no item of the whole name.</summary>
    private Row ListRow(JToken line)
    {
        string text = line.Type == JTokenType.String ? FiveEToolsText.StripTags((string?)line) : FiveEToolsText.RenderInline(line);
        Item? linked = _itemsByName.GetValueOrDefault(text.ToLowerInvariant())
            ?? _itemsByName.GetValueOrDefault(text.Split(" (")[0].ToLowerInvariant());
        return new Row(linked?.Id ?? Guid.Empty, text, 1);
    }

    private static string Alternatives(JArray names) => string.Join(" or ", names.Select(name => FiveEToolsText.StripTags((string?)name)));

    private LootTable AddTable(string name, string description)
    {
        var table = new LootTable { Id = Guid.NewGuid(), Name = name, Description = description, Source = LootTable.DungeonMastersGuideSource };
        Tables.Add(table);
        return table;
    }

    private void AddEntries(LootTable table, IEnumerable<Row> rows) =>
        Entries.AddRange(rows.Select((row, index) => new LootTableEntry
        {
            Id = Guid.NewGuid(),
            LootTableId = table.Id,
            ItemId = row.ItemId,
            Name = row.Name,
            Weight = row.Weight,
            Quantity = "1",
            SortOrder = index,
        }));

    /// <summary>A line of a table: the item it links to (or none), the name it shows and its weight.</summary>
    private sealed record Row(Guid ItemId, string Name, int Weight);
}
