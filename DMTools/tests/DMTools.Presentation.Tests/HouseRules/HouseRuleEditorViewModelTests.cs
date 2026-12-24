using DMTools.Core.HouseRules;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.HouseRules;

namespace DMTools.Presentation.Tests.HouseRules;

public sealed class HouseRuleEditorViewModelTests : IDisposable
{
    private readonly HouseRulesHarness _harness = new("Characteristics");

    [Fact]
    public async Task The_preview_follows_the_text()
    {
        HouseRuleEditorViewModel editor = await OpenAsync();

        editor.Content = "## Speed\nScore | Bonus\n16 | 5 ft.";

        Assert.Equal(new RuleHeading("Speed"), editor.Blocks[0]);
        Assert.IsType<RuleTable>(editor.Blocks[1]);
    }

    [Fact]
    public async Task An_uneven_table_warns_but_does_not_stop_the_save()
    {
        HouseRuleEditorViewModel editor = await OpenAsync();

        editor.Content = "Score | Bonus\n16 |";

        Assert.Single(editor.Warnings);
        Assert.True(editor.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_rule_without_a_title_cannot_be_saved()
    {
        HouseRuleEditorViewModel editor = await OpenAsync();

        editor.RuleTitle = " ";

        Assert.Equal([HouseRuleEditorViewModel.NoTitle], editor.Problems);
        Assert.False(editor.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_table_written_after_a_table_stays_a_table_of_its_own()
    {
        HouseRuleEditorViewModel editor = await OpenAsync();
        editor.Content = "a | b\nc | d";

        editor.InsertTableCommand.Execute(null);

        Assert.Equal(2, editor.Blocks.OfType<RuleTable>().Count());
    }

    [Fact]
    public async Task There_is_nothing_to_save_after_opening_or_after_a_save()
    {
        HouseRuleEditorViewModel editor = await OpenAsync();
        Assert.False(editor.SaveCommand.CanExecute(null));

        editor.Content = "Changed.";
        editor.SaveCommand.Execute(null);

        Assert.False(editor.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_new_rule_keeps_its_place_when_saved_again()
    {
        await _harness.List.NewRuleCommand.ExecuteAsync(null);
        HouseRuleEditorViewModel editor = _harness.Editor;
        editor.RuleTitle = "Resting";
        editor.SaveCommand.Execute(null);

        editor.Content = "Short and long rests.";
        editor.SaveCommand.Execute(null);

        Assert.Equal(["Characteristics", "Resting"], _harness.Rules.GetAll().Select(rule => rule.Title));
    }

    [Fact]
    public async Task An_emptied_title_still_names_the_rule()
    {
        HouseRuleEditorViewModel editor = await OpenAsync();

        editor.RuleTitle = "";

        Assert.Equal("House Rule", editor.Title);
    }

    [Fact]
    public async Task Leaving_with_changes_asks_and_staying_keeps_them()
    {
        HouseRuleEditorViewModel editor = await OpenAsync();
        editor.Content = "Changed.";
        _harness.Dialogs.UnsavedChangesAnswers.Enqueue(UnsavedChangesAnswer.Stay);

        Assert.False(await _harness.Navigation.GoBackAsync());
        Assert.Equal("Changed.", editor.Content);
    }

    [Fact]
    public async Task Saving_on_the_way_out_saves()
    {
        HouseRuleEditorViewModel editor = await OpenAsync();
        editor.Content = "Changed.";
        _harness.Dialogs.UnsavedChangesAnswers.Enqueue(UnsavedChangesAnswer.Save);

        Assert.True(await _harness.Navigation.GoBackAsync());
        Assert.Equal("Changed.", _harness.Rules.GetAll()[0].Content);
    }

    private async Task<HouseRuleEditorViewModel> OpenAsync()
    {
        await _harness.List.EditCommand.ExecuteAsync(null);
        return _harness.Editor;
    }

    public void Dispose() => _harness.Dispose();
}
