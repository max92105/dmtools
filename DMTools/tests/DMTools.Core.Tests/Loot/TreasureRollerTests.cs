using DMTools.Core.Loot;
using DMTools.Core.Tests.Fakes;
using DMTools.Domain.Loot;
using DMTools.Domain.Spells;

namespace DMTools.Core.Tests.Loot;

public class TreasureRollerTests
{
    private static readonly Item Longsword = new() { Name = "Longsword", ValueGp = 15 };
    private static readonly Item Scroll = new() { Name = "Spell Scroll (1st Level)" };
    private static readonly Spell MagicMissile = new() { Name = "Magic Missile", Level = 1, Source = "PHB", Classes = "Sorcerer, Wizard" };
    private static readonly Spell Playtest = new() { Name = "Playtest", Level = 1, Source = "UA2020", Classes = "Wizard" };

    [Fact]
    public void A_line_linked_to_an_item_gives_the_item()
    {
        List<string> log = [];
        LootTableEntry[] entries = [new() { ItemId = Longsword.Id, Name = "Longsword", Quantity = "1d4" }];

        RolledLoot loot = Assert.Single(Roller(new ScriptedDice(3)).RollEntries(entries, 1, log));

        Assert.Equal((Longsword, 3), (loot.Item, loot.Quantity));
        Assert.Equal(["3 × Longsword"], log);
    }

    [Fact]
    public void A_coin_line_gives_coins()
    {
        List<string> log = [];
        LootTableEntry[] entries = [new() { Name = "2d4*10 sp" }];

        RolledLoot loot = Assert.Single(Roller(new ScriptedDice(3, 2)).RollEntries(entries, 1, log));

        Assert.Equal(("sp", 50, 0.1m), (loot.Coin, loot.Quantity, loot.UnitValueGp));
        Assert.Equal(["2d4*10 sp → 50 sp"], log);
    }

    [Fact]
    public void A_spell_scroll_line_gets_a_spell_from_the_books()
    {
        LootTableEntry[] entries = [new() { Name = "Spell Scroll (1st Level)" }];

        RolledLoot loot = Assert.Single(Roller(new ScriptedDice()).RollEntries(entries, 1, []));

        Assert.Equal(MagicMissile, loot.Spell);
        Assert.Equal(Scroll, loot.Item);
        Assert.Equal("Spell Scroll (1st Level): Magic Missile", loot.Name);
    }

    [Fact]
    public void A_spell_scroll_without_a_spell_says_so()
    {
        List<string> log = [];

        RolledLoot loot = Roller(new ScriptedDice()).SpellScroll(5, "Bard", log);

        Assert.Null(loot.Spell);
        Assert.Equal(["Spell Scroll (5th Level): no 5th level spell for Bard in the spell list"], log);
    }

    [Fact]
    public void Playtest_classes_and_spells_are_left_out()
        => Assert.Equal(["Sorcerer", "Wizard"], Roller(new ScriptedDice()).SpellClasses());

    [Fact]
    public void Individual_treasure_rolls_the_row_of_its_d100()
    {
        var table = new TreasureTable
        {
            Kind = TreasureTable.IndividualKind,
            Name = "Challenge 0-4",
            Rows = [new TreasureRow { Min = 1, Max = 30, Coins = new() { ["cp"] = "5d6" } }, new TreasureRow { Min = 31, Max = 100, Coins = new() { ["sp"] = "4d6" } }],
        };
        List<string> log = [];

        RolledLoot loot = Assert.Single(Roller(new ScriptedDice(25, 1, 2, 3, 4, 5)).RollTreasure(table, 1, log));

        Assert.Equal(("cp", 15), (loot.Coin, loot.Quantity));
        Assert.Equal(["Individual treasure — Challenge 0-4", "  d100 = 25", "  5d6 cp → 15 cp"], log);
    }

    [Fact]
    public void A_missing_magic_item_table_leaves_a_reminder()
    {
        var table = new TreasureTable
        {
            Kind = TreasureTable.HoardKind,
            Name = "Challenge 5-10",
            Rows = [new TreasureRow { Min = 1, Max = 100, MagicItems = [new TreasureRoll { Type = "A", Amount = "1" }] }],
        };

        RolledLoot loot = Assert.Single(Roller(new ScriptedDice(40)).RollTreasure(table, 1, []));

        Assert.Equal("Roll on Magic Item Table A", loot.Name);
    }

    [Fact]
    public void Gems_without_their_table_are_worth_the_rows_value()
    {
        var table = new TreasureTable
        {
            Kind = TreasureTable.HoardKind,
            Name = "Challenge 0-4",
            Rows = [new TreasureRow { Min = 1, Max = 100, Gems = new TreasureRoll { Type = "50", Amount = "2" } }],
        };

        RolledLoot loot = Assert.Single(Roller(new ScriptedDice(70)).RollTreasure(table, 1, []));

        Assert.Equal(("Gemstone (50 gp)", 2, 50m), (loot.Name, loot.Quantity, loot.UnitValueGp));
    }

    [Fact]
    public void A_hoard_rolls_its_coins_then_its_gems_on_their_table()
    {
        var gemTable = new LootTable { Name = "DMG Gemstones (10 gp)" };
        LootTableEntry[] gems = [new() { LootTableId = gemTable.Id, Name = "Azurite" }];
        var hoard = new TreasureTable
        {
            Kind = TreasureTable.HoardKind,
            Name = "Challenge 0-4",
            Coins = new() { ["gp"] = "2d6*10" },
            Rows = [new TreasureRow { Min = 1, Max = 100, Gems = new TreasureRoll { Type = "10", Amount = "1" } }],
        };
        var roller = new TreasureRoller(new LootCatalog([], [], [gemTable], _ => gems), new ScriptedDice(3, 4, 60));
        List<string> log = [];

        List<RolledLoot> loot = roller.RollTreasure(hoard, 1, log);

        Assert.Equal([("gp", 70, 1m), ("", 1, 10m)], loot.Select(rolled => (rolled.Coin, rolled.Quantity, rolled.UnitValueGp!.Value)));
        Assert.Equal("Azurite", loot[1].Name);
        Assert.Equal(["Hoard — Challenge 0-4", "  2d6*10 gp → 70 gp", "  d100 = 60", "    1 = 1 × gemstones worth 10 gp", "      Azurite"], log);
    }

    private static TreasureRoller Roller(IDiceRoller dice) =>
        new(new LootCatalog([Longsword, Scroll], [MagicMissile, Playtest], [], _ => []), dice);
}
