using DMTools.Domain.Monsters;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Monsters.Editor;
using DMTools.Presentation.Tests.Monsters.Editor;
using DMTools.TestKit;
using DMTools.TestKit.Fakes;

namespace DMTools.Presentation.Tests.Monsters;

public sealed class MonsterListViewModelTests
{
    private static readonly Monster Boss = new() { Name = "Goblin Boss", Size = "Small", Type = "Humanoid", Subtype = "goblinoid", Alignment = "neutral evil", ChallengeRating = 1, HitPoints = 21, ArmorClass = 17, Source = "MM" };
    private static readonly Monster Goblin = new() { Name = "Goblin", Size = "Small", Type = "Humanoid", Subtype = "goblinoid", Alignment = "neutral evil", ChallengeRating = 0.25m, HitPoints = 7, ArmorClass = 15, Source = "MM" };
    private static readonly Monster Aboleth = new() { Name = "Aboleth", Size = "Large", Type = "Aberration", Alignment = "lawful evil", ChallengeRating = 10, HitPoints = 135, ArmorClass = 17, Source = "MM" };
    private static readonly Monster Ogre = new() { Name = "Ogre", Size = "Large", Type = "Giant", Alignment = "chaotic evil", ChallengeRating = 2, HitPoints = 59, ArmorClass = 11, Source = "Homebrew" };

    [Fact]
    public void Shown_it_lists_every_monster_by_name_with_its_summary()
    {
        using EditorHarness harness = Harness();

        Assert.Equal(["Aboleth", "Goblin", "Goblin Boss", "Ogre"], harness.List.Monsters.Select(row => row.Name));
        Assert.Equal("Small Humanoid (goblinoid) · CR 1/4 · HP 7 · AC 15 · MM", harness.List.Monsters[1].Summary);
        Assert.Equal("4 monsters", harness.List.CountText);
        Assert.Equal(["All", "Small", "Large"], harness.List.Filters.Sizes);
    }

    [Fact]
    public void Each_filter_narrows_the_list_and_typed_ones_wait_for_a_pause()
    {
        using EditorHarness harness = Harness();
        MonsterFilters filters = harness.List.Filters;

        filters.Name = "gob";
        Assert.Equal(4, harness.List.Monsters.Count);
        harness.Time.Advance(MonsterFilters.TypingPause);
        Assert.Equal(["Goblin", "Goblin Boss"], Names(harness));

        filters.CrFrom = "1/2";
        harness.Time.Advance(MonsterFilters.TypingPause);
        Assert.Equal(["Goblin Boss"], Names(harness));
        Assert.Equal("1 monster", harness.List.CountText);

        filters.ClearCommand.Execute(null);
        filters.Alignment = "chaotic evil";
        filters.Size = "Large";
        Assert.Equal(["Ogre"], Names(harness));
    }

    [Fact]
    public void A_range_that_is_not_a_number_is_pointed_out_and_not_applied()
    {
        using EditorHarness harness = Harness();

        harness.List.Filters.AcFrom = "lots";
        harness.Time.Advance(MonsterFilters.TypingPause);

        Assert.Equal(4, harness.List.Monsters.Count);
        Assert.Contains("lots", harness.List.Filters.RangeProblem, StringComparison.Ordinal);
    }

    [Fact]
    public void A_challenge_rating_reads_as_a_fraction_or_with_a_comma_in_every_language()
    {
        using CultureScope french = CultureScope.French();
        using EditorHarness harness = Harness();

        harness.List.Filters.CrTo = "0,5";
        harness.Time.Advance(MonsterFilters.TypingPause);

        Assert.Equal(["Goblin"], Names(harness));
    }

    [Fact]
    public void Ticks_stay_with_their_monster_through_the_filters_and_say_how_many_are_hidden()
    {
        using EditorHarness harness = Harness();
        harness.List.Monsters.Single(row => row.Name == "Ogre").IsTicked = true;

        harness.List.Filters.Type = "Humanoid";
        harness.List.TickAllShownCommand.Execute(null);

        Assert.Equal("3 ticked (1 hidden by the filters)", harness.List.TickedText);
        harness.List.Filters.ClearCommand.Execute(null);
        Assert.Equal(["Goblin", "Goblin Boss", "Ogre"], harness.List.Monsters.Where(row => row.IsTicked).Select(row => row.Name));
    }

