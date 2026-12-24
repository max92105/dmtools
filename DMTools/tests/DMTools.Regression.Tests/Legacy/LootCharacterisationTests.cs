using Controllers.Controllers;
using Data.Constants;
using DMTools.Core.Loot;
using DMTools.Helpers;
using DMTools.TestKit;
using CoreLoot = DMTools.Core.Loot.RolledLoot;
using LegacyLoot = DMTools.Helpers.RolledLoot;
using Old = Data.Objects;

namespace DMTools.Regression.Tests.Legacy;

/// <summary>
/// DMTools.Core's loot rolls give exactly what DM Tools 1.x's gave (Helpers/LootRoller and TreasureGenerator of the WPF
/// app): both roll the same scenarios with the same seeds, on the shipped database's items, spells and tables.
/// </summary>
public sealed class LootCharacterisationTests : IDisposable
{
    private const int Seeds = 40;

    private static readonly string[] Quantities = ["", "3", "1d4", "2d6+1", "4d6*100", "2d6 x 10", "nonsense"];

    private readonly TemporaryFile _database = ShippedDatabase.CreateCopy();
    private readonly string _previousDatabasePath = DatabaseInfo.DatabasePath;
    private readonly List<Old.Item> _items;
    private readonly List<Old.Spell> _spells;
    private readonly List<Old.LootTable> _tables;
    private readonly List<Old.TreasureTable> _treasureTables;

    public LootCharacterisationTests()
    {
        DatabaseInfo.DatabasePath = _database.Path;
        _items = LootGeneratorDataController.LoadItems();
        _spells = LootGeneratorDataController.LoadSpells();
        _tables = LootGeneratorDataController.LoadTables();
        _treasureTables = LootGeneratorDataController.LoadTreasureTables();
    }

    [Fact]
    public void Core_rolls_what_DM_Tools_1_rolled()
    {
        Assert.True(_treasureTables.Count > 0 && _tables.Count > 0 && _spells.Count > 0 && _items.Count > 0, "The shipped database has no loot to roll.");

        for (int seed = 1; seed <= Seeds; seed++)
        {
            Assert.Equal(LegacyScenario(seed), CoreScenario(seed));
        }
    }

    public void Dispose()
    {
        DatabaseInfo.DatabasePath = _previousDatabasePath;
        _database.Dispose();
    }

    private List<string> LegacyScenario(int seed)
    {
        LootRoller.Random = new Random(seed);
        var generator = new TreasureGenerator(_items.ToDictionary(item => item.Id), _spells, _tables, LootGeneratorDataController.LoadEntries);
        List<string> log = [];
        List<string> results = [];
        void Add(IEnumerable<LegacyLoot> loot) => results.AddRange(loot.Select(Describe));

        foreach (Old.TreasureTable table in _treasureTables)
        {
            Add(generator.RollTreasure(table, 2, log));
        }

        foreach (Old.LootTable table in _tables.Take(12))
        {
            Add(generator.RollEntries(LootGeneratorDataController.LoadEntries(table.Id), 5, log));
        }

        for (int level = 0; level <= 9; level++)
        {
            Add([generator.SpellScroll(level, null, log), generator.SpellScroll(level, "Wizard", log)]);
        }

        foreach (string coin in TreasureGenerator.CoinOrder)
        {
            Add([generator.RollCoins("4d6*100", coin, log)]);
        }

        results.AddRange(LootRoller.PickDistinct(_items.Take(300).ToList(), 5).Select(item => item.Name));
        results.AddRange(Quantities.Select(text => LootRoller.RollQuantity(text).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        return [.. results, .. log];
    }

    private List<string> CoreScenario(int seed)
    {
        var dice = new RandomDiceRoller(new Random(seed));
        var catalog = new LootCatalog(
            [.. _items.Select(LegacyCopies.Of)],
            [.. _spells.Select(LegacyCopies.Of)],
            [.. _tables.Select(LegacyCopies.Of)],
            tableId => [.. LootGeneratorDataController.LoadEntries(tableId).Select(LegacyCopies.Of)]);
        var roller = new TreasureRoller(catalog, dice);
        List<string> log = [];
        List<string> results = [];
        void Add(IEnumerable<CoreLoot> loot) => results.AddRange(loot.Select(Describe));

        foreach (Old.TreasureTable table in _treasureTables)
        {
            Add(roller.RollTreasure(LegacyCopies.Of(table), 2, log));
        }

        foreach (Old.LootTable table in _tables.Take(12))
        {
            Add(roller.RollEntries(catalog.EntriesOf(table.Id), 5, log));
        }

        for (int level = 0; level <= 9; level++)
        {
            Add([roller.SpellScroll(level, "", log), roller.SpellScroll(level, "Wizard", log)]);
        }

        foreach (string coin in Coins.Order)
        {
            Add([roller.RollCoins("4d6*100", coin, log)]);
        }

        results.AddRange(RandomPicks.PickDistinct(_items.Take(300).Select(LegacyCopies.Of).ToList(), 5, dice).Select(item => item.Name));
        results.AddRange(Quantities.Select(text => DiceExpression.Roll(text, dice).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        return [.. results, .. log];
    }

    private static string Describe(LegacyLoot loot) =>
        $"{loot.Name}|{loot.Coin ?? ""}|{loot.Quantity}|{loot.UnitValueGp}|{loot.Item?.Id}|{loot.Spell?.Id}";

    private static string Describe(CoreLoot loot) =>
        $"{loot.Name}|{loot.Coin}|{loot.Quantity}|{loot.UnitValueGp}|{loot.Item?.Id}|{loot.Spell?.Id}";
}
