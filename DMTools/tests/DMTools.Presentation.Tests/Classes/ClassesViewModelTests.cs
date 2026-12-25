using DMTools.Presentation.Books;
using DMTools.Presentation.Classes;
using DMTools.TestKit;

namespace DMTools.Presentation.Tests.Classes;

public sealed class ClassesViewModelTests
{
    [Fact]
    public void The_first_class_is_shown_with_its_rules_and_its_subclasses()
    {
        using var classes = new ClassesHarness();

        Assert.Equal(["Barbarian", "Witch", "Wizard"], classes.Page.ClassList.Select(found => found.Name));
        Assert.Equal(("Barbarian", "PHB · d12 hit die · 3 primal paths"), (classes.Page.DetailsName, classes.Page.DetailsMeta));
        Assert.Equal("PRIMAL PATH  (3)", classes.Page.SubclassesLabel);
        Assert.Contains(new DetailField("Hit Dice", "1d12 per barbarian level"), classes.Page.Details);
        Assert.Contains(new DetailField("Tools", "None"), classes.Page.Details);
        DetailTable table = classes.Page.Details.OfType<DetailTable>().Single();
        Assert.Equal(["Level", "Proficiency Bonus", "Features", "Rages"], table.Headers);
        Assert.Equal(["Rage", "Reckless Attack", "Primal Path"], classes.Page.Details.OfType<DetailFeature>().Select(feature => feature.Name));
    }

    [Fact]
    public void A_subclass_is_shown_and_choosing_the_class_again_shows_the_class()
    {
        using var classes = new ClassesHarness();

        classes.ShowSubclass("Path of the Zealot");
        Assert.Equal(("Path of the Zealot", "XGE · Barbarian primal path"), (classes.Page.DetailsName, classes.Page.DetailsMeta));
        Assert.Contains(classes.Page.Details, block => block is DetailHeading { Text: "Subclass Features" });

        classes.Page.ShowClassCommand.Execute(null);
        Assert.Equal("Barbarian", classes.Page.DetailsName);
    }

    [Fact]
    public void A_class_found_by_one_of_its_subclasses_lists_only_the_matching_ones()
    {
        using var classes = new ClassesHarness();

        classes.Page.SearchText = "zealot";

        Assert.Equal(["Barbarian"], classes.Page.ClassList.Select(found => found.Name));
        Assert.Equal(["Path of the Zealot"], classes.Page.Subclasses.Select(found => found.Name));

        classes.Page.SearchText = "nothing like it";
        Assert.Equal(ClassesViewModel.NoClassMatches, classes.Page.EmptyMessage);
    }

    [Fact]
    public void The_source_boxes_hide_classes_and_subclasses_of_their_kind()
    {
        using var classes = new ClassesHarness();

        classes.Page.SourceFilter.ShowsHomebrew = false;
        classes.Page.SourceFilter.ShowsUnearthedArcana = false;

        Assert.Equal(["Barbarian", "Wizard"], classes.Page.ClassList.Select(found => found.Name));
        Assert.Equal(["Path of the Berserker", "Path of the Zealot"], classes.Page.Subclasses.Select(found => found.Name));
    }

    [Fact]
    public async Task Deleting_a_class_asks_with_its_subclasses_and_deletes_them_too()
    {
        using var classes = new ClassesHarness();
        classes.Dialogs.Confirmations.Enqueue(true);

        await classes.Page.DeleteCommand.ExecuteAsync(null);

        Assert.Contains(classes.Dialogs.Asked, question => question.Contains("Its 3 subclasses will be deleted too.", StringComparison.Ordinal));
        Assert.Equal(["Witch", "Wizard"], classes.Page.ClassList.Select(found => found.Name));
        Assert.Single(classes.Repository.GetSubclasses());
    }

