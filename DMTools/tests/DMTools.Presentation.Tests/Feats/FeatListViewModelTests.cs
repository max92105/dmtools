using DMTools.Domain.Feats;
using DMTools.Presentation.Books;
using DMTools.Presentation.Feats;
using DMTools.TestKit;
using static DMTools.Presentation.Tests.Feats.FeatsHarness;

namespace DMTools.Presentation.Tests.Feats;

public sealed class FeatListViewModelTests
{
    private static readonly Feat Alert = Feat("Alert", description: "Always on the lookout for danger.");
    private static readonly Feat Grappler = Feat("Grappler", prerequisite: "Strength 13 or higher", description: "You have advantage on attack rolls.");
    private static readonly Feat Athlete = Feat("Athlete", increase: "+1 to Strength or Dexterity");
    private static readonly Feat Corroded = Feat("Acid Master", source: "Homebrew", description: "The creature is Corroded.");
    private static readonly Feat Playtest = Feat("Fell Handed", source: "UA2020");

    [Fact]
    public void The_list_shows_every_feat_by_name_with_the_count_and_the_first_selected()
    {
        using var feats = new FeatsHarness(Grappler, Alert, Athlete);

        Assert.Equal(["Alert", "Athlete", "Grappler"], feats.List.Feats.Select(feat => feat.Name));
        Assert.Equal("3 feats", feats.List.CountText);
        Assert.Equal("Alert", feats.List.SelectedFeat?.Name);
        Assert.Equal(["All", "PHB"], feats.List.Sources);
    }

    [Fact]
    public void Without_feats_the_page_says_how_to_make_one()
    {
        using var feats = new FeatsHarness();

        Assert.Equal(FeatListViewModel.NoFeatYet, feats.List.CountText);
        Assert.Null(feats.List.SelectedFeat);
    }

    [Fact]
    public void The_search_looks_in_names_and_prerequisites_and_from_three_letters_in_descriptions()
    {
        using var feats = new FeatsHarness(Alert, Grappler, Athlete);

        feats.List.SearchText = "strength";
        Assert.Equal(["Grappler"], feats.List.Feats.Select(feat => feat.Name));

        feats.List.SearchText = "lo";
        Assert.Empty(feats.List.Feats);

        feats.List.SearchText = "lookout";
        Assert.Equal(["Alert"], feats.List.Feats.Select(feat => feat.Name));
        Assert.Equal("1 feat", feats.List.CountText);
    }

    [Fact]
    public void Prerequisite_and_increase_filters_keep_the_feats_with_or_without_one()
    {
        using var feats = new FeatsHarness(Alert, Grappler, Athlete);

        feats.List.Prerequisite = PresenceFilter.HasOne;
        Assert.Equal(["Grappler"], feats.List.Feats.Select(feat => feat.Name));

        feats.List.Prerequisite = PresenceFilter.None;
        feats.List.AbilityIncrease = PresenceFilter.None;
        Assert.Equal(["Alert"], feats.List.Feats.Select(feat => feat.Name));
    }

    [Fact]
    public void The_source_list_and_the_source_boxes_filter_together()
    {
        using var feats = new FeatsHarness(Alert, Corroded, Playtest);

        feats.List.SourceFilter.ShowsUnearthedArcana = false;
        Assert.Equal(["Acid Master", "Alert"], feats.List.Feats.Select(feat => feat.Name));

        feats.List.SelectedSource = "Homebrew";
        Assert.Equal(["Acid Master"], feats.List.Feats.Select(feat => feat.Name));

        feats.List.SourceFilter.ShowsHomebrew = false;
        Assert.Empty(feats.List.Feats);
        Assert.Equal("0 feats", feats.List.CountText);
    }

    [Fact]
    public void Clear_filters_shows_every_feat_again()
    {
        using var feats = new FeatsHarness(Alert, Corroded, Playtest);
        feats.List.SearchText = "acid";
        feats.List.SelectedSource = "Homebrew";
        feats.List.Prerequisite = PresenceFilter.HasOne;
        feats.List.SourceFilter.ShowsOfficial = false;

        feats.List.ClearFiltersCommand.Execute(null);

        Assert.Equal(3, feats.List.Feats.Count);
        Assert.Equal(("", "All"), (feats.List.SearchText, feats.List.SelectedSource));
        Assert.True(feats.List.SourceFilter.ShowsOfficial);
    }