    [Fact]
    public async Task Export_writes_every_ticked_monster_and_import_adds_them_back_chosen()
    {
        using EditorHarness harness = Harness();
        await harness.List.ExportTickedCommand.ExecuteAsync(null);
        Assert.Contains(MonsterListViewModel.NothingTicked, harness.Dialogs.Asked);

        harness.List.Monsters.Single(row => row.Name == "Ogre").IsTicked = true;
        await harness.List.ExportTickedCommand.ExecuteAsync(null);
        Assert.Equal("1 monster exported.", harness.Notices.Shown[^1]);

        harness.List.Filters.Type = "Humanoid";
        harness.Files.FilesToOpen.Enqueue(harness.Files.Written);
        await harness.List.ImportCommand.ExecuteAsync(null);

        Assert.Equal(2, harness.Monsters.GetAll().Count(monster => monster.Name == "Ogre"));
        Assert.Equal("Ogre", harness.List.SelectedMonster?.Name);
        Assert.Equal(MonsterFilters.All, harness.List.Filters.Type);
        Assert.Equal("1 monster imported.", harness.Notices.Shown[^1]);
    }

    [Fact]
    public async Task Ticked_monsters_all_deleted_meanwhile_ask_for_no_file()
    {
        using EditorHarness harness = Harness();
        MonsterRow ogre = harness.List.Monsters.Single(row => row.Name == "Ogre");
        ogre.IsTicked = true;
        harness.Monsters.Delete(ogre.Id);

        await harness.List.ExportTickedCommand.ExecuteAsync(null);

        Assert.Null(harness.Files.Written);
        Assert.Equal("No monster was exported: they were deleted.", harness.Notices.Shown[^1]);
    }

    [Fact]
    public void A_chosen_size_is_kept_when_the_page_is_shown_again()
    {
        using EditorHarness harness = Harness();
        harness.List.Filters.Size = harness.List.Filters.Sizes[1];
        string size = harness.List.Filters.Size;

        harness.List.OnShown();

        Assert.Equal(size, harness.List.Filters.Size);
    }

    [Fact]
    public async Task A_file_that_is_not_a_monster_archive_imports_nothing()
    {
        using EditorHarness harness = Harness();
        harness.Files.FilesToOpen.Enqueue([1, 2, 3]);

        await harness.List.ImportCommand.ExecuteAsync(null);

        Assert.Equal(4, harness.Monsters.GetAll().Count);
        Assert.StartsWith("Nothing was imported.", harness.Dialogs.Asked[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void The_stat_block_of_the_monster_chosen_is_drawn_once_the_choice_pauses()
    {
        using EditorHarness harness = Harness();

        harness.List.SelectedMonster = harness.List.Monsters[0];
        Assert.Equal("", harness.List.StatBlockHtml);
        harness.Time.Advance(MonsterListViewModel.StatBlockPause);

        Assert.Contains("Aboleth", harness.List.StatBlockHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_monster_of_the_list_opens_in_the_editor_and_new_opens_an_empty_one()
    {
        using EditorHarness harness = Harness();
        harness.List.SelectedMonster = harness.List.Monsters[0];

        await harness.List.OpenCommand.ExecuteAsync(null);
        Assert.Equal("Aboleth", harness.Editor.Name);

        await harness.Navigation.GoBackAsync();
        await harness.List.NewMonsterCommand.ExecuteAsync(null);
        Assert.True(harness.Editor.IsNew);
        Assert.IsType<MonsterEditorViewModel>(harness.Navigation.CurrentPage);
    }

    private static IReadOnlyList<string> Names(EditorHarness harness) => [.. harness.List.Monsters.Select(row => row.Name)];

    private static EditorHarness Harness()
    {
        var monsters = new InMemoryMonsterRepository();
        foreach (Monster monster in new[] { Boss, Goblin, Aboleth, Ogre })
        {
            monsters.Save(new MonsterStatBlock(DMTools.Presentation.Editing.Copies.Of(monster)));
        }

        var harness = new EditorHarness(monsters);
        harness.List.OnShown();
        return harness;
    }
}