    [Fact]
    public async Task Deleting_or_editing_from_the_classes_list_acts_on_the_class_even_with_a_subclass_shown()
    {
        using var classes = new ClassesHarness();
        classes.ShowSubclass("Path of the Zealot");
        classes.Dialogs.Confirmations.Enqueue(false);

        await classes.Page.DeleteClassCommand.ExecuteAsync(null);
        Assert.Contains(classes.Dialogs.Asked, question => question.StartsWith("Delete the class \"Barbarian\"", StringComparison.Ordinal));

        await classes.Page.EditClassCommand.ExecuteAsync(null);
        Assert.Equal("Barbarian", classes.Editor.EntryName);
    }

    [Fact]
    public void A_spell_slot_header_says_its_group()
    {
        using var classes = new ClassesHarness();
        classes.ShowClass("Wizard");

        DetailTable table = classes.Page.Details.OfType<DetailTable>().Single();

        Assert.Equal(table.Headers.Count, table.Groups.Count);
    }

    [Fact]
    public async Task Deleting_the_subclass_shown_keeps_its_class_shown()
    {
        using var classes = new ClassesHarness();
        classes.ShowSubclass("Path of the Zealot");
        classes.Dialogs.Confirmations.Enqueue(true);

        await classes.Page.DeleteCommand.ExecuteAsync(null);

        Assert.Contains("Delete the subclass \"Path of the Zealot\"?", classes.Dialogs.Asked);
        Assert.Equal(("Barbarian", 2), (classes.Page.DetailsName, classes.Page.Subclasses.Count));
    }

    [Fact]
    public async Task A_class_exports_with_the_subclasses_of_the_source_boxes_in_print_order()
    {
        using var folder = TemporaryFolder.Create();
        using var classes = new ClassesHarness();
        classes.Page.SourceFilter.ShowsUnearthedArcana = false;
        BookExportForm? form = null;
        classes.Dialogs.FormAnswers.Enqueue(shown =>
        {
            form = (BookExportForm)shown;
            return true;
        });
        classes.Files.Paths.Enqueue(folder.Combine("Barbarian.pdf"));

        await classes.Page.ExportPdfCommand.ExecuteAsync(null);

        Assert.Equal(("Barbarian", ClassesViewModel.ClassesFooter), (form!.BookTitle, form.Footer));
        string html = Assert.Single(classes.Renderer.Printed);
        Assert.True(html.IndexOf("Path of the Berserker", StringComparison.Ordinal) < html.IndexOf("Path of the Zealot", StringComparison.Ordinal));
        Assert.DoesNotContain("Storm Herald", html, StringComparison.Ordinal);
        Assert.Equal(["Barbarian and 2 primal paths exported."], classes.Notices.Shown);
    }

    [Fact]
    public async Task Every_class_exports_unless_no_source_box_is_ticked()
    {
        using var folder = TemporaryFolder.Create();
        using var classes = new ClassesHarness();
        classes.Dialogs.FormAnswers.Enqueue(_ => true);
        classes.Files.Paths.Enqueue(folder.Combine("Classes.pdf"));

        await classes.Page.ExportAllPdfCommand.ExecuteAsync(null);
        Assert.Equal(["3 classes and their 4 subclasses exported."], classes.Notices.Shown);

        classes.Page.SourceFilter.ShowsOfficial = classes.Page.SourceFilter.ShowsHomebrew = false;
        await classes.Page.ExportAllPdfCommand.ExecuteAsync(null);
        Assert.Contains("No class matches the source boxes: tick at least one.", classes.Dialogs.Asked);
    }

    [Fact]
    public async Task A_new_subclass_is_shown_on_return_even_when_the_search_would_hide_it()
    {
        using var classes = new ClassesHarness();
        classes.Page.SearchText = "zealot";

        await classes.Page.NewSubclassCommand.ExecuteAsync(null);
        classes.Editor.EntryName = "Path of the Beast";
        await classes.Editor.SaveCommand.ExecuteAsync(null);
        await classes.Navigation.GoBackAsync();

        Assert.Equal("Path of the Beast", classes.Page.SelectedSubclass?.Name);
        Assert.Equal("", classes.Page.SearchText);
    }
}
