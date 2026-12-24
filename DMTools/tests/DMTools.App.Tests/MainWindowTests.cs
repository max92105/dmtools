using Avalonia.Controls;
using DMTools.App.Views;
using DMTools.Presentation.MainMenu;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Shell;

namespace DMTools.App.Tests;

public sealed class MainWindowTests(HeadlessSession session)
{
    [Fact]
    public Task The_app_starts_on_the_main_menu() => session.RunAsync(() =>
    {
        MainWindow window = TestWindows.OpenMainWindow(TestWindows.Services());

        Assert.IsType<MainMenuViewModel>(((ShellViewModel)window.DataContext!).Navigation.CurrentPage);
        Assert.Equal(10, window.Buttons().Count(button => button.Classes.Contains("menu")));
        window.Close();
    });

    [Fact]
    public Task Only_the_screens_already_ported_can_be_opened() => session.RunAsync(() =>
    {
        MainWindow window = TestWindows.OpenMainWindow(TestWindows.Services());

        Button[] enabled = [.. window.Buttons().Where(button => button.Classes.Contains("menu") && button.IsEffectivelyEnabled)];

        Assert.Equal(["Monster Manager"], enabled.Select(button => (string)button.Content!));
        window.Close();
    });

    [Fact]
    public Task The_Monster_Manager_button_opens_the_monster_list() => session.RunAsync(() =>
    {
        MainWindow window = TestWindows.OpenMainWindow(TestWindows.Services());

        window.Button("Monster Manager").Command!.Execute(null);
        TestWindows.Settle();

        Assert.IsType<MonsterListViewModel>(((ShellViewModel)window.DataContext!).Navigation.CurrentPage);
        Assert.True(window.Button("← Back").IsVisible);
        window.Close();
    });
}
