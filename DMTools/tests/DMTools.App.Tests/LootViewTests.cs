using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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
}
