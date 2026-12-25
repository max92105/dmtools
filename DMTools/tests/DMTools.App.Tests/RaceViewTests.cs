using Avalonia.Controls;
using Avalonia.VisualTree;
using DMTools.App.Controls;
using DMTools.App.Views;
using DMTools.Domain.Races;
using DMTools.Presentation.Races;
using DMTools.Presentation.Shell;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Tests;

public sealed class RaceViewTests(HeadlessSession session)
{
    [Fact]
    public Task The_races_page_lists_the_races_and_the_traits_of_the_one_selected() => session.RunAsync(() =>
    {
        using ServiceProvider services = TestWindows.Services(races: Races());
        MainWindow window = TestWindows.OpenMainWindow(services);

        window.Button("Races").Command!.Execute(null);
        TestWindows.Settle();

        var page = Assert.IsType<RacesViewModel>(((ShellViewModel)window.DataContext!).Navigation.CurrentPage);
        page.SelectedRace = page.RaceEntries[1];
        TestWindows.Settle();
        Assert.Contains(window.GetVisualDescendants().OfType<SelectableTextBlock>(), text => text.Text == "Elf Traits");
        Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Frail");
        Assert.Contains("drawback", window.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "\u22122").Classes);
        window.Close();
    });

    [Fact]
    public Task The_trait_editor_offers_only_the_italic_button_and_shows_its_preview() => session.RunAsync(() =>
    {
        using ServiceProvider services = TestWindows.Services(races: Races());
        MainWindow window = TestWindows.OpenMainWindow(services);
        window.Button("Races").Command!.Execute(null);
        TestWindows.Settle();

        window.Button("+ New Trait").Command!.Execute(null);
        TestWindows.Settle();

        Assert.IsType<RaceTraitEditorViewModel>(((ShellViewModel)window.DataContext!).Navigation.CurrentPage);
        Assert.Single(window.GetVisualDescendants().OfType<HtmlPreview>());
        Assert.True(window.Button("*Italic*").IsEffectivelyVisible);
        Assert.False(window.Button("• Bullet").IsEffectivelyVisible);
        window.Close();
    });

    private static InMemoryRaceRepository Races()
    {
        var races = new InMemoryRaceRepository();
        var elf = new Race { Name = "Elf" };
        races.SaveRace(elf);
        races.SaveTrait(new RaceTrait { RaceId = elf.Id, Name = "Frail", Cost = -2, Description = "Weaker." });
        return races;
    }
}
