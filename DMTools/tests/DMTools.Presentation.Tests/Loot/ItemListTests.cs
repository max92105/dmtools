using DMTools.Presentation.Loot;

namespace DMTools.Presentation.Tests.Loot;

public sealed class ItemListTests
{
    [Fact]
    public void The_magic_items_are_listed_at_first_with_their_rarity_and_summary()
    {
        using var loot = new LootHarness();

        Assert.Equal(["Bag of Holding", "Cloak of Elvenkind", "Potion of Healing", "Wand of Fireballs"], loot.ListedItems());
        ItemRow cloak = loot.Page.ItemList.Items[1];
        Assert.Equal(("Uncommon", " · Wondrous Item · attunement · DMG", ""), (cloak.Rarity, cloak.SummaryAfterRarity, cloak.ValueText));
        Assert.Equal("4 items", loot.Page.ItemList.CountText);
    }

    [Fact]
    public void Each_filter_narrows_the_list_and_Clear_Filters_brings_back_the_magic_items()
    {
        using var loot = new LootHarness();
        ItemListPanel list = loot.Page.ItemList;

        list.RarityChips.Single(chip => chip.Rarity == "Uncommon").IsChecked = true;
        Assert.Equal(["Bag of Holding", "Cloak of Elvenkind"], loot.ListedItems());

        list.SelectedAttunement = ItemListPanel.RequiresAttunement;
        Assert.Equal(["Cloak of Elvenkind"], loot.ListedItems());

        list.ClearFiltersCommand.Execute(null);
        list.MagicOnly = false;
        list.SelectedCategory = "Weapon";
        Assert.Equal(["Longsword"], loot.ListedItems());

        list.ClearFiltersCommand.Execute(null);
        Assert.Equal(4, loot.ListedItems().Count);
    }

    [Fact]
    public void The_search_waits_for_a_pause_and_looks_in_descriptions_from_three_letters()
    {
        using var loot = new LootHarness();

        loot.Page.ItemList.SearchText = "fireball";
        Assert.Equal(4, loot.Page.ItemList.Items.Count);
        Assert.Equal(["Wand of Fireballs"], loot.ListedItems());

        loot.Page.ItemList.SearchText = "wa";
        Assert.Equal(["Wand of Fireballs"], loot.ListedItems());
    }

    [Fact]
    public void Roll_random_picks_different_items_among_those_listed_into_the_rolled_loot()
    {
        using var loot = new LootHarness();
        loot.Page.RandomCountText = "250";

        loot.Page.RollRandomCommand.Execute(null);

        Assert.Equal("100", loot.Page.RandomCountText);
        Assert.Equal(4, loot.Session.Loot.Count);
        Assert.Equal("4 items · known value 550 gp", loot.Page.Rolled.TotalText);
    }

    [Fact]
    public async Task A_saved_item_the_filters_hide_is_shown_without_another_item_chosen_in_the_list()
    {
        using var loot = new LootHarness();
        loot.ChooseItem("Wand of Fireballs");
        loot.Page.ItemList.SelectedSource = "DMG";

        await loot.Page.NewItemCommand.ExecuteAsync(null);
        loot.Editor.ItemName = "Lucky Coin";
        loot.Editor.SaveCommand.Execute(null);
        await loot.Navigation.GoBackAsync();

        Assert.Null(loot.Page.ItemList.SelectedItem);
        Assert.Equal("Lucky Coin", loot.Page.Details.Heading);
    }

    [Fact]
    public void An_item_chosen_in_the_list_shows_its_details_and_can_be_added_to_a_table()
    {
        using var loot = new LootHarness();

        loot.ChooseItem("Wand of Fireballs");

        LootDetails details = loot.Page.Details;
        Assert.Equal(("Wand of Fireballs", "Rare (requires attunement by a spellcaster)", "Wand · DMG"), (details.Heading, details.RarityLine, details.Meta));
        Assert.True(details.CanAddToTable);
        Assert.True(loot.Page.EditItemCommand.CanExecute(null));
    }
}
