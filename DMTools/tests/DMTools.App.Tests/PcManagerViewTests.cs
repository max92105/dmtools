using Avalonia.Controls;
using Avalonia.VisualTree;
using DMTools.App.Views;
using DMTools.Presentation.Characters;
using DMTools.Presentation.Shell;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Tests;

public sealed class PcManagerViewTests(HeadlessSession session)
{
    [Fact]
    public Task A_character_is_added_through_the_dialog_and_listed() => session.RunAsync(async () =>
    {
        var characters = new InMemoryPlayerCharacterRepository();
        using ServiceProvider services = TestWindows.Services(characters: characters);
        MainWindow window = TestWindows.OpenMainWindow(services);
        var shell = (ShellViewModel)window.DataContext!;
        await shell.Navigation.NavigateToAsync<PcListViewModel>();
        TestWindows.Settle();

        window.Button("+ New PC").Command!.Execute(null);
        TestWindows.Settle();
        Window dialog = Assert.Single(window.OwnedWindows);
        TextBox name = dialog.GetVisualDescendants().OfType<TextBox>().First(box => box.Name == "NameBox");
        Assert.False(dialog.Button("Save").IsEffectivelyEnabled);
        name.Text = "Aria";
        TestWindows.Settle();
        dialog.Button("Save").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        TestWindows.Settle();

        Assert.Equal("Aria", Assert.Single(characters.GetAll()).Name);
        Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Aria");
        window.Close();
    });
}
