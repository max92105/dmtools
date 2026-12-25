using DMTools.Domain.Classes;
using DMTools.Presentation.Classes;
using DMTools.Presentation.Dialogs;
using DMTools.TestKit.Fakes;

namespace DMTools.Presentation.Tests.Classes;

public sealed class ClassEditorTests
{
    [Fact]
    public async Task A_new_class_is_homebrew_with_a_d8_and_needs_a_name()
    {
        using var classes = new ClassesHarness();
        await classes.Page.NewClassCommand.ExecuteAsync(null);
        ClassEditorViewModel editor = classes.Editor;

        Assert.Equal(("New Class", "Homebrew", "d8", false), (editor.Title, editor.Source, editor.HitDie, editor.IsDirty));
        editor.SavingThrows = "Wisdom, Charisma";
        Assert.Equal([ClassEditorViewModel.NoClassName], editor.Checks.Blocking);

        editor.EntryName = "  Shaman ";
        editor.HitDie = "D10";
        await editor.SaveCommand.ExecuteAsync(null);

        CharacterClass saved = classes.Repository.GetClasses().Single(found => found.Name == "Shaman");
        Assert.Equal((10, "Homebrew", "Wisdom, Charisma"), (saved.HitDie, saved.Source, saved.SavingThrows));
    }

    [Fact]
    public async Task An_untouched_table_and_features_are_saved_as_they_were()
    {
        using var classes = new ClassesHarness();
        await classes.Page.EditCommand.ExecuteAsync(null);
        ClassEditorViewModel editor = classes.Editor;
        Assert.False(editor.IsDirty);

        editor.EntryName = "Berserk Warrior";
        await editor.SaveCommand.ExecuteAsync(null);

        CharacterClass saved = classes.Repository.GetClasses().Single(found => found.Id == ClassesHarness.Barbarian.Id);
        Assert.Equal(["2", "2", "3"], saved.Columns.Single().Values);
        Assert.Equal(["Rage", "Primal Path", "Reckless Attack"], saved.Features.Select(feature => feature.Name));
    }

    [Fact]
    public async Task A_new_column_goes_before_the_spell_slots_and_the_slots_stay_last_in_order()
    {
        using var classes = new ClassesHarness();
        await classes.Page.EditCommand.ExecuteAsync(null);
        ClassTableEditor table = classes.Editor.Table;

        table.ColumnName = "";
        await table.AddColumnCommand.ExecuteAsync(null);
        Assert.Contains("Type the column name first.", classes.Dialogs.Asked);

        table.AddSpellSlotsCommand.Execute(null);
        table.ColumnName = "Rage Damage";
        await table.AddColumnCommand.ExecuteAsync(null);

        Assert.Equal(["Rages", "Rage Damage", "1st", "2nd", "3rd", "4th", "5th", "6th", "7th", "8th", "9th"], table.Columns.Select(column => column.Name));
        Assert.All(table.Columns[1].Cells, cell => Assert.Equal(TableColumn.NoValue, cell.Value));
        Assert.True(classes.Editor.IsDirty);
    }

    [Fact]
    public async Task The_missing_spell_slots_are_added_around_those_there_in_level_order()
    {
        using var classes = new ClassesHarness();
        await classes.Page.EditCommand.ExecuteAsync(null);
        ClassTableEditor table = classes.Editor.Table;
        table.AddSpellSlotsCommand.Execute(null);
        table.SelectedColumn = table.Columns.Single(column => column.Name == "5th");
        classes.Dialogs.Confirmations.Enqueue(true);
        await table.RemoveColumnCommand.ExecuteAsync(null);

        table.AddSpellSlotsCommand.Execute(null);

        Assert.Equal(["Rages", "1st", "2nd", "3rd", "4th", "5th", "6th", "7th", "8th", "9th"], table.Columns.Select(column => column.Name));
    }

    [Fact]
    public async Task Renaming_and_removing_a_column_work_on_the_one_selected_and_removing_asks()
    {
        using var classes = new ClassesHarness();
        await classes.Page.EditCommand.ExecuteAsync(null);
        ClassTableEditor table = classes.Editor.Table;
        table.SelectedColumn = table.Columns[0];
        Assert.Equal("Rages", table.ColumnName);

        table.ColumnName = "Rage Uses";
        await table.RenameColumnCommand.ExecuteAsync(null);
        Assert.Equal("Rage Uses", table.Columns[0].Name);

        classes.Dialogs.Confirmations.Enqueue(false);
        await table.RemoveColumnCommand.ExecuteAsync(null);
        Assert.Single(table.Columns);
    }

