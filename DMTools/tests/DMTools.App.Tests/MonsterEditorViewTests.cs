using Avalonia.Controls;
using Avalonia.VisualTree;
using DMTools.App.Views;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Monsters.Editor;
using DMTools.Presentation.Shell;
using DMTools.TestKit.Fakes;

namespace DMTools.App.Tests;

public sealed class MonsterEditorViewTests(HeadlessSession session)
{
    [Fact]
    public Task A_monster_is_opened_from_the_list_edited_and_saved() => session.RunAsync(async () =>
    {
        var monsters = new InMemoryMonsterRepository();
        var goblin = new MonsterStatBlock(new Monster { Name = "Goblin" }) { ArmorClasses = [new ArmorClassEntry { Value = 15 }] };
        goblin.ArmorClasses[0].MonsterId = goblin.Monster.Id;
        monsters.Save(goblin);
        MainWindow window = TestWindows.OpenMainWindow(TestWindows.Services(monsters));
        var shell = (ShellViewModel)window.DataContext!;
        await shell.Navigation.NavigateToAsync<MonsterListViewModel>();
        TestWindows.Settle();

        window.Button("Edit").Command!.Execute(window.Button("Edit").CommandParameter);
        TestWindows.Settle();
        TextBox name = window.GetVisualDescendants().OfType<TextBox>().First(box => box.Text == "Goblin");
        name.Text = "Goblin Archer";
        TestWindows.Settle();
        window.Button("Save").Command!.Execute(null);
        TestWindows.Settle();

        Assert.Equal("Goblin Archer", monsters.FindStatBlock(goblin.Monster.Id)!.Monster.Name);
        Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Goblin Archer saved.");
        window.Close();
    });

    [Fact]
    public Task Closing_the_window_with_unsaved_changes_asks_first() => session.RunAsync(async () =>
    {
        MainWindow window = TestWindows.OpenMainWindow(TestWindows.Services());
        var shell = (ShellViewModel)window.DataContext!;
        await shell.Navigation.NavigateToAsync<MonsterEditorViewModel>(editor => editor.StartNew());
        ((MonsterEditorViewModel)shell.Navigation.CurrentPage!).Name = "Cave Toad";
        TestWindows.Settle();

        window.Close();
        TestWindows.Settle();
        Window question = Assert.Single(window.OwnedWindows);
        PressButton(question, "Stay");
        TestWindows.Settle();
        Assert.True(window.IsVisible);

        window.Close();
        TestWindows.Settle();
        PressButton(Assert.Single(window.OwnedWindows), "Discard changes");
        TestWindows.Settle();
        Assert.False(window.IsVisible);
    });

    private static void PressButton(Window window, string text) =>
        window.Button(text).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
}
