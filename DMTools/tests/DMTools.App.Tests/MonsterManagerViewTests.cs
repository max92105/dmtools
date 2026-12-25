using Avalonia.Controls;
using Avalonia.VisualTree;
using DMTools.App.Controls;
using DMTools.App.Views;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Shell;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Tests;

public sealed class MonsterManagerViewTests(HeadlessSession session)
{
    [Fact]
    public Task The_manager_shows_the_monsters_with_their_ticks_and_a_stat_block_area() => session.RunAsync(() =>
    {
        var monsters = new InMemoryMonsterRepository();
        monsters.Save(new MonsterStatBlock(new Monster { Name = "Goblin", Size = "Small", Type = "Humanoid", ChallengeRating = 0.25m }));
        using ServiceProvider services = TestWindows.Services(monsters);
        MainWindow window = TestWindows.OpenMainWindow(services);

        window.Button("Monster Manager").Command!.Execute(null);
        TestWindows.Settle();

        var page = Assert.IsType<MonsterListViewModel>(((ShellViewModel)window.DataContext!).Navigation.CurrentPage);
        CheckBox tick = window.GetVisualDescendants().OfType<CheckBox>().Single(box => Equals(Avalonia.Automation.AutomationProperties.GetName(box), "Tick Goblin"));
        tick.IsChecked = true;
        TestWindows.Settle();
        Assert.Equal("1 ticked", page.TickedText);
        Assert.Single(window.GetVisualDescendants().OfType<HtmlPreview>());
        window.Close();
    });
}
