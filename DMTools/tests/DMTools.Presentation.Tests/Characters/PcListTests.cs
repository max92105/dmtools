using DMTools.Presentation.Characters;

namespace DMTools.Presentation.Tests.Characters;

public sealed class PcListTests : IDisposable
{
    private readonly CharactersHarness _harness = new(CharactersHarness.Aria(), CharactersHarness.Brom());

    [Fact]
    public void Every_character_is_listed_by_name()
    {
        Assert.Equal(["Aria", "Brom"], _harness.List.Characters.Select(character => character.Name));
        Assert.Equal("2 player characters", _harness.List.CountText);
    }

    [Theory]
    [InlineData("ri", "", "", "Aria")]
    [InlineData("", "4", "", "Aria")]
    [InlineData("", "", "17", "Brom")]
    public void The_filters_keep_the_characters_within_them(string name, string levelFrom, string acFrom, string expected)
    {
        _harness.List.Filters.Name = name;
        _harness.List.Filters.LevelFrom = levelFrom;
        _harness.List.Filters.AcFrom = acFrom;

        Assert.Equal([expected], _harness.List.Characters.Select(character => character.Name));
        Assert.Equal("1 of 2 player characters", _harness.List.CountText);
    }

    [Fact]
    public void The_other_ranges_filter_too()
    {
        _harness.List.Filters.InitiativeTo = "0";
        Assert.Equal(["Brom"], _harness.List.Characters.Select(character => character.Name));

        _harness.List.Filters.ClearCommand.Execute(null);
        _harness.List.Filters.PerceptionFrom = "12";
        _harness.List.Filters.HpTo = "40";
        Assert.Equal(["Aria"], _harness.List.Characters.Select(character => character.Name));
    }

    [Fact]
    public void A_limit_that_is_not_a_number_is_pointed_out_and_not_applied()
    {
        _harness.List.Filters.HpFrom = "abc";

        Assert.Equal("\u201Cabc\u201D is not a number: that limit is not applied.", _harness.List.Filters.RangeProblem);
        Assert.Equal(2, _harness.List.Characters.Count);
    }

    [Fact]
    public void Clear_shows_every_character_again()
    {
        _harness.List.Filters.Name = "zzz";

        _harness.List.Filters.ClearCommand.Execute(null);

        Assert.Equal(2, _harness.List.Characters.Count);
        Assert.Equal("", _harness.List.Filters.Name);
    }

    [Fact]
    public async Task A_character_saved_in_the_dialog_shows_still_chosen_and_says_so()
    {
        _harness.List.SelectedCharacter = _harness.List.Characters[0];
        _harness.Dialogs.FormAnswers.Enqueue(form =>
        {
            ((PcEditorForm)form).MaxHp = 45;
            return true;
        });

        await _harness.List.OpenCommand.ExecuteAsync(null);

        Assert.Equal(45, _harness.List.SelectedCharacter!.MaxHp);
        Assert.Equal(["Aria saved."], _harness.Notices.Shown);
    }

    [Fact]
    public async Task A_dialog_cancelled_saves_nothing()
    {
        _harness.Dialogs.FormAnswers.Enqueue(form =>
        {
            ((PcEditorForm)form).MaxHp = 45;
            return false;
        });

        await _harness.List.OpenCommand.ExecuteAsync(_harness.List.Characters[0]);

        Assert.Equal(38, _harness.Characters.GetAll()[0].MaxHp);
        Assert.Empty(_harness.Notices.Shown);
    }

    [Fact]
    public async Task New_opens_the_dialog_with_the_numbers_of_1x_and_adds_the_character()
    {
        PcEditorForm? shown = null;
        _harness.Dialogs.FormAnswers.Enqueue(form =>
        {
            shown = (PcEditorForm)form;
            shown.CharacterName = " Cora ";
            return true;
        });

        await _harness.List.NewCharacterCommand.ExecuteAsync(null);

        Assert.Equal(("New Player Character", 1, 10, 0, 10, 10), (shown!.Title, shown.Level, shown.ArmorClass, shown.InitiativeBonus, shown.MaxHp, shown.PassivePerception));
        Assert.Equal(["Aria", "Brom", "Cora"], _harness.List.Characters.Select(character => character.Name));
        Assert.Equal("Cora", _harness.List.SelectedCharacter!.Name);
    }

    [Fact]
    public async Task Delete_asks_first()
    {
        _harness.List.SelectedCharacter = _harness.List.Characters[0];
        _harness.Dialogs.Confirmations.Enqueue(false);
        await _harness.List.DeleteCommand.ExecuteAsync(null);
        Assert.Equal(2, _harness.List.Characters.Count);

        _harness.Dialogs.Confirmations.Enqueue(true);
        await _harness.List.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(["Brom"], _harness.List.Characters.Select(character => character.Name));
        Assert.Equal(["Aria deleted."], _harness.Notices.Shown);
        Assert.False(_harness.List.DeleteCommand.CanExecute(null));
    }

    public void Dispose() => _harness.Dispose();
}
