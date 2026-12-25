using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using DMTools.App.Controls;
using DMTools.App.Views;
using DMTools.Domain.Classes;
using DMTools.Presentation.Classes;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Shell;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Tests;

public sealed class ClassViewTests(HeadlessSession session)
{
    [Fact]
    public Task The_classes_page_shows_the_class_with_its_table() => session.RunAsync(() =>
    {
        using ServiceProvider services = TestWindows.Services(classes: Classes());
        MainWindow window = TestWindows.OpenMainWindow(services);

        window.Button("Classes").Command!.Execute(null);
        TestWindows.Settle();

        Assert.IsType<ClassesViewModel>(Page(window));
        ClassTableGrid table = window.GetVisualDescendants().OfType<ClassTableGrid>().Single();
        Assert.Contains(table.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Rages");
        Assert.Contains(window.GetVisualDescendants().OfType<BookTextView>(), view => view.Children.Count > 0);
        window.Close();
    });

    [Fact]
    public Task A_value_typed_in_the_editor_table_changes_the_class_and_the_arrows_move_in_its_column() => session.RunAsync(() =>
    {
        using ServiceProvider services = TestWindows.Services(classes: Classes());
        MainWindow window = TestWindows.OpenMainWindow(services);
        window.Button("Classes").Command!.Execute(null);
        TestWindows.Settle();
        window.Button("Edit").Command!.Execute(null);
        TestWindows.Settle();
        var editor = (ClassEditorViewModel)Page(window)!;
        editor.SelectedTab = ClassEditorViewModel.TableTab;
        TestWindows.Settle();

        TextBox[] boxes = [.. window.GetVisualDescendants().OfType<EditableClassTableGrid>().Single().GetVisualDescendants().OfType<TextBox>()];
        Assert.Equal(20, boxes.Length);
        boxes[0].Text = "3";
        TestWindows.Settle();
        Assert.Equal("3", editor.Table.Columns[0].Cells[0].Value);
        Assert.True(editor.IsDirty);

        boxes[0].Focus();
        window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
        TestWindows.Settle();
        Assert.True(boxes[1].IsFocused);
        window.Close();
    });

    [Fact]
    public Task A_class_opened_in_the_view_is_unchanged_and_a_save_keeps_the_case_of_its_fields() => session.RunAsync(() =>
    {
        // Migrations keep what the user changed: the view must not change a field by itself (an editable list would
        // put "wisdom" in the case of its choice).
        var classes = Classes();
        var cleric = new CharacterClass { Name = "Cleric", Source = "phb", HitDie = 8, SpellcastingAbility = "wisdom", CasterProgression = "full" };
        classes.SaveClass(cleric);
        using ServiceProvider services = TestWindows.Services(classes: classes);
        MainWindow window = TestWindows.OpenMainWindow(services);
        window.Button("Classes").Command!.Execute(null);
        TestWindows.Settle();
        var page = (ClassesViewModel)Page(window)!;
        page.SelectedClass = page.ClassList.Single(found => found.Name == "Cleric");
        TestWindows.Settle();

        window.Button("Edit").Command!.Execute(null);
        TestWindows.Settle();
        var editor = (ClassEditorViewModel)Page(window)!;
        Assert.False(editor.IsDirty);

        editor.Skills = "Choose 2 from History, Insight";
        TestWindows.Settle();
        window.Button("Save").Command!.Execute(null);
        TestWindows.Settle();

        CharacterClass saved = classes.GetClasses().Single(found => found.Id == cleric.Id);
        Assert.Equal(("wisdom", "full", "phb"), (saved.SpellcastingAbility, saved.CasterProgression, saved.Source));
        Assert.False(editor.IsDirty);
        window.Close();
    });

    private static PageViewModel? Page(MainWindow window) => ((ShellViewModel)window.DataContext!).Navigation.CurrentPage;

    private static InMemoryCharacterClassRepository Classes()
    {
        var classes = new InMemoryCharacterClassRepository();
        classes.SaveClass(new CharacterClass
        {
            Name = "Barbarian",
            Source = "PHB",
            HitDie = 12,
            Description = "A *fierce* warrior.",
            Columns = [new ClassTableColumn { Name = "Rages", Values = ["2", "2", "3"] }],
            Features = [new ClassFeature { Level = 1, Name = "Rage", Description = "You rage." }],
        });
        return classes;
    }
}
