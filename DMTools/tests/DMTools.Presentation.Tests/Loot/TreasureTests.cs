using DMTools.Domain.Loot;
using DMTools.Presentation.Loot;
using DMTools.TestKit.Fakes;
using static DMTools.Presentation.Tests.Loot.LootHarness;

namespace DMTools.Presentation.Tests.Loot;

public sealed class TreasureTests
{
    private static readonly TreasureTable Individual04 = new()
    {
        Kind = TreasureTable.IndividualKind,
        Name = "Challenge 0–4",
        MinCr = 0,
        MaxCr = 4,
        Rows = [new TreasureRow { Min = 1, Max = 100, Coins = new() { ["gp"] = "2d6" } }],
    };

    private static readonly TreasureTable Individual510 = new() { Kind = TreasureTable.IndividualKind, Name = "Challenge 5–10", MinCr = 5, MaxCr = 10 };

    private static readonly TreasureTable Hoard04 = new()
    {
        Kind = TreasureTable.HoardKind,
        Name = "Hoard 0–4",
        MinCr = 0,
        MaxCr = 4,
        Rows = [new TreasureRow { Min = 1, Max = 100, MagicItems = [new TreasureRoll { Type = "A", Amount = "1" }] }],
    };

    private static readonly TreasureTable Hoard510 = new() { Kind = TreasureTable.HoardKind, Name = "Hoard 5–10", MinCr = 5, MaxCr = 10 };

    [Fact]
    public void The_bands_follow_the_kind_and_keep_the_same_challenge_rating()
    {
        using var loot = new LootHarness(treasureTables: [Individual510, Individual04, Hoard04, Hoard510]);
        TreasurePanel treasure = loot.Page.Treasure;
        Assert.Equal(["Challenge 0–4", "Challenge 5–10"], treasure.Bands.Select(band => band.Name));

        treasure.SelectedBand = treasure.Bands[1];
        treasure.IsHoard = true;

        Assert.Equal(("Hoard 5–10", "HOARDS"), (treasure.SelectedBand?.Name, treasure.CountLabel));
    }

    [Fact]
    public void Individual_treasure_rolls_its_coins_and_logs_every_die()
    {
        using var loot = new LootHarness(new ScriptedDice(50, 3, 4), [Individual04]);

        loot.Page.RollTreasureCommand.Execute(null);

        Assert.Equal(("gp", 7), (loot.Session.Loot.Single().Loot.Coin, loot.Session.Loot.Single().Quantity));
        Assert.Contains("Individual treasure — Challenge 0–4", loot.Page.Log.Text, StringComparison.Ordinal);
        Assert.Contains("d100 = 50", loot.Page.Log.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_hoard_rolls_on_the_DMG_table_even_when_a_table_of_the_user_has_its_name()
    {
        using var loot = new LootHarness(new ScriptedDice(10), [Hoard04]);
        var mine = new LootTable { Name = "DMG Magic Item Table A" };
        var dmg = new LootTable { Name = "DMG Magic Item Table A", Source = LootTable.DungeonMastersGuideSource };
        loot.Store.SaveTable(mine);
        loot.Store.SaveTable(dmg);
        loot.Store.SaveEntry(new LootTableEntry { LootTableId = mine.Id, Name = "Longsword", ItemId = Longsword.Id });
        loot.Store.SaveEntry(new LootTableEntry { LootTableId = dmg.Id, Name = "Potion of Healing", ItemId = Healing.Id });
        loot.Page.OnShown();
        loot.Page.Treasure.IsHoard = true;

        loot.Page.RollTreasureCommand.Execute(null);

        Assert.Equal("Potion of Healing", loot.Session.Loot.Single().Loot.Name);
    }

    [Fact]
    public async Task A_DMG_table_deleted_is_missing_at_once_for_the_hoard_roll_and_the_log_says_so()
    {
        using var loot = new LootHarness(new ScriptedDice(10), [Hoard04]);
        var dmg = new LootTable { Name = "DMG Magic Item Table A", Source = LootTable.DungeonMastersGuideSource };
        loot.Store.SaveTable(dmg);
        loot.Store.SaveEntry(new LootTableEntry { LootTableId = dmg.Id, Name = "Potion of Healing", ItemId = Healing.Id });
        loot.Page.OnShown();
        loot.Page.Mode = LootGeneratorViewModel.TablesMode;
        loot.Dialogs.Confirmations.Enqueue(true);
        await loot.Page.TablesPanel.DeleteTableCommand.ExecuteAsync(null);
        loot.Page.Treasure.IsHoard = true;

        loot.Page.RollTreasureCommand.Execute(null);

        Assert.Contains("is not among the loot tables", loot.Page.Log.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(loot.Session.Loot, kept => kept.Loot.Name == "Potion of Healing");
    }

    [Fact]
    public async Task Coins_roll_the_dice_typed_and_refuse_what_is_not_dice()
    {
        using var loot = new LootHarness();
        loot.Page.Treasure.CoinDice = "lots";
        await loot.Page.RollCoinsCommand.ExecuteAsync(null);
        Assert.Contains(TreasurePanel.NotDice, loot.Dialogs.Asked);

        loot.Page.Treasure.CoinDice = "150";
        loot.Page.Treasure.SelectedCoin = "pp";
        await loot.Page.RollCoinsCommand.ExecuteAsync(null);

        Assert.Equal(("pp", 150), (loot.Session.Loot.Single().Loot.Coin, loot.Session.Loot.Single().Quantity));
        Assert.Equal("150 pp → 150 pp", loot.Page.Log.Text);
    }

    [Fact]
    public void A_spell_scroll_gets_a_spell_of_its_level_and_class_list()
    {
        // Sort keys: Shield first for the first scroll, Magic Missile first for the second.
        using var loot = new LootHarness(new ScriptedDice().ThenSortKeys(0, 1, 1, 0));
        Assert.Contains("Wizard", loot.Page.Treasure.ScrollClasses);
        loot.Page.Treasure.SelectedScrollClass = "Wizard";
        loot.Page.Treasure.ScrollCountText = "2";

        loot.Page.RollScrollCommand.Execute(null);

        Assert.Equal(["Spell Scroll (1st Level): Shield", "Spell Scroll (1st Level): Magic Missile"], loot.Session.Loot.Select(kept => kept.Loot.Name));
    }

    [Fact]
    public void Without_treasure_tables_the_panel_says_so_and_the_log_clears()
    {
        using var loot = new LootHarness();
        loot.Session.AppendLog(["a roll"]);

        loot.Page.Log.ClearCommand.Execute(null);

        Assert.Equal(TreasurePanel.NoTreasureTables, loot.Page.Treasure.MissingTables);
        Assert.False(loot.Page.RollTreasureCommand.CanExecute(null));
        Assert.Equal("", loot.Page.Log.Text);
    }
}
