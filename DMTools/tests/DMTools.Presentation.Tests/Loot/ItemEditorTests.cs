using DMTools.Domain.Loot;
using DMTools.Presentation.Loot;
using DMTools.TestKit;
using static DMTools.Presentation.Tests.Loot.LootHarness;

namespace DMTools.Presentation.Tests.Loot;

public sealed class ItemEditorTests
{
    [Fact]
    public async Task A_new_item_is_an_uncommon_homebrew_wondrous_item_shown_after_its_save()
    {
        using var loot = new LootHarness();
        await loot.Page.NewItemCommand.ExecuteAsync(null);
        ItemEditorViewModel editor = loot.Editor;
        Assert.Equal(("New Item", "Wondrous Item", "Uncommon", "Homebrew", false), (editor.Title, editor.Category, editor.Rarity, editor.Source, editor.IsDirty));

        editor.ItemName = " Lucky Coin ";
        editor.Rarity = Rarities.Mundane;
        editor.SaveCommand.Execute(null);
        await loot.Navigation.GoBackAsync();

        Item saved = loot.Store.FindItem(loot.Page.Details.Item!.Id)!;
        Assert.Equal(("Lucky Coin", false), (saved.Name, saved.IsMagic));
    }

    [Theory]
    [InlineData("12,5", "en-US")]
    [InlineData("12.5", "en-US")]
    [InlineData("12,5", "fr-FR")]
    [InlineData("12.5", "fr-FR")]
    public void A_value_reads_with_a_dot_or_a_comma_in_every_language(string typed, string culture)
    {
        using CultureScope scope = culture == "fr-FR" ? CultureScope.French() : CultureScope.English();

        Assert.True(ItemNumbers.TryParse(typed, out decimal? value));
        Assert.Equal(12.5m, value);
    }

    [Fact]
    public void A_number_shows_up_to_four_decimals_and_what_is_not_a_number_is_refused()
    {
        Assert.Equal("0.075", ItemNumbers.Text(0.075m));
        Assert.False(ItemNumbers.TryParse("12 gp", out _));
        Assert.False(ItemNumbers.TryParse("-3", out _));
        Assert.True(ItemNumbers.TryParse(" ", out decimal? none) && none is null);
    }

    [Fact]
    public async Task A_value_that_is_not_a_number_stops_the_save()
    {
        using var loot = new LootHarness();
        loot.ChooseItem("Bag of Holding");
        await loot.Page.EditItemCommand.ExecuteAsync(null);

        loot.Editor.ValueText = "lots";

        Assert.Contains(ItemEditorViewModel.ValueNotANumber, loot.Editor.Problems);
        Assert.False(loot.Editor.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task An_untouched_imported_item_saves_as_it_was()
    {
        var odd = new Item { Name = "Odd Gem ", Category = "", Rarity = "Unknown", IsMagic = false, Source = "DMG", Weight = 0.075m, AttunementNote = "by a gnome" };
        using var loot = new LootHarness();
        loot.Store.Save(odd);
        loot.Page.OnShown();
        loot.Page.ItemList.MagicOnly = false;
        loot.ChooseItem("Odd Gem ");
        await loot.Page.EditItemCommand.ExecuteAsync(null);
        ItemEditorViewModel editor = loot.Editor;
        Assert.False(editor.IsDirty);
        Assert.Contains("Unknown", editor.RarityChoices);

        editor.Properties = "Glows.";
        editor.SaveCommand.Execute(null);

        Item saved = loot.Store.FindItem(odd.Id)!;
        Assert.Equal(("Odd Gem ", "", "Unknown", false, 0.075m, "by a gnome"), (saved.Name, saved.Category, saved.Rarity, saved.IsMagic, saved.Weight, saved.AttunementNote));
    }

    [Fact]
    public async Task A_homebrew_copy_is_a_new_homebrew_item_and_leaves_the_original()
    {
        using var loot = new LootHarness();
        loot.ChooseItem("Bag of Holding");
        await loot.Page.CopyItemCommand.ExecuteAsync(null);
        Assert.Equal(("New Homebrew Item (from Bag of Holding)", "Homebrew", true), (loot.Editor.Title, loot.Editor.Source, loot.Editor.IsDirty));
        loot.Editor.ItemName = "Bag of Many Things";
        loot.Editor.SaveCommand.Execute(null);

        Assert.Equal("DMG", loot.Store.FindItem(Holding.Id)!.Source);
    }

    [Fact]
    public async Task Deleting_an_item_asks_first()
    {
        using var loot = new LootHarness();
        loot.ChooseItem("Potion of Healing");
        loot.Dialogs.Confirmations.Enqueue(false);

        await loot.Page.DeleteItemCommand.ExecuteAsync(null);

        Assert.NotNull(loot.Store.FindItem(Healing.Id));
        Assert.Contains(loot.Dialogs.Asked, question => question.Contains("keep the line, as a name-only entry", StringComparison.Ordinal));
    }
}
