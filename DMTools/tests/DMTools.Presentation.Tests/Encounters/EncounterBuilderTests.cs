using DMTools.Core.Encounters;
using DMTools.Core.Persistence;
using DMTools.Domain.Encounters;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Encounters;
using DMTools.Presentation.MainMenu;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Tests.Fakes;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace DMTools.Presentation.Tests.Encounters;

public sealed class EncounterBuilderTests : IDisposable
{
    private readonly InMemoryMonsterRepository _monsters = new();
    private readonly InMemoryEncounterRepository _encounters = new();
    private readonly ScriptedDialogs _dialogs = new();
    private readonly RecordedNotices _notices = new();
    private readonly FakeTimeProvider _time = new();
    private readonly ServiceProvider _services;
    private readonly Monster _goblin = new() { Name = "Goblin", Type = "Humanoid", ChallengeRating = 0.25m };
    private readonly Monster _ogre;

    public EncounterBuilderTests()
    {
        _monsters.Save(new MonsterStatBlock(_goblin));
        _ogre = new Monster { Name = "Ogre", Type = "Giant", ChallengeRating = 2 };
        _monsters.Save(new MonsterStatBlock(_ogre));
        _services = new ServiceCollection()
            .AddSingleton<IMonsterRepository>(_monsters)
            .AddSingleton<IEncounterRepository>(_encounters)
            .AddSingleton<IDialogService>(_dialogs)
            .AddSingleton<INoticeService>(_notices)
            .AddSingleton<TimeProvider>(_time)
            .AddSingleton<EncounterSession>()
            .AddSingleton<INavigationService, NavigationService>()
            .BuildServiceProvider();
        Navigation.ShowStartPage<MainMenuViewModel>();
    }

    private INavigationService Navigation => _services.GetRequiredService<INavigationService>();

    private EncounterBuilderViewModel Builder => (EncounterBuilderViewModel)Navigation.CurrentPage!;

    [Fact]
    public async Task The_monster_filters_keep_the_monsters_within_them()
    {
        EncounterBuilderViewModel builder = await OpenAsync();
        Assert.Equal(["Goblin", "Ogre"], builder.Picker.Monsters.Select(monster => monster.Name));

        builder.Picker.Filters.CrFrom = "1/2";
        _time.Advance(MonsterFilters.TypingPause);

        Assert.Equal(["Ogre"], builder.Picker.Monsters.Select(monster => monster.Name));
    }

    [Fact]
    public async Task Add_puts_the_quantity_typed_merges_and_goes_back_to_1()
    {
        EncounterBuilderViewModel builder = await OpenAsync();
        Choose(builder, "Goblin");
        builder.AddQuantity = 3;

        builder.AddCommand.Execute(null);
        builder.AddQuantity = 2;
        builder.AddCommand.Execute(null);

        Assert.Equal([("Goblin", 5)], builder.Lines.Select(line => (line.Name, line.Quantity)));
        Assert.Equal(1, builder.AddQuantity);
        Assert.True(builder.IsChanged);
    }

