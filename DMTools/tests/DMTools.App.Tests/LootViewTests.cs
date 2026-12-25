using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using DMTools.App.Views;
using DMTools.Domain.Loot;
using DMTools.Presentation.Loot;
using DMTools.Presentation.Shell;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Tests;

public sealed class LootViewTests(HeadlessSession session)
{
    [Fact]
    public Task The_loot_generator_lists_the_items_with_their_rarity_in_its_colour() => session.RunAsync(() =>
    {
        var loot = new InMemoryLootStore();
        loot.Save(new Item { Name = "Wand of Fireballs", Category = "Wand", Rarity = "Rare", IsMagic = true, Source = "DMG" });
        using ServiceProvider services = TestWindows.Services(loot: loot);
        MainWindow window = TestWindows.OpenMainWindow(services);

        window.Button("Loot Generator").Command!.Execute(null);
        TestWindows.Settle();

        Assert.IsType<LootGeneratorViewModel>(((ShellViewModel)window.DataContext!).Navigation.CurrentPage);
        Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Wand of Fireballs");
        ToggleButton rare = window.GetVisualDescendants().OfType<ToggleButton>().Single(chip => Equals(chip.Content, "Rare"));
        Assert.Equal(Color.Parse("#5C9BE6"), ((ISolidColorBrush)rare.Foreground!).Color);
        window.Close();
    });

    [Fact]
    public Task A_weight_typed_then_Roll_clicked_at_once_is_saved_before_the_roll() => session.RunAsync(() =>
    {
        var loot = new InMemoryLootStore();
        var table = new LootTable { Name = "Pockets" };
        loot.SaveTable(table);
        loot.SaveEntry(new LootTableEntry { LootTableId = table.Id, Name = "Copper ring", Weight = 1, SortOrder = 0 });
        loot.SaveEntry(new LootTableEntry { LootTableId = table.Id, Name = "Silver ring", Weight = 1, SortOrder = 1 });
        using ServiceProvider services = TestWindows.Services(loot: loot);
        MainWindow window = TestWindows.OpenMainWindow(services);
        window.Button("Loot Generator").Command!.Execute(null);
        TestWindows.Settle();
        var page = (LootGeneratorViewModel)((ShellViewModel)window.DataContext!).Navigation.CurrentPage!;
        page.Mode = LootGeneratorViewModel.TablesMode;
        TestWindows.Settle();

        TextBox weight = window.GetVisualDescendants().OfType<TextBox>().Single(box => AutomationProperties.GetName(box) == "Weight of Copper ring");
        weight.Focus();
        weight.Text = "0";
        Click(window, window.Button("Roll"));

        Assert.Equal(0, loot.GetEntries(table.Id)[0].Weight);
        Assert.Equal("Silver ring", Assert.Single(page.Rolled.Rows).Name);
        window.Close();
    });

    [Fact]
    public Task Enter_in_the_coin_box_rolls_the_coins_into_the_rolled_loot_and_the_log() => session.RunAsync(() =>
    {
        using ServiceProvider services = TestWindows.Services();
        MainWindow window = TestWindows.OpenMainWindow(services);
        window.Button("Loot Generator").Command!.Execute(null);
        TestWindows.Settle();
        var page = (LootGeneratorViewModel)((ShellViewModel)window.DataContext!).Navigation.CurrentPage!;
        page.Rolled.ClearCommand.Execute(null);
        page.Log.ClearCommand.Execute(null);
        page.Mode = LootGeneratorViewModel.TreasureMode;
        TestWindows.Settle();

        TextBox dice = window.GetVisualDescendants().OfType<TextBox>().Single(box => AutomationProperties.GetName(box) == "Coin dice");
        dice.Focus();
        dice.Text = "150";
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        TestWindows.Settle();

        Assert.Equal("150 gp", Assert.Single(page.Rolled.Rows).QuantityText);
        Assert.Contains("150 gp", window.GetVisualDescendants().OfType<TextBox>().Single(box => AutomationProperties.GetName(box) == "Roll log").Text, StringComparison.Ordinal);
        window.Close();
    });

    [Fact]
    public Task A_weight_that_is_not_a_number_shows_the_weight_kept_once_Enter_is_pressed() => session.RunAsync(() =>
    {
        var loot = new InMemoryLootStore();
        var table = new LootTable { Name = "Pockets" };
        loot.SaveTable(table);
        loot.SaveEntry(new LootTableEntry { LootTableId = table.Id, Name = "Copper ring", Weight = 3, SortOrder = 0 });
        using ServiceProvider services = TestWindows.Services(loot: loot);
        MainWindow window = TestWindows.OpenMainWindow(services);
        window.Button("Loot Generator").Command!.Execute(null);
        TestWindows.Settle();
        ((LootGeneratorViewModel)((ShellViewModel)window.DataContext!).Navigation.CurrentPage!).Mode = LootGeneratorViewModel.TablesMode;
        TestWindows.Settle();

        TextBox weight = window.GetVisualDescendants().OfType<TextBox>().Single(box => AutomationProperties.GetName(box) == "Weight of Copper ring");
        weight.Focus();
        weight.Text = "abc";
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        TestWindows.Settle();

        Assert.Equal("3", weight.Text);
        Assert.Equal(3, loot.GetEntries(table.Id)[0].Weight);
        window.Close();
    });

    [Fact]
    public Task The_item_editor_opens_from_the_details() => session.RunAsync(() =>
    {
        var loot = new InMemoryLootStore();
        loot.Save(new Item { Name = "Wand of Fireballs", Category = "Wand", Rarity = "Rare", IsMagic = true, Source = "DMG" });
        using ServiceProvider services = TestWindows.Services(loot: loot);
        MainWindow window = TestWindows.OpenMainWindow(services);
        window.Button("Loot Generator").Command!.Execute(null);
        TestWindows.Settle();
        var page = (LootGeneratorViewModel)((ShellViewModel)window.DataContext!).Navigation.CurrentPage!;
        page.ItemList.SelectedItem = page.ItemList.Items[0];
        TestWindows.Settle();

        window.Button("Edit").Command!.Execute(null);
        TestWindows.Settle();

        var editor = Assert.IsType<ItemEditorViewModel>(((ShellViewModel)window.DataContext!).Navigation.CurrentPage);
        Assert.False(editor.IsDirty);
        window.Close();
    });

    /// <summary>A real click: the pointer goes down and up on the button, as a mouse does (the focus moves to it first).</summary>
    private static void Click(MainWindow window, Button button)
    {
        Point center = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        TestWindows.Settle();
    }
}
