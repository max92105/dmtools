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
    private static readonly string[] FormattingButtons = ["• Bullet", "Options", "Table", "Note", "*Italic*"];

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
    public Task A_feat_opened_in_the_view_is_unchanged_and_a_save_keeps_its_source() => session.RunAsync(() =>
    {
        // Migrations keep what the user changed: the view must not change a field by itself (the source's list of choices).
        var feats = new InMemoryFeatRepository();
        var actor = new Feat { Name = "Actor", Source = "PHB", Description = "Skilled at mimicry." };
        feats.Save(actor);
        feats.Save(new Feat { Name = "Brewer", Source = "Homebrew", Description = "You brew." });
        using ServiceProvider services = TestWindows.Services(feats: feats);
        MainWindow window = TestWindows.OpenMainWindow(services);
        window.Button("Feats").Command!.Execute(null);
        TestWindows.Settle();

        window.Button("Edit").Command!.Execute(null);
        TestWindows.Settle();
        var editor = (FeatEditorViewModel)Page(window)!;
        Assert.False(editor.IsDirty);
        Assert.Equal("PHB", editor.Source);

        editor.FeatName = "Actor Revised";
        TestWindows.Settle();
        window.Button("Save").Command!.Execute(null);
        TestWindows.Settle();

        Assert.False(editor.IsDirty);
        Assert.Equal("PHB", editor.Source);
        Assert.Equal(("Actor Revised", "PHB", "Skilled at mimicry."), (feats.Find(actor.Id)!.Name, feats.Find(actor.Id)!.Source, feats.Find(actor.Id)!.Description));
        window.Close();
    });

    [Fact]
    public Task The_bullet_button_works_on_the_lines_selected_in_the_description_box() => session.RunAsync(() =>
    {
        var feats = new InMemoryFeatRepository();
        feats.Save(new Feat { Name = "Alert", Source = "PHB", Description = "Intro:\nfirst\nsecond" });
        using ServiceProvider services = TestWindows.Services(feats: feats);
        MainWindow window = TestWindows.OpenMainWindow(services);
        window.Button("Feats").Command!.Execute(null);
        TestWindows.Settle();
        window.Button("Edit").Command!.Execute(null);
        TestWindows.Settle();
        TextBox description = window.GetVisualDescendants().OfType<FormattedTextBox>().Single().TextBox;

        description.SelectionStart = 8;
        description.SelectionEnd = 15;
        TestWindows.Settle();
        window.Button("• Bullet").Command!.Execute(null);
        TestWindows.Settle();

        Assert.Equal("Intro:\n• first\n• second", description.Text);
        Assert.Equal((7, 23), (description.SelectionStart, description.SelectionEnd));
        window.Close();
    });

    [Fact]
    public void Every_form_has_a_view()
    {
        // A form made for several kinds of parts is listed for each kind (PartLibraryForm<MonsterAction>...).
        Type[] forms =
        [
            .. typeof(IDialogForm).Assembly.GetTypes()
                .Where(type => type.IsAssignableTo(typeof(IDialogForm)) && !type.IsInterface && !type.IsAbstract && !type.IsGenericTypeDefinition),
        ];

        Assert.NotEmpty(forms);
        Assert.Empty(forms.Except(FormDialogWindow.FormTypes));
    }

    private static PageViewModel? Page(MainWindow window) => ((ShellViewModel)window.DataContext!).Navigation.CurrentPage;
}
