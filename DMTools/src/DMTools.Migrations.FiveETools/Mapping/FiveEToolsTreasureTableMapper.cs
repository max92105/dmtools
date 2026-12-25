using DMTools.Domain.Loot;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>Converts a Dungeon Master's Guide treasure table of 5e.tools (data/loot.json) to a DM Tools <see cref="TreasureTable"/>.</summary>
public static class FiveEToolsTreasureTableMapper
{
    /// <summary>The table, with a new id.</summary>
    /// <param name="table">An entry of the "individual" or "hoard" array.</param>
    /// <param name="kind"><see cref="TreasureTable.IndividualKind"/> or <see cref="TreasureTable.HoardKind"/>.</param>
    public static TreasureTable Map(JObject table, string kind)
    {
        ArgumentNullException.ThrowIfNull(table);
        return new TreasureTable
        {
            Id = Guid.NewGuid(),
            Kind = kind,
            Name = (string?)table["name"] ?? "",
            MinCr = (int?)table["mincr"] ?? 0,
            MaxCr = (int?)table["maxcr"] ?? 30,
            Coins = MapCoins(table["coins"]),
            Rows = [.. FiveEToolsText.ArrayOf(table["table"]).OfType<JObject>().Select(MapRow)],
        };
    }

    private static TreasureRow MapRow(JObject row)
    {
        int min = (int?)row["min"] ?? 1;
        return new TreasureRow
        {
            Min = min,
            Max = (int?)row["max"] ?? min,
            Coins = MapCoins(row["coins"]),
            Gems = MapRolls(row["gems"]).FirstOrDefault(),
            ArtObjects = MapRolls(row["artobjects"]).FirstOrDefault(),
            MagicItems = MapRolls(row["magicitems"]),
        };
    }

    /// <summary>{"gp": "4d6*100", ...}: the dice of each coin.</summary>
    private static Dictionary<string, string> MapCoins(JToken? coins) =>
        (coins as JObject)?.Properties().ToDictionary(coin => coin.Name, coin => (string?)coin.Value ?? "") ?? [];

    /// <summary>{"type": "A", "amount": "1d6"}, or an array of them.</summary>
    private static List<TreasureRoll> MapRolls(JToken? token)
    {
        IEnumerable<JObject> rolls = token switch
        {
            JArray array => array.OfType<JObject>(),
            JObject roll => [roll],
            _ => [],
        };
        return [.. rolls.Select(roll => new TreasureRoll { Type = (string?)roll["type"] ?? "", Amount = (string?)roll["amount"] ?? "1" })];
    }
}
