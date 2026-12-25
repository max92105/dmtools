using DMTools.Presentation.Books;
using DMTools.Presentation.Races;
using DMTools.TestKit;
using DMTools.TestKit.Fakes;

namespace DMTools.Presentation.Tests.Races;

public sealed class RacesViewModelTests
{
    [Fact]
    public void The_common_traits_come_first_then_the_races_with_their_counts()
    {
        using var races = new RacesHarness();

        Assert.Equal([("Common Traits", 2), ("Elf", 3), ("Dwarf", 0)], races.Page.RaceEntries.Select(entry => (entry.Name, entry.TraitCount)));
        Assert.True(races.Page.SelectedRace!.IsCommon);
        Assert.Equal("Common Traits — available to all", races.Page.Heading);
        Assert.Equal(["Tough", "Lucky"], races.Page.Traits.Select(row => row.Name));
        Assert.False(races.Page.EditRaceCommand.CanExecute(null) || races.Page.DeleteRaceCommand.CanExecute(null));
    }

    [Fact]
    public void A_race_shows_its_traits_in_its_order_with_its_description_and_drawbacks_marked()
    {
        using var races = new RacesHarness();

        races.ShowRace("Elf");

        Assert.Equal("Elf Traits", races.Page.Heading);
        Assert.Equal("Graceful and long-lived.", races.Page.RaceDescription);
        Assert.Equal([("Darkvision", "2", false), ("Trance", "1", false), ("Frail", "\u22122", true)],
            races.Page.Traits.Select(row => (row.Name, row.Cost, row.IsDrawback)));
        Assert.True(races.Page.EditRaceCommand.CanExecute(null));
    }

    [Fact]
    public void A_race_without_traits_says_how_to_add_one()
    {
        using var races = new RacesHarness();

        races.ShowRace("Dwarf");

        Assert.Equal(RacesViewModel.NoTraitForRace, races.Page.EmptyMessage);
    }

    [Fact]
    public void The_search_finds_traits_of_every_race_and_names_their_race()
    {
        using var races = new RacesHarness();
        races.ShowRace("Dwarf");

        races.Page.SearchText = "hit point";

        Assert.Equal([("Tough", "Common"), ("Frail", "Elf")], races.Page.Traits.Select(row => (row.Name, row.RaceName)));
        Assert.All(races.Page.Traits, row => Assert.True(row.ShowsRace));
        Assert.Equal("2 traits matching \"hit point\"", races.Page.Heading);

        races.Page.SearchText = "nothing like it";
        Assert.Equal(RacesViewModel.NoTraitMatches, races.Page.EmptyMessage);
    }

    [Fact]
    public void The_traits_can_be_ordered_by_name_or_by_cost()
    {
        using var races = new RacesHarness();
        races.ShowRace("Elf");

        races.Page.Order = TraitOrder.Name;
        Assert.Equal(["Darkvision", "Frail", "Trance"], races.Page.Traits.Select(row => row.Name));

        races.Page.Order = TraitOrder.Cost;
        Assert.Equal(["Frail", "Trance", "Darkvision"], races.Page.Traits.Select(row => row.Name));
    }

    [Fact]
    public async Task Deleting_a_race_asks_with_its_traits_and_deletes_them_too()
    {
        using var races = new RacesHarness();
        races.ShowRace("Elf");
        races.Dialogs.Confirmations.Enqueue(true);

        await races.Page.DeleteRaceCommand.ExecuteAsync(null);

        Assert.Contains("Delete the race \"Elf\" and its 3 traits?", races.Dialogs.Asked);
        Assert.Equal(["Common Traits", "Dwarf"], races.Page.RaceEntries.Select(entry => entry.Name));
        Assert.True(races.Page.SelectedRace!.IsCommon);
        Assert.Equal(2, races.Races.GetTraits().Count);
    }

    [Fact]
    public async Task Deleting_a_trait_from_its_row_asks_and_keeps_the_race_shown()
    {
        using var races = new RacesHarness();
        races.ShowRace("Elf");
        TraitRow trance = races.Page.Traits[1];
        races.Dialogs.Confirmations.Enqueue(true);

        await races.Page.DeleteTraitCommand.ExecuteAsync(trance);

        Assert.Contains("Delete the trait \"Trance\" (Elf)?", races.Dialogs.Asked);
        Assert.Equal("Elf", races.Page.SelectedRace!.Name);
        Assert.Equal(["Darkvision", "Frail"], races.Page.Traits.Select(row => row.Name));
        Assert.Equal(2, races.Page.SelectedRace.TraitCount);
    }

