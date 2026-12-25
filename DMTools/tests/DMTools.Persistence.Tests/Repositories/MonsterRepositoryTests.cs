using DMTools.Domain.Monsters;
using DMTools.Persistence.Documents;
using DMTools.Persistence.Repositories;

namespace DMTools.Persistence.Tests.Repositories;

public sealed class MonsterRepositoryTests : IDisposable
{
    private readonly TemporaryDatabase _database = TemporaryDatabase.CreateEmpty();
    private readonly MonsterRepository _repository;

    public MonsterRepositoryTests() => _repository = new MonsterRepository(_database.Connection);

    [Fact]
    public void A_saved_stat_block_reads_back_whole()
    {
        MonsterStatBlock saved = Goblin();
        _repository.Save(saved);

        MonsterStatBlock read = _repository.FindStatBlock(saved.Monster.Id)!;

        Assert.Equal("Goblin", read.Monster.Name);
        Assert.Equal(saved.AllParts().Select(part => part.Id).Order(), read.AllParts().Select(part => part.Id).Order());
    }

    [Fact]
    public void Saving_again_deletes_the_parts_no_longer_in_the_stat_block()
    {
        MonsterStatBlock goblin = Goblin();
        _repository.Save(goblin);

        _repository.Save(goblin with { Actions = [goblin.Actions[0]] });

        Assert.Single(_repository.FindStatBlock(goblin.Monster.Id)!.Actions);
    }

    [Fact]
    public void Multiattack_comes_first_and_the_lists_keep_their_order()
    {
        MonsterStatBlock goblin = Goblin();
        _repository.Save(goblin);

        MonsterStatBlock read = _repository.FindStatBlock(goblin.Monster.Id)!;

        Assert.Equal(["Multiattack", "Scimitar", "Shortbow"], read.Actions.Select(action => action.Name));
        Assert.Equal([0, 1, 2], read.Actions.Select(action => action.SortOrder));
    }

    [Fact]
    public void The_monster_takes_the_armor_class_of_its_first_entry()
    {
        MonsterStatBlock goblin = Goblin();
        _repository.Save(goblin);

        Assert.Equal(15, _repository.FindStatBlock(goblin.Monster.Id)!.Monster.ArmorClass);
    }

    [Fact]
    public void A_part_of_another_monster_is_refused()
    {
        MonsterStatBlock goblin = Goblin();
        MonsterStatBlock withStrangeTrait = goblin with { Traits = [new MonsterTrait { MonsterId = Guid.NewGuid() }] };

        Assert.Throws<ArgumentException>(() => _repository.Save(withStrangeTrait));
    }

    [Fact]
    public void Deleting_a_monster_deletes_its_parts()
    {
        MonsterStatBlock goblin = Goblin();
        _repository.Save(goblin);

        _repository.Delete(goblin.Monster.Id);

        Assert.Null(_repository.FindStatBlock(goblin.Monster.Id));
        Assert.Equal(0, _database.Connection.Read(database => database.MonsterActions().Count()));
    }

    [Fact]
    public void Search_finds_names_containing_the_text_whatever_the_case()
    {
        _repository.Save(Goblin());
        _repository.Save(new MonsterStatBlock(new Monster { Name = "Hobgoblin" }));
        _repository.Save(new MonsterStatBlock(new Monster { Name = "Orc" }));

        Assert.Equal(["Goblin", "Hobgoblin"], _repository.SearchByName("GOB").Select(monster => monster.Name));
    }

    [Fact]
    public void A_number_too_large_for_a_monster_archive_is_refused_and_nothing_is_saved()
    {
        MonsterStatBlock goblin = Goblin();
        goblin.Monster.HitPoints = 40_000;

        var exception = Assert.Throws<ArgumentException>(() => _repository.Save(goblin));

        Assert.Contains("hit points (40000)", exception.Message, StringComparison.Ordinal);
        Assert.Null(_repository.FindStatBlock(goblin.Monster.Id));
    }

    [Fact]
    public void Saving_several_stat_blocks_saves_all_or_none()
    {
        MonsterStatBlock goblin = Goblin();
        MonsterStatBlock huge = Goblin();
        huge.Monster.HitPoints = 40_000;

        Assert.Throws<ArgumentException>(() => _repository.SaveAll([goblin, huge]));

        Assert.Null(_repository.FindStatBlock(goblin.Monster.Id));
    }

    [Fact]
    public void The_libraries_give_every_part_with_its_monster_by_monster_and_name()
    {
        MonsterStatBlock goblin = Goblin();
        MonsterStatBlock bugbear = Goblin();
        bugbear.Monster.Name = "Bugbear";
        bugbear = bugbear with { Traits = [new MonsterTrait { MonsterId = bugbear.Monster.Id, Name = "Brute" }] };
        _repository.SaveAll([goblin, bugbear]);

        Assert.Equal(
            ["Bugbear: Multiattack", "Bugbear: Scimitar", "Bugbear: Shortbow", "Goblin: Multiattack", "Goblin: Scimitar", "Goblin: Shortbow"],
            _repository.GetActionLibrary().Select(entry => entry.MonsterName + ": " + entry.Part.Name));
        Assert.Equal(["Bugbear: Brute"], _repository.GetTraitLibrary().Select(entry => entry.MonsterName + ": " + entry.Part.Name));
    }

    public void Dispose() => _database.Dispose();

    private static MonsterStatBlock Goblin()
    {
        var monster = new Monster { Name = "Goblin" };
        return new MonsterStatBlock(monster)
        {
            AbilityScores = [.. Abilities.All.Select(ability => new AbilityScore { MonsterId = monster.Id, AbilityId = ability.Id })],
            Skills = [new MonsterSkill { MonsterId = monster.Id, SkillId = Skills.Stealth.Id, Bonus = 6 }],
            Actions =
            [
                new MonsterAction { MonsterId = monster.Id, Name = "Scimitar" },
                new MonsterAction { MonsterId = monster.Id, Name = "Multiattack" },
                new MonsterAction { MonsterId = monster.Id, Name = "Shortbow" },
            ],
            ArmorClasses = [new ArmorClassEntry { MonsterId = monster.Id, Value = 15, Label = "leather armor, shield" }],
            Speeds = [new MonsterSpeed { MonsterId = monster.Id, Value = 30 }],
        };
    }
}