    [Fact]
    public async Task Save_needs_a_name_and_a_monster_and_says_which()
    {
        EncounterBuilderViewModel builder = await OpenAsync();
        Assert.Empty(builder.Problems);
        Assert.False(builder.SaveCommand.CanExecute(null));

        builder.EncounterName = "Ambush";
        Assert.Equal([EncounterBuilderViewModel.NoMonster], builder.Problems);

        builder.EncounterName = "";
        AddOne(builder, "Goblin");
        Assert.Equal([EncounterBuilderViewModel.NoName], builder.Problems);
        Assert.False(builder.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task Saving_twice_after_clear_makes_one_encounter_and_save_as_new_another()
    {
        EncounterBuilderViewModel builder = await OpenAsync();
        builder.EncounterName = "Ambush";
        AddOne(builder, "Goblin");

        builder.SaveCommand.Execute(null);
        builder.Lines[0].Quantity = 4;
        builder.SaveCommand.Execute(null);
        Assert.Single(_encounters.GetAll());
        Assert.Equal(4, _encounters.GetEntries(_encounters.GetAll()[0].Id)[0].Quantity);
        Assert.False(builder.SaveCommand.CanExecute(null));

        builder.EncounterName = "Ambush (hard)";
        builder.SaveAsNewCommand.Execute(null);

        Assert.Equal(["Ambush", "Ambush (hard)"], _encounters.GetAll().Select(encounter => encounter.Name));
        Assert.Equal("Ambush (hard)", builder.Saved.Selected?.Name);
    }

    [Fact]
    public async Task The_encounter_being_built_is_kept_across_leaving_the_page_without_asking()
    {
        EncounterBuilderViewModel builder = await OpenAsync();
        builder.EncounterName = "Ambush";
        AddOne(builder, "Ogre");

        await Navigation.GoBackAsync();
        EncounterBuilderViewModel again = await OpenAsync();

        Assert.Equal("Ambush", again.EncounterName);
        Assert.Equal(["Ogre"], again.Lines.Select(line => line.Name));
        Assert.Empty(_dialogs.Asked);
    }

    [Fact]
    public async Task Loading_asks_before_dropping_unsaved_changes()
    {
        SaveEncounter("Camp", (_ogre, 2));
        EncounterBuilderViewModel builder = await OpenAsync();
        AddOne(builder, "Goblin");
        builder.Saved.Selected = builder.Saved.Shown[0];
        _dialogs.Confirmations.Enqueue(false);

        await builder.LoadCommand.ExecuteAsync(null);
        Assert.Equal(["Goblin"], builder.Lines.Select(line => line.Name));

        _dialogs.Confirmations.Enqueue(true);
        await builder.LoadCommand.ExecuteAsync(null);

        Assert.Equal("Camp", builder.EncounterName);
        Assert.Equal([("Ogre", 2)], builder.Lines.Select(line => (line.Name, line.Quantity)));
        Assert.False(builder.IsChanged);
    }

    [Fact]
    public async Task Clear_of_a_saved_encounter_does_not_ask()
    {
        SaveEncounter("Camp", (_ogre, 2));
        EncounterBuilderViewModel builder = await OpenAsync();
        builder.Saved.Selected = builder.Saved.Shown[0];
        await builder.LoadCommand.ExecuteAsync(null);

        await builder.ClearCommand.ExecuteAsync(null);

        Assert.Empty(builder.Lines);
        Assert.Empty(_dialogs.Asked);
    }

    [Fact]
    public async Task Deleting_the_encounter_loaded_clears_it_so_save_cannot_bring_it_back()
    {
        SaveEncounter("Camp", (_ogre, 2));
        EncounterBuilderViewModel builder = await OpenAsync();
        builder.Saved.Selected = builder.Saved.Shown[0];
        await builder.LoadCommand.ExecuteAsync(null);
        _dialogs.Confirmations.Enqueue(true);

        await builder.DeleteCommand.ExecuteAsync(null);

        Assert.Empty(_encounters.GetAll());
        Assert.Empty(builder.Lines);
        Assert.Equal("", builder.EncounterName);
    }

    [Fact]
    public async Task A_deleted_monster_keeps_its_line_marked_and_a_renamed_one_shows_its_new_name()
    {
        var gone = new Monster { Name = "Old Goblin" };
        SaveEncounter("Camp", (gone, 1), (_ogre, 2));
        _ogre.Name = "Ogre Brute";
        _monsters.Save(new MonsterStatBlock(_ogre));
        EncounterBuilderViewModel builder = await OpenAsync();
        builder.Saved.Selected = builder.Saved.Shown[0];

        await builder.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Old Goblin (deleted)", "Ogre Brute"], builder.Lines.Select(line => line.Name));
        Assert.True(builder.Lines[0].IsDeleted);
        Assert.False(builder.IsChanged);
    }

    [Fact]
    public async Task Another_encounter_with_the_same_name_is_pointed_out()
    {
        SaveEncounter("Camp", (_ogre, 2));
        EncounterBuilderViewModel builder = await OpenAsync();

        builder.EncounterName = " camp ";

        Assert.Equal("Another encounter is named camp.", builder.SameNameWarning);
    }

    [Fact]
    public async Task A_save_that_fails_leaves_the_encounter_changed()
    {
        EncounterBuilderViewModel builder = await OpenAsync();
        builder.EncounterName = "Ambush";
        AddOne(builder, "Goblin");
        _encounters.FailSaves = true;

        Assert.Throws<IOException>(() => builder.SaveCommand.Execute(null));

        Assert.True(builder.IsChanged);
        Assert.False(builder.IsSaved);
    }

    [Fact]
    public async Task Deleting_the_other_encounter_of_the_same_name_drops_the_warning()
    {
        SaveEncounter("Camp", (_ogre, 2));
        EncounterBuilderViewModel builder = await OpenAsync();
        builder.EncounterName = "Camp";
        builder.Saved.Selected = builder.Saved.Shown[0];
        _dialogs.Confirmations.Enqueue(true);

        await builder.DeleteCommand.ExecuteAsync(null);

        Assert.Equal("", builder.SameNameWarning);
    }

    [Fact]
    public async Task A_quantity_typed_on_a_saved_encounter_makes_clear_ask()
    {
        SaveEncounter("Camp", (_ogre, 2));
        EncounterBuilderViewModel builder = await OpenAsync();
        builder.Saved.Selected = builder.Saved.Shown[0];
        await builder.LoadCommand.ExecuteAsync(null);
        builder.Lines[0].Quantity = 5;
        _dialogs.Confirmations.Enqueue(false);

        await builder.ClearCommand.ExecuteAsync(null);

        Assert.Equal(["Drop the changes to Camp?"], _dialogs.Asked);
        Assert.Equal(5, builder.Lines[0].Quantity);
    }

    [Fact]
    public async Task A_deleted_monster_whose_name_was_not_kept_shows_as_unknown_and_is_saved_as_it_was()
    {
        var encounter = new Encounter { Name = "Old" };
        _encounters.Save(encounter, [new EncounterEntry { EncounterId = encounter.Id, MonsterId = Guid.NewGuid(), MonsterName = "", Quantity = 1 }]);
        EncounterBuilderViewModel builder = await OpenAsync();
        builder.Saved.Selected = builder.Saved.Shown[0];
        await builder.LoadCommand.ExecuteAsync(null);
        AddOne(builder, "Goblin");

        builder.SaveCommand.Execute(null);

        Assert.Equal("Unknown monster (deleted)", builder.Lines[0].Name);
        Assert.Equal("", _encounters.GetEntries(encounter.Id)[0].MonsterName);
    }

    [Fact]
    public async Task A_line_at_the_limit_says_so()
    {
        EncounterBuilderViewModel builder = await OpenAsync();
        Choose(builder, "Goblin");
        builder.AddQuantity = 99;
        for (int add = 0; add < 11; add++)
        {
            builder.AddCommand.Execute(null);
            builder.AddQuantity = 99;
        }

        Assert.Equal(EncounterDraft.MaxQuantity, builder.Lines[0].Quantity);
        Assert.Contains("A line holds at most 999 of a monster.", _notices.Shown);
    }

    public void Dispose() => _services.Dispose();

    private static void Choose(EncounterBuilderViewModel builder, string name) =>
        builder.Picker.Selected = builder.Picker.Monsters.Single(monster => monster.Name == name);

    private static void AddOne(EncounterBuilderViewModel builder, string name)
    {
        Choose(builder, name);
        builder.AddCommand.Execute(null);
    }

    private async Task<EncounterBuilderViewModel> OpenAsync()
    {
        await Navigation.NavigateToAsync<EncounterBuilderViewModel>();
        return Builder;
    }

    private void SaveEncounter(string name, params (Monster Monster, int Quantity)[] lines)
    {
        var encounter = new Encounter { Name = name };
        _encounters.Save(encounter, [.. lines.Select((line, order) => new EncounterEntry
        {
            EncounterId = encounter.Id, MonsterId = line.Monster.Id, MonsterName = line.Monster.Name, Quantity = line.Quantity, SortOrder = order,
        })]);
    }
}