    [Fact]
    public async Task A_new_trait_goes_last_in_the_race_shown_and_is_selected_on_return()
    {
        using var races = new RacesHarness();
        races.ShowRace("Elf");

        await races.Page.NewTraitCommand.ExecuteAsync(null);
        races.TraitEditor.TraitName = "Keen Senses";
        races.TraitEditor.Effect.Text = "You have proficiency in the Perception skill.";
        await races.TraitEditor.SaveCommand.ExecuteAsync(null);
        await races.Navigation.GoBackAsync();

        Assert.Equal(["Darkvision", "Trance", "Frail", "Keen Senses"], races.Page.Traits.Select(row => row.Name));
        Assert.Equal("Keen Senses", races.Page.SelectedTrait?.Name);
        Assert.Equal(3, races.Races.GetTraits().Single(trait => trait.Name == "Keen Senses").SortOrder);
    }

    [Fact]
    public async Task A_trait_moved_to_another_race_goes_last_there()
    {
        using var races = new RacesHarness();
        races.ShowRace("Elf");
        races.Page.SelectedTrait = races.Page.Traits[0];

        await races.Page.EditTraitCommand.ExecuteAsync(null);
        races.TraitEditor.SelectedRace = races.TraitEditor.RaceChoices.Single(choice => choice.Id == Guid.Empty);
        await races.TraitEditor.SaveCommand.ExecuteAsync(null);
        await races.Navigation.GoBackAsync();

        Assert.True(races.Page.SelectedRace!.IsCommon);
        Assert.Equal(["Tough", "Lucky", "Darkvision"], races.Page.Traits.Select(row => row.Name));
    }

    [Fact]
    public async Task A_new_race_goes_last_and_is_selected_on_return()
    {
        using var races = new RacesHarness();

        await races.Page.NewRaceCommand.ExecuteAsync(null);
        races.RaceEditor.RaceName = "Gnome";
        races.RaceEditor.SaveCommand.Execute(null);
        await races.Navigation.GoBackAsync();

        Assert.Equal(["Common Traits", "Elf", "Dwarf", "Gnome"], races.Page.RaceEntries.Select(entry => entry.Name));
        Assert.Equal("Gnome", races.Page.SelectedRace!.Name);
    }

    [Fact]
    public async Task The_export_prints_every_race_or_only_the_one_shown()
    {
        using var folder = TemporaryFolder.Create();
        using var races = new RacesHarness();
        races.ShowRace("Elf");
        BookExportForm? form = null;
        races.Dialogs.FormAnswers.Enqueue(shown =>
        {
            form = (BookExportForm)shown;
            form.IsScoped = true;
            return true;
        });
        races.Files.Paths.Enqueue(folder.Combine("Elf Traits.pdf"));

        await races.Page.ExportPdfCommand.ExecuteAsync(null);

        Assert.Equal(("Race Points", RacesViewModel.DefaultIntro, "Only the Elf traits"), (form!.BookTitle, form.Intro, form.ScopeLabel));
        Assert.Equal(["Elf Traits.pdf"], races.Files.Suggested);
        string html = Assert.Single(races.Renderer.Printed);
        Assert.Contains("Darkvision", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Tough", html, StringComparison.Ordinal);
        Assert.Equal(["3 traits exported."], races.Notices.Shown);
    }

    [Fact]
    public async Task A_race_without_traits_offers_no_scope_in_the_export()
    {
        using var folder = TemporaryFolder.Create();
        using var races = new RacesHarness();
        races.ShowRace("Dwarf");
        races.Dialogs.FormAnswers.Enqueue(_ => false);

        await races.Page.ExportPdfCommand.ExecuteAsync(null);

        Assert.False(((BookExportForm)races.Dialogs.Forms.Single()).HasScope);
    }

    [Fact]
    public async Task A_saved_trait_hidden_by_the_search_clears_it_on_return()
    {
        using var races = new RacesHarness();
        races.Page.SearchText = "hit point";
        races.Page.SelectedTrait = races.Page.Traits[0];

        await races.Page.EditTraitCommand.ExecuteAsync(null);
        races.TraitEditor.Effect.Text = "You are hardy.";
        await races.TraitEditor.SaveCommand.ExecuteAsync(null);
        await races.Navigation.GoBackAsync();

        Assert.Equal("", races.Page.SearchText);
        Assert.Equal("Tough", races.Page.SelectedTrait?.Name);
    }

    [Fact]
    public void The_book_order_while_searching_follows_the_list_of_races()
    {
        using var races = new RacesHarness();
        races.Races.SaveTrait(RacesHarness.Trait("Stout", RacesHarness.Dwarf, 1, 0));

        races.Page.OnShown();
        races.Page.SearchText = "t";

        Assert.Equal(["Tough", "Lucky", "Darkvision", "Trance", "Frail", "Stout"], races.Page.Traits.Select(row => row.Name));
    }

    [Fact]
    public async Task Without_traits_the_export_says_there_is_nothing_to_export()
    {
        using var races = new RacesHarness(new InMemoryRaceRepository());

        await races.Page.ExportPdfCommand.ExecuteAsync(null);

        Assert.Equal(RacesViewModel.NoTraitYet, races.Page.EmptyMessage);
        Assert.Empty(races.Dialogs.Forms);
        Assert.Contains("There are no traits to export yet.", races.Dialogs.Asked);
    }
}
