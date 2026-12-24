using DMTools.Core.HouseRules;
using DMTools.Presentation.HouseRules;

namespace DMTools.Presentation.Tests.HouseRules;

public sealed class HouseRulesViewModelTests : IDisposable
{
    private readonly HouseRulesHarness _harness = new("Characteristics", "Conditions", "Healing");

    [Fact]
    public void The_rules_are_listed_in_order_and_the_first_is_shown()
    {
        HouseRulesViewModel list = _harness.List;

        Assert.Equal(["Characteristics", "Conditions", "Healing"], list.Rules.Select(rule => rule.Title));
        Assert.Equal("Characteristics", list.SelectedRule!.Title);
        Assert.Equal(new RuleParagraph("Characteristics text"), Assert.Single(list.SelectedBlocks));
    }

    [Fact]
    public void The_search_looks_in_titles_and_texts_as_you_type()
    {
        _harness.List.SearchText = "HEAL";

        Assert.Equal(["Healing"], _harness.List.Rules.Select(rule => rule.Title));
    }

    [Fact]
    public void A_rule_moves_down_and_the_order_is_saved()
    {
        HouseRulesViewModel list = _harness.List;
        Assert.False(list.MoveUpCommand.CanExecute(null));

        list.MoveDownCommand.Execute(null);

        Assert.Equal(["Conditions", "Characteristics", "Healing"], _harness.Rules.GetAll().Select(rule => rule.Title));
        Assert.Equal("Characteristics", list.SelectedRule!.Title);
    }

    [Fact]
    public void Rules_do_not_move_while_searching_a_hidden_rule_would_swap_places()
    {
        HouseRulesViewModel list = _harness.List;
        list.SearchText = "ing";
        list.SelectedRule = list.Rules.Single(rule => rule.Title == "Healing");

        Assert.False(list.MoveUpCommand.CanExecute(null));
        Assert.False(list.MoveDownCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_new_rule_is_saved_last_and_selected_back_in_the_list()
    {
        await _harness.List.NewRuleCommand.ExecuteAsync(null);
        _harness.Editor.RuleTitle = "Resting";
        _harness.Editor.SaveCommand.Execute(null);

        await _harness.Navigation.GoBackAsync();

        Assert.Equal("Resting", _harness.Rules.GetAll()[^1].Title);
        Assert.Equal("Resting", _harness.List.SelectedRule!.Title);
    }

    [Fact]
    public async Task A_saved_rule_hidden_by_the_search_clears_the_search()
    {
        HouseRulesViewModel list = _harness.List;
        list.SearchText = "Heal";
        await list.EditCommand.ExecuteAsync(null);
        _harness.Editor.RuleTitle = "Rests";
        _harness.Editor.Content = "Short and long rests.";
        _harness.Editor.SaveCommand.Execute(null);

        await _harness.Navigation.GoBackAsync();

        Assert.Equal("", list.SearchText);
        Assert.Equal("Rests", list.SelectedRule!.Title);
    }

    [Fact]
    public async Task Deleting_asks_first()
    {
        _harness.Dialogs.Confirmations.Enqueue(true);

        await _harness.List.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(["Conditions", "Healing"], _harness.Rules.GetAll().Select(rule => rule.Title));
    }

    [Fact]
    public async Task The_text_is_copied()
    {
        await _harness.List.CopyTextCommand.ExecuteAsync(null);

        Assert.Equal(["Characteristics text"], _harness.Outside.Copied);
    }

    public void Dispose() => _harness.Dispose();
}
