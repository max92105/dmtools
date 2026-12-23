using Controllers.Controllers;
using Controllers.Factories;
using Data.Constants;
using DMTools.Domain.Combat;
using DMTools.Domain.Monsters;
using DMTools.Persistence.Repositories;
using DMTools.TestKit;

namespace DMTools.Persistence.Tests.Legacy;

/// <summary>
/// Until its screens are replaced, the WPF app reads the same database with its own data code: what the new code
/// writes must read there as before.
/// </summary>
[Collection(UsesDmTools1UserDatabase.Name)]
public sealed class WpfReadsNewDocumentsTests : IDisposable
{
    private readonly TemporaryFile _file = ShippedDatabase.CreateCopy();
    private readonly DatabaseConnection _connection;

    public WpfReadsNewDocumentsTests()
    {
        _connection = new DatabaseConnection(_file.Path);
        DatabaseInfo.DatabasePath = _file.Path;
    }

    [Fact]
    public void A_stat_block_saved_by_the_new_code_opens_in_the_WPF_monster_editor()
    {
        var monster = new Monster { Name = "New Code Ogre", Size = "Large", Type = "Giant", ChallengeRating = 2, HitPoints = 59 };
        new MonsterRepository(_connection).Save(new MonsterStatBlock(monster)
        {
            AbilityScores = [.. Abilities.All.Select(ability => new AbilityScore { MonsterId = monster.Id, AbilityId = ability.Id, Score = 19, SavingThrowBonus = ability == Abilities.Strength ? 6 : 0 })],
            Skills = [new MonsterSkill { MonsterId = monster.Id, SkillId = Skills.Athletics.Id, Bonus = 6 }],
            Actions = [new MonsterAction { MonsterId = monster.Id, Name = "Greatclub", AttackBonus = 6, DamageDice = "2d8" }],
            ArmorClasses = [new ArmorClassEntry { MonsterId = monster.Id, Value = 11, Label = "hide armor" }],
            Speeds = [new MonsterSpeed { MonsterId = monster.Id, Value = 40 }],
        });

        var model = MonsterEditionPageDataController.LoadMonster(monster.Id);

        Assert.Equal(("New Code Ogre", (short)59, (short)11), (model.Monster.Name, model.Monster.HitPoints, model.Monster.ArmorClass));
        Assert.Equal((short)19, model.Strength.Score);
        Assert.Equal((short)6, model.Strength.Save);
        Assert.Equal((short)6, Assert.Single(model.DisplaySkills).Save);
        Assert.Equal("Greatclub", Assert.Single(model.Actions).Name);
        Assert.Equal("hide armor", Assert.Single(model.ArmorClassEntries).Label);
        Assert.Equal((short)40, Assert.Single(model.Speeds).Value);
    }

    [Fact]
    public void A_fight_saved_by_the_new_code_reads_in_the_WPF_initiative_tracker()
    {
        new InitiativeRepository(_connection).Save([new InitiativeEntry { Name = "Ogre", Initiative = 9, IsCurrentTurn = true, IsProne = true }]);

        var entry = Assert.Single(new InitiativeStateFactory().LoadState());

        Assert.True(entry.ItsTurn);
        Assert.True(entry.IsProne);
    }

    public void Dispose() => _file.Dispose();
}
