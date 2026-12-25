using Avalonia.Controls;
using DMTools.App.Views;
using DMTools.Presentation.MainMenu;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Shell;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Tests;

public sealed class MainWindowTests(HeadlessSession session)
{
    [Fact]
    public Task The_app_starts_on_the_main_menu() => session.RunAsync(() =>
    {
        using ServiceProvider services = TestWindows.Services();
        MainWindow window = TestWindows.OpenMainWindow(services);

        Assert.IsType<MainMenuViewModel>(((ShellViewModel)window.DataContext!).Navigation.CurrentPage);
        Assert.Equal(10, window.Buttons().Count(button => button.Classes.Contains("menu")));
        window.Close();
    });

    [Fact]
    public Task Every_screen_of_the_menu_can_be_opened() => session.RunAsync(() =>
    {
        using ServiceProvider services = TestWindows.Services();
        MainWindow window = TestWindows.OpenMainWindow(services);

        Button[] enabled = [.. window.Buttons().Where(button => button.Classes.Contains("menu") && button.IsEffectivelyEnabled)];

        Assert.Equal(["Monster Manager", "Initiative Manager", "PC Manager", "Encounter Builder", "Loot Generator", "Races", "Classes", "Feats", "House Rules", "Configuration"], enabled.Select(button => (string)button.Content!));
        window.Close();
    });

    [Fact]
    public Task The_Monster_Manager_button_opens_the_monster_list() => session.RunAsync(() =>
    {
        using ServiceProvider services = TestWindows.Services();
        MainWindow window = TestWindows.OpenMainWindow(services);

        window.Button("Monster Manager").Command!.Execute(null);
        TestWindows.Settle();

        Assert.IsType<MonsterListViewModel>(((ShellViewModel)window.DataContext!).Navigation.CurrentPage);
        Assert.True(window.Button("← Back").IsVisible);
        window.Close();
    });
}
