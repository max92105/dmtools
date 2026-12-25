using DMTools.Core.Loot;
using DMTools.Presentation.Loot;
using static DMTools.Presentation.Tests.Loot.LootHarness;

namespace DMTools.Presentation.Tests.Loot;

public sealed class RolledLootTests
{
    [Fact]
    public void Identical_results_merge_and_coins_stay_on_top_platinum_first()
    {
        var session = new LootSession();

        session.Add([new RolledLoot { Name = "Potion of Healing", Item = Healing, Quantity = 1 }, Coins("sp", 30)]);
        session.Add([Coins("pp", 2), new RolledLoot { Name = "Potion of Healing", Item = Healing, Quantity = 2 }, Coins("sp", 5)]);

        Assert.Equal([("pp", 2), ("sp", 35), ("", 3)], session.Loot.Select(kept => (kept.Loot.Coin, kept.Quantity)));
    }

    [Fact]
    public void The_same_name_at_another_value_is_another_line()
    {
        var session = new LootSession();

        session.Add([new RolledLoot { Name = "Gemstone (10 gp)", UnitValueGp = 10, Quantity = 1 }, new RolledLoot { Name = "Gemstone (10 gp)", UnitValueGp = 50, Quantity = 1 }]);

        Assert.Equal(2, session.Loot.Count);
    }

    [Fact]
    public async Task The_lines_and_total_copy_as_text()
    {
        using var loot = new LootHarness();
        loot.Session.Add([Coins("gp", 1250), new RolledLoot { Name = "Wand of Fireballs", Item = Fireballs, Quantity = 1 }, new RolledLoot { Name = "Potion of Healing", Item = Healing, Quantity = 2 }]);

        await loot.Page.Rolled.CopyCommand.ExecuteAsync(null);

        string expected = string.Join(Environment.NewLine,
            "1,250 gp", "Wand of Fireballs (Rare, attunement)", "2 × Potion of Healing (Common, 100 gp)", "3 items · coins worth 1,250 gp · known value 1,350 gp") + Environment.NewLine;
        Assert.Equal([expected], loot.Outside.Copied);
    }

    [Fact]
    public async Task The_rolled_loot_stays_when_the_page_is_left_and_opened_again()
    {
        using var loot = new LootHarness();
        loot.Page.RollRandomCommand.Execute(null);
        await loot.Navigation.NavigateToAsync<DMTools.Presentation.MainMenu.MainMenuViewModel>();

        loot.Navigation.ShowStartPage<LootGeneratorViewModel>();

        Assert.Equal(3, loot.Page.Rolled.Rows.Count);
    }

    [Fact]
    public void A_rolled_coin_and_a_rolled_spell_scroll_show_in_the_details()
    {
        using var loot = new LootHarness();
        loot.Session.Add([Coins("ep", 40), new RolledLoot { Name = "Spell Scroll (1st Level): Shield", Spell = Shield, Quantity = 1 }]);

        loot.Page.Rolled.SelectedRow = loot.Page.Rolled.Rows[0];
        Assert.Equal("40 ep (electrum pieces) — worth 20 gp.", loot.Page.Details.Message);

        loot.Page.Rolled.SelectedRow = loot.Page.Rolled.Rows[1];
        Assert.Equal(("Shield", "Spell Scroll (1st Level) · Sorcerer, Wizard · PHB"), (loot.Page.Details.Heading, loot.Page.Details.Meta));
        Assert.Null(loot.Page.Details.Item);
    }

    [Fact]
    public async Task A_rolled_item_deleted_since_shows_as_a_name_only_without_edit()
    {
        using var loot = new LootHarness();
        loot.Session.Add([new RolledLoot { Name = "Bag of Holding", Item = Holding, Quantity = 1 }]);
        loot.ChooseItem("Bag of Holding");
        loot.Dialogs.Confirmations.Enqueue(true);
        await loot.Page.DeleteItemCommand.ExecuteAsync(null);

        loot.Page.Rolled.SelectedRow = loot.Page.Rolled.Rows[0];

        Assert.Equal("Bag of Holding — not in the item list (no details).", loot.Page.Details.Message);
        Assert.False(loot.Page.EditItemCommand.CanExecute(null));
    }

    private static RolledLoot Coins(string coin, int amount) => new() { Name = coin, Coin = coin, Quantity = amount, UnitValueGp = DMTools.Core.Loot.Coins.ValueInGold(coin) };
}
