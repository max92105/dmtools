using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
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
    private static readonly string[] SavedNames = ["Keen", "Keen Senses"];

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

    [Fact]
    public Task The_formatting_keys_work_only_in_the_effect_box_and_only_for_its_buttons() => session.RunAsync(() =>
    {
        using ServiceProvider services = TestWindows.Services(races: Races());
        MainWindow window = TestWindows.OpenMainWindow(services);
        window.Button("Races").Command!.Execute(null);
        TestWindows.Settle();
        window.Button("+ New Trait").Command!.Execute(null);
        TestWindows.Settle();
        var editor = (RaceTraitEditorViewModel)((ShellViewModel)window.DataContext!).Navigation.CurrentPage!;
        editor.Effect.Text = "You cast misty step.";
        TestWindows.Settle();

        // In the name box, Ctrl+I does nothing to the effect.
        window.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "NameBox").Focus();
        Press(window, PhysicalKey.I);
        Assert.Equal("You cast misty step.", editor.Effect.Text);

        TextBox effect = window.GetVisualDescendants().OfType<FormattedTextBox>().Single().TextBox;
        effect.Focus();
        effect.SelectionStart = 9;
        effect.SelectionEnd = 19;
        TestWindows.Settle();
        Press(window, PhysicalKey.I);
        Assert.Equal("You cast *misty step*.", editor.Effect.Text);

        // The layout buttons are not shown for an effect: their keys do nothing either.
        Press(window, PhysicalKey.N, RawInputModifiers.Shift);
        Assert.Equal("You cast *misty step*.", editor.Effect.Text);
        window.Close();
    });

    [Fact]
    public Task A_trait_saved_twice_through_the_view_keeps_its_race() => session.RunAsync(() =>
    {
        InMemoryRaceRepository races = Races();
        using ServiceProvider services = TestWindows.Services(races: races);
        MainWindow window = TestWindows.OpenMainWindow(services);
        window.Button("Races").Command!.Execute(null);
        TestWindows.Settle();
        var page = (RacesViewModel)((ShellViewModel)window.DataContext!).Navigation.CurrentPage!;
        page.SelectedRace = page.RaceEntries[1];
        TestWindows.Settle();
        window.Button("+ New Trait").Command!.Execute(null);
        TestWindows.Settle();
        var editor = (RaceTraitEditorViewModel)((ShellViewModel)window.DataContext!).Navigation.CurrentPage!;

        foreach (string name in SavedNames)
        {
            editor.TraitName = name;
            editor.Effect.Text = "You notice things.";
            TestWindows.Settle();
            window.Button("Save").Command!.Execute(null);
            TestWindows.Settle();
            Assert.Equal("Elf", editor.SelectedRace.Name);
            Assert.False(editor.IsDirty);
        }

        Assert.Equal(page.RaceEntries[1].Id, races.GetTraits().Single(trait => trait.Name == "Keen Senses").RaceId);
        window.Close();
    });

    private static void Press(MainWindow window, PhysicalKey key, RawInputModifiers more = RawInputModifiers.None)
    {
        RawInputModifiers command = OperatingSystem.IsMacOS() ? RawInputModifiers.Meta : RawInputModifiers.Control;
        window.KeyPressQwerty(key, command | more);
        window.KeyReleaseQwerty(key, command | more);
        TestWindows.Settle();
    }

    private static InMemoryRaceRepository Races()
    {
        var races = new InMemoryRaceRepository();
        var elf = new Race { Name = "Elf" };
        races.SaveRace(elf);
        races.SaveTrait(new RaceTrait { RaceId = elf.Id, Name = "Frail", Cost = -2, Description = "Weaker." });
        return races;
    }
}
