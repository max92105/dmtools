using DMTools.Domain.Monsters;
using DMTools.Presentation.Monsters;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace DMTools.Presentation.Tests.Monsters;

public sealed class MonsterListViewModelTests
{
    private readonly InMemoryMonsterRepository _monsters = new();
    private readonly FakeTimeProvider _time = new();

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
        using var list = new MonsterListViewModel(_monsters, _time);

        list.OnShown();

        Assert.Equal(["Aboleth", "Goblin", "Goblin Boss"], list.Monsters.Select(monster => monster.Name));
    }

    [Fact]
    public void It_searches_once_typing_pauses()
    {
        using var list = new MonsterListViewModel(_monsters, _time);
        list.OnShown();

        list.SearchText = "gob";
        Assert.Equal(3, list.Monsters.Count);

        _time.Advance(MonsterListViewModel.SearchPause);
        Assert.Equal(["Goblin", "Goblin Boss"], list.Monsters.Select(monster => monster.Name));
    }

    [Fact]
    public void Shown_again_it_lists_the_monsters_as_they_are_now()
    {
        using var list = new MonsterListViewModel(_monsters, _time);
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
}
