using DMTools.Domain.Feats;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Editing;
using DMTools.Presentation.Feats;
using static DMTools.Presentation.Tests.Feats.FeatsHarness;

namespace DMTools.Presentation.Tests.Feats;

public sealed class FeatEditorViewModelTests
{
    [Fact]
    public async Task A_new_feat_is_homebrew_unchanged_until_typed_and_needs_a_name()
    {
        using var feats = new FeatsHarness();
        await feats.List.NewFeatCommand.ExecuteAsync(null);
        FeatEditorViewModel editor = feats.Editor;

        Assert.Equal(("New Feat", "Homebrew"), (editor.Title, editor.Source));
        Assert.False(editor.IsDirty);

        editor.Description.Text = "You brew potions.";

        Assert.True(editor.IsDirty);
        Assert.Equal([FeatEditorViewModel.NoName], editor.Checks.Blocking);
        Assert.False(editor.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task Saving_tidies_the_changed_fields_and_the_list_selects_the_feat()
    {
        using var feats = new FeatsHarness();
        await feats.List.NewFeatCommand.ExecuteAsync(null);
        FeatEditorViewModel editor = feats.Editor;

        editor.FeatName = "  Potion   Brewer ";
        editor.Prerequisite = "Prerequisite: Level 4.";
        editor.AbilityIncrease = "+ 1 Wisdom";
        editor.Description.Text = "- You brew potions .\n\n\n- You know herbs.";
        editor.Source = "";
        feats.Dialogs.Confirmations.Enqueue(true);
        await editor.SaveCommand.ExecuteAsync(null);

        Feat saved = Assert.Single(feats.Feats.GetAll());
        Assert.Equal(("Potion Brewer", "Homebrew", "Level 4", "+1 Wisdom"), (saved.Name, saved.Source, saved.Prerequisite, saved.AbilityIncrease));
        Assert.Equal("• You brew potions.\n\n• You know herbs.", saved.Description);
        Assert.False(editor.IsNew || editor.IsDirty);
        Assert.Equal(["Potion Brewer saved."], feats.Notices.Shown);
    }

    [Fact]
    public async Task An_untouched_imported_text_is_saved_as_it_was()
    {
        // Migrations keep what the user changed: a tidied text would look changed and stop later corrections.
        Feat imported = Feat("Grappler", prerequisite: "Strength 13 or higher", description: "You have  advantage .");
        using var feats = new FeatsHarness(imported);
        await feats.List.EditCommand.ExecuteAsync(null);
        FeatEditorViewModel editor = feats.Editor;

        Assert.False(editor.IsDirty);
        editor.FeatName = "Grappler ";
        Assert.True(editor.IsDirty);
        await editor.SaveCommand.ExecuteAsync(null);

        Feat saved = feats.Feats.Find(imported.Id)!;
        Assert.Equal(("Grappler", "You have  advantage ."), (saved.Name, saved.Description));
    }

    [Fact]
    public async Task What_may_not_print_as_meant_is_asked_about_and_No_keeps_the_editor_unsaved()
    {
        using var feats = new FeatsHarness();
        await feats.List.NewFeatCommand.ExecuteAsync(null);
        FeatEditorViewModel editor = feats.Editor;
        editor.FeatName = "Runner";
        editor.Description.Text = "Your speed increases by 10 ft.";

        Assert.Contains(editor.Checks.Asked, problem => problem.Contains("30 feet", StringComparison.Ordinal));
        Assert.False(editor.Checks.IsReadyToPrint);
        feats.Dialogs.Confirmations.Enqueue(false);
        await editor.SaveCommand.ExecuteAsync(null);

        Assert.Empty(feats.Feats.GetAll());
        Assert.True(editor.IsDirty);
        Assert.Contains(feats.Dialogs.Asked, question => question.Contains("may not print the way you mean", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Leaving_with_Save_also_asks_about_printing_and_a_No_stays()
    {
        using var feats = new FeatsHarness();
        await feats.List.NewFeatCommand.ExecuteAsync(null);
        feats.Editor.FeatName = "Runner";
        feats.Editor.Description.Text = "Your speed increases by 10 ft.";
        feats.Dialogs.UnsavedChangesAnswers.Enqueue(UnsavedChangesAnswer.Save);
        feats.Dialogs.Confirmations.Enqueue(false);

        Assert.False(await feats.Navigation.GoBackAsync());
        Assert.Empty(feats.Feats.GetAll());
    }

    [Fact]
    public async Task A_homebrew_copy_is_a_new_homebrew_feat_and_leaves_the_original()
    {
        Feat alert = Feat("Alert", description: "Always on the lookout.");
        using var feats = new FeatsHarness(alert);
        await feats.List.CopyAsHomebrewCommand.ExecuteAsync(null);
        FeatEditorViewModel editor = feats.Editor;

        Assert.Equal("New Homebrew Feat (from Alert)", editor.Title);
        Assert.Equal(("Alert", "Homebrew"), (editor.FeatName, editor.Source));
        Assert.True(editor.IsDirty);
        feats.Dialogs.Confirmations.Enqueue(true);
        await editor.SaveCommand.ExecuteAsync(null);

        Assert.Equal(2, feats.Feats.GetAll().Count);
        Assert.Equal("PHB", feats.Feats.Find(alert.Id)!.Source);
    }

    [Fact]
    public async Task The_ability_score_increase_says_how_it_prints()
    {
        using var feats = new FeatsHarness(Feat("Athlete"));
        await feats.List.EditCommand.ExecuteAsync(null);

        Assert.Equal(FeatEditorViewModel.IncreaseExamples, feats.Editor.AbilityHint);
        feats.Editor.AbilityIncrease = "+1 Strength";

        Assert.Equal("Prints as: Increase your Strength score by 1, to a maximum of 20.", feats.Editor.AbilityHint);
    }

    [Fact]
    public async Task The_preview_is_drawn_at_once_then_again_when_typing_pauses()
    {
        using var feats = new FeatsHarness(Feat("Alert"));
        await feats.List.EditCommand.ExecuteAsync(null);
        FeatEditorViewModel editor = feats.Editor;
        Assert.Contains("<h3>Alert</h3>", editor.Preview.Html, StringComparison.Ordinal);

        editor.FeatName = "Vigilant";
        Assert.DoesNotContain("Vigilant", editor.Preview.Html, StringComparison.Ordinal);
        feats.Time.Advance(LivePreview.Pause);

        Assert.Contains("<h3>Vigilant</h3>", editor.Preview.Html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_formatting_buttons_work_on_the_selection()
    {
        using var feats = new FeatsHarness(Feat("Alert", description: "First\nSecond"));
        await feats.List.EditCommand.ExecuteAsync(null);
        FeatEditorViewModel editor = feats.Editor;
        editor.Description.SelectionStart = 0;
        editor.Description.SelectionEnd = 12;

        editor.Description.ToggleBulletsCommand.Execute(null);
        Assert.Equal("• First\n• Second", editor.Description.Text);

        editor.Description.AddNoteCommand.Execute(null);
        Assert.Equal("• First\n• Second\n\nNote: ", editor.Description.Text);
        Assert.Equal(editor.Description.Text.Length, editor.Description.SelectionStart);
    }
}
