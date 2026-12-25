using Avalonia.Controls;
using Avalonia.VisualTree;
using DMTools.App.Views;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Monsters.Editor;
using DMTools.Presentation.Shell;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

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
        using ServiceProvider services = TestWindows.Services(monsters);
        MainWindow window = TestWindows.OpenMainWindow(services);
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
        using ServiceProvider services = TestWindows.Services();
        MainWindow window = TestWindows.OpenMainWindow(services);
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

    [Fact]
    public Task Closing_twice_while_the_question_is_open_asks_once() => session.RunAsync(async () =>
    {
        using ServiceProvider services = TestWindows.Services();
        MainWindow window = TestWindows.OpenMainWindow(services);
        var shell = (ShellViewModel)window.DataContext!;
        await shell.Navigation.NavigateToAsync<MonsterEditorViewModel>(editor => editor.StartNew());
        ((MonsterEditorViewModel)shell.Navigation.CurrentPage!).Name = "Cave Toad";
        TestWindows.Settle();

        window.Close();
        TestWindows.Settle();
        window.Close();
        TestWindows.Settle();

        Window question = Assert.Single(window.OwnedWindows);
        PressButton(question, "Discard changes");
        TestWindows.Settle();
        Assert.False(window.IsVisible);
    });

    [Fact]
    public Task A_number_box_left_empty_comes_back_to_0() => session.RunAsync(() =>
    {
        var box = new DMTools.App.Controls.WholeNumberBox { Minimum = 0, Maximum = 100, Value = 12 };
        var next = new TextBox();
        var host = new Window { Content = new StackPanel { Children = { box, next } } };
        host.Show();
        TestWindows.Settle();
        box.Focus();

        box.Value = null;
        next.Focus();
        TestWindows.Settle();

        Assert.Equal(0m, box.Value);
        host.Close();
    });

    [Fact]
    public Task An_action_is_added_from_the_library_dialog() => session.RunAsync(async () =>
    {
        var monsters = new InMemoryMonsterRepository();
        var wolf = new MonsterStatBlock(new Monster { Name = "Wolf" });
        wolf = wolf with { Actions = [new MonsterAction { MonsterId = wolf.Monster.Id, Name = "Bite", Description = "The wolf bites." }] };
        monsters.Save(wolf);
        using ServiceProvider services = TestWindows.Services(monsters);
        MainWindow window = TestWindows.OpenMainWindow(services);
        var shell = (ShellViewModel)window.DataContext!;
        await shell.Navigation.NavigateToAsync<MonsterEditorViewModel>(editor => editor.StartNew());
        var editor = (MonsterEditorViewModel)shell.Navigation.CurrentPage!;
        editor.Name = "Bear";
        TestWindows.Settle();

        Button fromLibrary = window.GetVisualDescendants().OfType<Button>().Last(button => Equals(button.Content, "+ From library"));
        fromLibrary.Command!.Execute(null);
        TestWindows.Settle();
        Window dialog = Assert.Single(window.OwnedWindows);
        ListBox list = dialog.GetVisualDescendants().OfType<ListBox>().Single();
        list.SelectedIndex = 0;
        TestWindows.Settle();
        Assert.Contains(dialog.GetVisualDescendants().OfType<SelectableTextBlock>(), text => text.Text == "Bite. The Bear bites.");
        PressButton(dialog, "Apply");
        TestWindows.Settle();

        Assert.Empty(window.OwnedWindows);
        Assert.Equal("The Bear bites.", Assert.Single(editor.Actions.Rows).Description);
        window.Close();
        TestWindows.Settle();
        PressButton(Assert.Single(window.OwnedWindows), "Discard changes");
        TestWindows.Settle();
    });

    private static void PressButton(Window window, string text) =>
        window.Button(text).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
}