    [Fact]
    public async Task A_value_typed_in_the_table_is_saved_trimmed_with_twenty_levels()
    {
        using var classes = new ClassesHarness();
        await classes.Page.EditCommand.ExecuteAsync(null);

        classes.Editor.Table.Columns[0].Cells[3].Value = " 3 ";
        await classes.Editor.SaveCommand.ExecuteAsync(null);

        IReadOnlyList<string> values = classes.Repository.GetClasses().Single(found => found.Id == ClassesHarness.Barbarian.Id).Columns[0].Values;
        Assert.Equal(20, values.Count);
        Assert.Equal(("3", ""), (values[3], values[19]));
    }

    [Fact]
    public async Task Features_stay_in_level_order_and_a_new_one_comes_at_the_selected_level()
    {
        using var classes = new ClassesHarness();
        await classes.Page.EditCommand.ExecuteAsync(null);
        ClassEditorViewModel editor = classes.Editor;
        Assert.Equal(["Rage", "Reckless Attack", "Primal Path"], editor.Features.Select(row => row.Name));

        editor.SelectedFeature = editor.Features[1];
        editor.AddFeatureCommand.Execute(null);
        Assert.Equal((2, ClassEditorViewModel.NewFeatureName), (editor.SelectedFeature!.Level, editor.Features[2].Name));

        // Typed, a level moves its feature only once the level box is left (the view sorts then).
        editor.Features[0].Level = 25;
        Assert.Equal(("Rage", 20), (editor.Features[0].Name, editor.Features[0].Level));
        editor.SortFeaturesCommand.Execute(null);
        Assert.Equal("Rage", editor.Features[^1].Name);
    }

    [Theory]
    [InlineData("10", 10)]
    [InlineData("d 12", 12)]
    [InlineData("abc", 0)]
    public async Task The_hit_die_is_the_number_typed(string typed, int hitDie)
    {
        using var classes = new ClassesHarness();
        await classes.Page.EditCommand.ExecuteAsync(null);

        classes.Editor.HitDie = typed;
        await classes.Editor.SaveCommand.ExecuteAsync(null);

        Assert.Equal(hitDie, classes.Repository.GetClasses().Single(found => found.Id == ClassesHarness.Barbarian.Id).HitDie);
    }

    [Fact]
    public async Task Clearing_the_short_name_of_a_subclass_makes_it_its_name()
    {
        using var classes = new ClassesHarness();
        classes.ShowSubclass("Path of the Zealot");
        await classes.Page.EditCommand.ExecuteAsync(null);

        classes.Editor.ShortName = "Zealot";
        await classes.Editor.SaveCommand.ExecuteAsync(null);
        classes.Editor.ShortName = " ";
        await classes.Editor.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Path of the Zealot", classes.Repository.GetSubclasses().Single(found => found.Id == ClassesHarness.Zealot.Id).ShortName);
    }

    [Fact]
    public async Task A_homebrew_copy_of_a_subclass_is_a_new_homebrew_subclass_of_the_same_class()
    {
        using var classes = new ClassesHarness();
        classes.ShowSubclass("Path of the Zealot");

        await classes.Page.CopyAsHomebrewCommand.ExecuteAsync(null);
        Assert.Equal("New Homebrew Subclass (from Path of the Zealot)", classes.Editor.Title);
        await classes.Editor.SaveCommand.ExecuteAsync(null);

        List<Subclass> zealots = [.. classes.Repository.GetSubclasses().Where(found => found.Name == "Path of the Zealot")];
        Assert.Equal(2, zealots.Count);
        Assert.Equal(["Homebrew", "XGE"], zealots.Select(found => found.Source).Order());
        Assert.All(zealots, found => Assert.Equal(ClassesHarness.Barbarian.Id, found.ClassId));
    }

