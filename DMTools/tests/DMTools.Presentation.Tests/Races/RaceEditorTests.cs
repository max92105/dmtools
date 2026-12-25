using DMTools.Domain.Races;
using DMTools.Presentation.Editing;
using DMTools.Presentation.Races;

namespace DMTools.Presentation.Tests.Races;

public sealed class RaceEditorTests
{
    [Fact]
    public async Task A_new_race_needs_a_name_and_is_saved_without_a_question_even_with_wording_hints()
    {
        using var races = new RacesHarness();
        await races.Page.NewRaceCommand.ExecuteAsync(null);
        RaceEditorViewModel editor = races.RaceEditor;
        Assert.Equal("New Race", editor.Title);

        editor.Description.Text = "Fast runners: 30 ft. more.";
        Assert.Equal([RaceEditorViewModel.NoName], editor.Checks.Blocking);
        editor.RaceName = "  Halfling ";
        Assert.NotEmpty(editor.Checks.Shown);
        editor.SaveCommand.Execute(null);

        Race saved = races.Races.GetRaces().Single(race => race.Name == "Halfling");
        Assert.Equal("Fast runners: 30 ft. more.", saved.Description);
        Assert.Empty(races.Dialogs.Asked);
    }

    [Fact]
    public async Task The_race_preview_shows_its_section_with_its_traits()
    {
        using var races = new RacesHarness();
        races.ShowRace("Elf");

        await races.Page.EditRaceCommand.ExecuteAsync(null);

        Assert.Contains("Elf Traits", races.RaceEditor.Preview.Html, StringComparison.Ordinal);
        Assert.Contains("Darkvision", races.RaceEditor.Preview.Html, StringComparison.Ordinal);
        Assert.False(races.RaceEditor.IsDirty);
    }

    [Fact]
    public async Task A_new_trait_costs_2_and_belongs_to_the_race_shown()
    {
        using var races = new RacesHarness();
        races.ShowRace("Elf");

        await races.Page.NewTraitCommand.ExecuteAsync(null);

        Assert.Equal(("2", "Elf", "New Trait"), (races.TraitEditor.CostText, races.TraitEditor.SelectedRace.Name, races.TraitEditor.Title));
        Assert.Contains("Elf Traits", races.TraitEditor.Preview.Html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("+3", 3)]
    [InlineData("-2", -2)]
    [InlineData("\u22122", -2)]
    [InlineData(" 4 ", 4)]
    public async Task The_cost_takes_a_sign_or_a_typographic_minus(string typed, int cost)
    {
        using var races = new RacesHarness();
        await races.Page.NewTraitCommand.ExecuteAsync(null);
        RaceTraitEditorViewModel editor = races.TraitEditor;
        editor.TraitName = "Odd";
        editor.Effect.Text = "You are odd.";

        editor.CostText = typed;
        await editor.SaveCommand.ExecuteAsync(null);

        Assert.Equal(cost, races.Races.GetTraits().Single(trait => trait.Name == "Odd").Cost);
    }

    [Theory]
    [InlineData("two")]
    [InlineData("1+1")]
    public async Task A_cost_that_is_not_a_number_stops_the_save(string typed)
    {
        using var races = new RacesHarness();
        await races.Page.NewTraitCommand.ExecuteAsync(null);
        RaceTraitEditorViewModel editor = races.TraitEditor;
        editor.TraitName = "Odd";

        editor.CostText = typed;

        Assert.Contains(RaceTraitEditorViewModel.CostNotANumber, editor.Checks.Blocking);
        Assert.False(editor.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task An_effect_on_several_lines_is_pointed_out_not_asked_about_and_joined_on_save()
    {
        using var races = new RacesHarness();
        await races.Page.NewTraitCommand.ExecuteAsync(null);
        RaceTraitEditorViewModel editor = races.TraitEditor;
        editor.TraitName = "Sturdy";
        editor.Effect.Text = "You resist  poison.\nYou never get sick.";

        Assert.Contains(editor.Checks.Shown, problem => problem.Contains("several lines", StringComparison.Ordinal));
        Assert.Empty(editor.Checks.Asked);
        await editor.SaveCommand.ExecuteAsync(null);

        Assert.Equal("You resist poison. You never get sick.", races.Races.GetTraits().Single(trait => trait.Name == "Sturdy").Description);
        Assert.Empty(races.Dialogs.Asked);
    }

    [Fact]
    public async Task Bullets_in_an_effect_are_asked_about_before_saving()
    {
        using var races = new RacesHarness();
        await races.Page.NewTraitCommand.ExecuteAsync(null);
        RaceTraitEditorViewModel editor = races.TraitEditor;
        editor.TraitName = "Choice";
        editor.Effect.Text = "Choose one:\n• acid\n• fire";
        races.Dialogs.Confirmations.Enqueue(false);

        await editor.SaveCommand.ExecuteAsync(null);

        Assert.DoesNotContain(races.Races.GetTraits(), trait => trait.Name == "Choice");
    }

    [Fact]
    public async Task The_same_cost_written_otherwise_is_no_change()
    {
        using var races = new RacesHarness();
        races.ShowRace("Elf");
        races.Page.SelectedTrait = races.Page.Traits[0];
        await races.Page.EditTraitCommand.ExecuteAsync(null);

        races.TraitEditor.CostText = "+2";

        Assert.False(races.TraitEditor.IsDirty);
    }

    [Fact]
    public async Task An_untouched_effect_is_saved_as_it_was()
    {
        using var races = new RacesHarness();
        races.ShowRace("Elf");
        races.Page.SelectedTrait = races.Page.Traits[0];
        await races.Page.EditTraitCommand.ExecuteAsync(null);
        RaceTraitEditorViewModel editor = races.TraitEditor;
        Assert.False(editor.IsDirty);

        editor.CostText = "3";
        await editor.SaveCommand.ExecuteAsync(null);

        RaceTrait saved = races.Races.GetTraits().Single(trait => trait.Name == "Darkvision");
        Assert.Equal((3, "You can see in dim light within 60 feet of you.", 0), (saved.Cost, saved.Description, saved.SortOrder));
    }

    [Fact]
    public async Task The_italic_button_puts_the_selection_between_asterisks()
    {
        using var races = new RacesHarness();
        await races.Page.NewTraitCommand.ExecuteAsync(null);
        FormattedText effect = races.TraitEditor.Effect;
        effect.Text = "You can cast misty step once.";
        effect.SelectionStart = 13;
        effect.SelectionEnd = 23;

        effect.ItalicizeCommand.Execute(null);

        Assert.Equal("You can cast *misty step* once.", effect.Text);
    }
}
