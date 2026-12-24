using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using DMTools.App.Controls;
using DMTools.App.Views;
using DMTools.Domain.HouseRules;
using DMTools.Presentation.Configuration;
using DMTools.Presentation.HouseRules;
using DMTools.Presentation.Shell;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Tests;

public sealed class ConfigurationAndHouseRulesViewTests(HeadlessSession session)
{
    [Fact]
    public Task Configuration_shows_the_system_check_and_the_lists() => session.RunAsync(() =>
    {
        using ServiceProvider services = TestWindows.Services();
        MainWindow window = TestWindows.OpenMainWindow(services);

        window.Button("Configuration").Command!.Execute(null);
        TestWindows.Settle();

        Assert.IsType<ConfigurationViewModel>(((ShellViewModel)window.DataContext!).Navigation.CurrentPage);
        Assert.Contains(window.GetVisualDescendants().OfType<SelectableTextBlock>(), text => text.Text == "WebView2 159.0");
        Assert.Contains(window.Buttons(), button => Equals(button.Content, "Copy report"));
        window.Close();
    });

    [Fact]
    public Task A_house_rule_is_shown_with_its_table_and_long_cells_wrap() => session.RunAsync(() =>
    {
        var rules = new InMemoryHouseRuleRepository();
        string longCell = string.Join(" ", Enumerable.Repeat("A very long explanation of the bonus", 8));
        rules.Save(new HouseRule { Title = "Speed", Content = "## Strength\nScore | Bonus\n16 | " + longCell });
        using ServiceProvider services = TestWindows.Services(rules: rules);
        MainWindow window = TestWindows.OpenMainWindow(services);

        window.Button("House Rules").Command!.Execute(null);
        TestWindows.Settle();

        Assert.IsType<HouseRulesViewModel>(((ShellViewModel)window.DataContext!).Navigation.CurrentPage);
        RuleTableView table = window.GetVisualDescendants().OfType<RuleTableView>().Single();
        SelectableTextBlock cell = table.GetVisualDescendants().OfType<SelectableTextBlock>().Single(text => text.Text == longCell);
        Assert.True(cell.Bounds.Width <= 300, $"The cell is {cell.Bounds.Width} wide.");
        Assert.True(cell.Bounds.Height > 40, "The long cell wraps on several lines.");
        window.Close();
    });

    [Fact]
    public Task Enter_and_Delete_on_an_empty_rule_list_do_nothing() => session.RunAsync(() =>
    {
        using ServiceProvider services = TestWindows.Services();
        MainWindow window = TestWindows.OpenMainWindow(services);
        window.Button("House Rules").Command!.Execute(null);
        TestWindows.Settle();
        ListBox list = window.GetVisualDescendants().OfType<ListBox>().Single();

        foreach (Key key in new[] { Key.Enter, Key.Delete })
        {
            list.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key });
            TestWindows.Settle();
        }

        Assert.IsType<HouseRulesViewModel>(((ShellViewModel)window.DataContext!).Navigation.CurrentPage);
        Assert.Empty(window.OwnedWindows);
        window.Close();
    });
}
