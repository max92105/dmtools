using Avalonia.Controls;
using Avalonia.VisualTree;
using DMTools.App.Controls;
using DMTools.App.Dialogs;
using DMTools.App.Views;
using DMTools.Domain.Feats;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Feats;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Shell;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Tests;

public sealed class FeatViewTests(HeadlessSession session)
{
    private static readonly string[] FormattingButtons = ["• Bullet", "Options", "Table", "Note"];

    [Fact]
    public Task The_feats_page_lists_the_feats_and_shows_the_selected_one() => session.RunAsync(() =>
    {
        var feats = new InMemoryFeatRepository();
        feats.Save(new Feat { Name = "Alert", Source = "PHB", Description = "Always on the lookout for danger." });
        feats.Save(new Feat { Name = "Grappler", Source = "PHB", Prerequisite = "Strength 13 or higher", Description = "Advantage." });
        using ServiceProvider services = TestWindows.Services(feats: feats);
        MainWindow window = TestWindows.OpenMainWindow(services);

        window.Button("Feats").Command!.Execute(null);
        TestWindows.Settle();

        Assert.IsType<FeatListViewModel>(Page(window));
        Assert.Equal(2, window.GetVisualDescendants().OfType<ListBoxItem>().Count());
        Assert.Contains(window.GetVisualDescendants().OfType<SelectableTextBlock>(), text => text.Text == "Always on the lookout for danger.");
        Assert.Equal(4, window.GetVisualDescendants().OfType<SourceFilterView>().Single().GetVisualDescendants().OfType<CheckBox>().Count());
        window.Close();
    });

    [Fact]
    public Task The_editor_opens_with_its_preview_and_its_formatting_buttons() => session.RunAsync(() =>
    {
        var feats = new InMemoryFeatRepository();
        feats.Save(new Feat { Name = "Alert", Source = "PHB", Description = "Always on the lookout." });
        using ServiceProvider services = TestWindows.Services(feats: feats);
        MainWindow window = TestWindows.OpenMainWindow(services);
        window.Button("Feats").Command!.Execute(null);
        TestWindows.Settle();

        window.Button("Edit").Command!.Execute(null);
        TestWindows.Settle();

        var editor = Assert.IsType<FeatEditorViewModel>(Page(window));
        Assert.Single(window.GetVisualDescendants().OfType<HtmlPreview>());
        Assert.Contains("<h3>Alert</h3>", editor.Preview.Html, StringComparison.Ordinal);
        Assert.All(FormattingButtons, text => Assert.False(window.Button(text).Focusable));
        window.Close();
    });

    [Fact]
    public void Every_form_has_a_view()
    {
        Type[] forms = [.. typeof(IDialogForm).Assembly.GetTypes().Where(type => type.IsAssignableTo(typeof(IDialogForm)) && !type.IsInterface)];

        Assert.NotEmpty(forms);
        Assert.Empty(forms.Except(FormDialogWindow.FormTypes));
    }

    private static PageViewModel? Page(MainWindow window) => ((ShellViewModel)window.DataContext!).Navigation.CurrentPage;
}