    [Fact]
    public void The_details_say_when_a_feat_has_no_description()
    {
        using var feats = new FeatsHarness(Feat("Blank", description: ""));

        Assert.Equal("No description.", feats.List.SelectedDescription);
    }

    [Fact]
    public async Task Deleting_asks_first_and_selects_the_feat_that_took_its_place()
    {
        using var feats = new FeatsHarness(Alert, Athlete, Grappler);
        feats.List.SelectedFeat = feats.List.Feats[1];

        feats.Dialogs.Confirmations.Enqueue(false);
        await feats.List.DeleteCommand.ExecuteAsync(null);
        Assert.Equal(3, feats.Feats.GetAll().Count);

        feats.Dialogs.Confirmations.Enqueue(true);
        await feats.List.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(["Alert", "Grappler"], feats.List.Feats.Select(feat => feat.Name));
        Assert.Equal("Grappler", feats.List.SelectedFeat?.Name);
        Assert.Equal(["Athlete deleted."], feats.Notices.Shown);
    }

    [Fact]
    public async Task Deleting_the_last_feat_of_the_chosen_source_shows_every_source_from_the_top()
    {
        using var feats = new FeatsHarness(Alert, Athlete, Grappler, Corroded);
        feats.List.SelectedSource = "Homebrew";
        feats.Dialogs.Confirmations.Enqueue(true);

        await feats.List.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(FeatListViewModel.AllSources, feats.List.SelectedSource);
        Assert.Equal("Alert", feats.List.SelectedFeat?.Name);
    }

    [Fact]
    public async Task A_saved_feat_is_selected_on_return_even_when_the_filters_would_hide_it()
    {
        using var feats = new FeatsHarness(Alert);
        feats.List.SourceFilter.ShowsHomebrew = false;

        await feats.List.NewFeatCommand.ExecuteAsync(null);
        feats.Editor.FeatName = "Brewer";
        feats.Editor.Description.Text = "You brew potions.";
        await feats.Editor.SaveCommand.ExecuteAsync(null);
        await feats.Navigation.GoBackAsync();

        Assert.Equal("Brewer", feats.List.SelectedFeat?.Name);
        Assert.True(feats.List.SourceFilter.ShowsHomebrew);
    }

    [Fact]
    public async Task The_export_prints_the_filtered_list_and_titles_an_all_homebrew_list_so()
    {
        using var folder = TemporaryFolder.Create();
        using var feats = new FeatsHarness(Alert, Corroded, Feat("Brewer", source: "Homebrew"));
        feats.List.SelectedSource = "Homebrew";
        string? proposedTitle = null;
        feats.Dialogs.FormAnswers.Enqueue(form =>
        {
            proposedTitle = ((BookExportForm)form).BookTitle;
            return true;
        });
        feats.Files.Paths.Enqueue(folder.Combine("Homebrew Feats.pdf"));

        await feats.List.ExportPdfCommand.ExecuteAsync(null);

        Assert.Equal("Homebrew Feats", proposedTitle);
        string html = Assert.Single(feats.Renderer.Printed);
        Assert.Contains("Acid Master", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Alert", html, StringComparison.Ordinal);
        Assert.Equal(["2 feats exported."], feats.Notices.Shown);
    }

    [Fact]
    public async Task An_empty_list_is_not_exported()
    {
        using var feats = new FeatsHarness(Alert);
        feats.List.SearchText = "nothing like it";

        await feats.List.ExportPdfCommand.ExecuteAsync(null);

        Assert.Empty(feats.Dialogs.Forms);
        Assert.Contains(feats.Dialogs.Asked, message => message.Contains("no feats in the list", StringComparison.Ordinal));
    }

    [Fact]
    public async Task While_an_export_runs_the_export_is_disabled_and_leaving_asks()
    {
        using var folder = TemporaryFolder.Create();
        using var feats = new FeatsHarness(Alert);
        feats.Renderer.WaitsUntilCancelled = true;
        feats.Dialogs.FormAnswers.Enqueue(_ => true);
        feats.Files.Paths.Enqueue(folder.Combine("Feats.pdf"));
        FeatListViewModel list = feats.List;

        Task exporting = list.ExportPdfCommand.ExecuteAsync(null);
        await feats.Renderer.Started.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.False(list.ExportPdfCommand.CanExecute(null));

        feats.Dialogs.Confirmations.Enqueue(true);
        Assert.True(await feats.Navigation.CanCloseAsync());
        await exporting.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.True(list.ExportPdfCommand.CanExecute(null));
    }
}