    [Fact]
    public async Task The_equipment_and_multiclassing_texts_have_wording_hints()
    {
        using var classes = new ClassesHarness();
        await classes.Page.EditCommand.ExecuteAsync(null);

        classes.Editor.Multiclassing.Text = "Requirements: Str 13";

        Assert.Contains(classes.Editor.Checks.Shown, hint => hint.Contains("ability names in full", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_feature_without_a_name_is_saved_as_Feature_and_deleting_selects_the_next()
    {
        using var classes = new ClassesHarness();
        await classes.Page.EditCommand.ExecuteAsync(null);
        ClassEditorViewModel editor = classes.Editor;

        editor.SelectedFeature = editor.Features[0];
        editor.DeleteFeatureCommand.Execute(null);
        Assert.Equal("Reckless Attack", editor.SelectedFeature?.Name);
        editor.SelectedFeature!.Name = "  ";
        await editor.SaveCommand.ExecuteAsync(null);

        Assert.Equal([FeatureRow.DefaultName, "Primal Path"],
            classes.Repository.GetClasses().Single(found => found.Id == ClassesHarness.Barbarian.Id).Features.Select(feature => feature.Name));
    }

    [Fact]
    public async Task A_homebrew_copy_of_a_class_offers_once_to_copy_its_subclasses_which_keep_their_source()
    {
        using var classes = new ClassesHarness();
        await classes.Page.CopyAsHomebrewCommand.ExecuteAsync(null);
        ClassEditorViewModel editor = classes.Editor;
        Assert.Equal(("New Homebrew Class (from Barbarian)", "Homebrew", true), (editor.Title, editor.Source, editor.IsDirty));

        editor.EntryName = "Berserker";
        classes.Dialogs.Confirmations.Enqueue(true);
        await editor.SaveCommand.ExecuteAsync(null);
        editor.EntryName = "Berserker II";
        await editor.SaveCommand.ExecuteAsync(null);

        CharacterClass copy = classes.Repository.GetClasses().Single(found => found.Name == "Berserker II");
        List<Subclass> copied = [.. classes.Repository.GetSubclasses().Where(subclass => subclass.ClassId == copy.Id)];
        Assert.Equal(["PHB", "UA2017", "XGE"], copied.Select(subclass => subclass.Source).Order());
        Assert.Single(classes.Dialogs.Asked, question => question.Contains("Also copy the 3 subclasses of Barbarian", StringComparison.Ordinal));
        Assert.Equal(7, classes.Repository.GetSubclasses().Count);
    }

    [Fact]
    public async Task A_subclass_belongs_to_the_class_shown_and_its_empty_short_name_is_its_name()
    {
        using var classes = new ClassesHarness();
        await classes.Page.NewSubclassCommand.ExecuteAsync(null);
        ClassEditorViewModel editor = classes.Editor;
        Assert.Equal(("New Subclass", "Barbarian (PHB)", "EXTRA TABLE COLUMNS"), (editor.Title, editor.SelectedClass?.Label, editor.TableTabTitle));

        editor.EntryName = "Path of the Beast";
        await editor.SaveCommand.ExecuteAsync(null);

        Subclass saved = classes.Repository.GetSubclasses().Single(found => found.Name == "Path of the Beast");
        Assert.Equal((ClassesHarness.Barbarian.Id, "Path of the Beast", "Homebrew"), (saved.ClassId, saved.ShortName, saved.Source));
    }

    [Fact]
    public async Task The_preview_follows_the_open_tab()
    {
        using var classes = new ClassesHarness();
        await classes.Page.EditCommand.ExecuteAsync(null);
        ClassEditorViewModel editor = classes.Editor;
        Assert.Contains("Class Features", editor.Preview.Html, StringComparison.Ordinal);

        editor.SelectedTab = ClassEditorViewModel.TableTab;
        classes.Time.Advance(DMTools.Presentation.Editing.LivePreview.Pause);
        Assert.Contains("class-table", editor.Preview.Html, StringComparison.Ordinal);

        editor.SelectedTab = ClassEditorViewModel.FeaturesTab;
        editor.SelectedFeature = editor.Features.Single(row => row.Name == "Reckless Attack");
        classes.Time.Advance(DMTools.Presentation.Editing.LivePreview.Pause);
        Assert.Contains("Reckless Attack", editor.Preview.Html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Leaving_with_changes_asks_and_Save_saves()
    {
        using var classes = new ClassesHarness();
        await classes.Page.EditCommand.ExecuteAsync(null);
        classes.Editor.Skills = "Choose 2 from Athletics, Survival";
        classes.Dialogs.UnsavedChangesAnswers.Enqueue(UnsavedChangesAnswer.Save);

        Assert.True(await classes.Navigation.GoBackAsync());

        Assert.Equal("Choose 2 from Athletics, Survival", classes.Repository.GetClasses().Single(found => found.Id == ClassesHarness.Barbarian.Id).Skills);
    }

    [Fact]
    public async Task A_short_value_list_of_an_old_document_opens_unchanged()
    {
        var repository = new InMemoryCharacterClassRepository();
        var old = new CharacterClass { Name = "Old", Source = "PHB", Columns = [new ClassTableColumn { Name = "Points", Values = ["1", null!] }] };
        repository.SaveClass(old);
        using var classes = new ClassesHarness(repository);

        await classes.Page.EditCommand.ExecuteAsync(null);

        Assert.False(classes.Editor.IsDirty);
        Assert.Equal(20, classes.Editor.Table.Columns[0].Cells.Count);
    }
}
