using DMTools.Domain.Monsters;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Monsters.Editor;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Tests.Monsters.Editor;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace DMTools.Presentation.Tests.Monsters;

public sealed class MonsterListViewModelTests
{
    private readonly InMemoryMonsterRepository _monsters = new();
    private readonly FakeTimeProvider _time = new();

    private static NavigationService NoNavigation => new(new ServiceCollection().BuildServiceProvider());

    public MonsterListViewModelTests()
    {
        foreach (string name in new[] { "Goblin Boss", "Aboleth", "Goblin" })
        {
            _monsters.Save(new MonsterStatBlock(new Monster { Name = name }));
        }
    }

    [Fact]
    public void Shown_it_lists_every_monster_by_name()
    {
        using var list = new MonsterListViewModel(_monsters, NoNavigation, _time);

        list.OnShown();

        Assert.Equal(["Aboleth", "Goblin", "Goblin Boss"], list.Monsters.Select(monster => monster.Name));
    }

    [Fact]
    public void It_searches_once_typing_pauses()
    {
        using var list = new MonsterListViewModel(_monsters, NoNavigation, _time);
        list.OnShown();

        list.SearchText = "gob";
        Assert.Equal(3, list.Monsters.Count);

        _time.Advance(MonsterListViewModel.SearchPause);
        Assert.Equal(["Goblin", "Goblin Boss"], list.Monsters.Select(monster => monster.Name));
    }

    [Fact]
    public void Shown_again_it_lists_the_monsters_as_they_are_now()
    {
        using var list = new MonsterListViewModel(_monsters, NoNavigation, _time);
        list.OnShown();
        _monsters.Save(new MonsterStatBlock(new Monster { Name = "Zombie" }));

        list.OnShown();

        Assert.Equal(4, list.Monsters.Count);
    }

    [Fact]
    public void A_monster_is_summed_up_in_one_line() =>
        Assert.Equal(
            "Small Humanoid · CR 1/4 · HP 7 · MM",
            MonsterListItem.From(new Monster { Size = "Small", Type = "Humanoid", ChallengeRating = 0.25m, HitPoints = 7, Source = "MM" }).Summary);

    [Fact]
    public async Task A_monster_of_the_list_opens_in_the_editor()
    {
        using var harness = new EditorHarness(_monsters);
        var list = (MonsterListViewModel)harness.Navigation.CurrentPage!;

        await list.OpenCommand.ExecuteAsync(list.Monsters.Single(monster => monster.Name == "Aboleth"));

        Assert.Equal("Aboleth", harness.Editor.Name);
    }

    [Fact]
    public async Task New_monster_opens_an_empty_editor()
    {
        using var harness = new EditorHarness(_monsters);
        var list = (MonsterListViewModel)harness.Navigation.CurrentPage!;

        await list.NewMonsterCommand.ExecuteAsync(null);

        Assert.True(harness.Editor.IsNew);
        Assert.IsType<MonsterEditorViewModel>(harness.Navigation.CurrentPage);
    }
}
