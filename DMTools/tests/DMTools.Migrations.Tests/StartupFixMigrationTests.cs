using DMTools.Domain;
using DMTools.Domain.Monsters;
using DMTools.Migrations.Migrations;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Extensions.Logging.Abstractions;

namespace DMTools.Migrations.Tests;

/// <summary>The fixes DM Tools 1.x ran at every start, now migrations run once.</summary>
public sealed class StartupFixMigrationTests : IDisposable
{
    private readonly TestDatabase _database = TestDatabase.CreateEmpty();

    [Fact]
    public void An_old_monster_gets_its_statistics_from_its_text_fields()
    {
        var monster = new Monster
        {
            Name = "Old Drake",
            ArmorClass = 13,
            ChallengeRating = 5,
            Speed = "30 ft., fly 60 ft.",
            Senses = "darkvision 60 ft., passive Perception 10",
            DamageResistances = "fire",
            DamageImmunities = "poison",
        };
        Insert(monster);

        Apply(new StructureOldMonsterStatistics());

        _database.Connection.Read(database =>
        {
            Assert.Equal(13, Assert.Single(database.ArmorClassEntries().FindAll()).Value);
            Assert.Equal([SpeedTypes.Walk, SpeedTypes.Fly], database.MonsterSpeeds().FindAll().OrderBy(speed => speed.SortOrder).Select(speed => speed.SpeedType));
            Assert.Equal([SenseTypes.Darkvision, SenseTypes.PassivePerception], database.MonsterSenses().FindAll().OrderBy(sense => sense.SortOrder).Select(sense => sense.SenseType));
            List<DamageModifier> modifiers = [.. database.DamageModifiers().FindAll().OrderBy(modifier => modifier.SortOrder)];
            Assert.Equal(("Fire", DamageModifierTypes.Resistance, 2, 6), (modifiers[0].DamageType, modifiers[0].ModifierType, modifiers[0].DiceCount, modifiers[0].DiceSize));
            Assert.Equal(("Poison", DamageModifierTypes.Immunity, 0, 0), (modifiers[1].DamageType, modifiers[1].ModifierType, modifiers[1].DiceCount, modifiers[1].DiceSize));
            return true;
        });
    }

    [Fact]
    public void A_kind_of_statistic_the_monster_already_has_is_left_as_it_is()
    {
        var monster = new Monster { Name = "Edited Drake", Speed = "30 ft., fly 60 ft." };
        Insert(monster);
        _database.Connection.Write(database => database.MonsterSpeeds().Insert(new MonsterSpeed { MonsterId = monster.Id, Value = 40 }));

        Apply(new StructureOldMonsterStatistics());

        Assert.Equal(40, _database.Connection.Read(database => Assert.Single(database.MonsterSpeeds().FindAll()).Value));
    }

    [Fact]
    public void The_backfill_can_complete_only_some_monsters()
    {
        var imported = new Monster { Name = "Imported", Speed = "30 ft." };
        var other = new Monster { Name = "Other", Speed = "40 ft." };
        Insert(imported, other);

        int completed = _database.Connection.Read(database => MonsterStatisticsBackfill.Apply(database, [imported.Id]));

        Assert.Equal(1, completed);
        Assert.Equal(imported.Id, _database.Connection.Read(database => Assert.Single(database.MonsterSpeeds().FindAll()).MonsterId));
    }

    [Fact]
    public void A_monster_takes_the_armor_class_of_its_first_entry_and_nothing_else_changes()
    {
        var monster = new Monster { Name = "Knight", ArmorClass = 10, Languages = "Common" };
        Insert(monster);
        _database.Connection.Write(database => database.ArmorClassEntries().Insert(
        [
            new ArmorClassEntry { MonsterId = monster.Id, Value = 20, SortOrder = 1 },
            new ArmorClassEntry { MonsterId = monster.Id, Value = 18, SortOrder = 0 },
        ]));
        BsonDocument before = MonsterDocument(monster.Id);

        Apply(new MainArmorClassFromFirstEntry());

        BsonDocument after = MonsterDocument(monster.Id);
        Assert.Equal(18, after["ArmorClass"].AsInt32);
        after["ArmorClass"] = before["ArmorClass"];
        Assert.Equal(before, after);
    }

    [Fact]
    public void Monster_types_are_written_as_in_the_lists_which_start_with_the_books_types()
    {
        var beast = new Monster { Name = "Wolf", Type = "beast", Subtype = "" };
        var strange = new Monster { Name = "Thing", Type = "Eldritch" };
        Insert(beast, strange);

        Apply(new CanonicalMonsterTypeCasing());

        _database.Connection.Read(database =>
        {
            Assert.Equal(MonsterTypes.Defaults.Count, database.MonsterTypes().Count());
            Assert.Equal("Beast", database.Monsters().FindById(beast.Id).Type);
            Assert.Equal("Eldritch", database.Monsters().FindById(strange.Id).Type);
            return true;
        });
    }

    [Fact]
    public void Type_names_that_differ_only_by_case_do_not_stop_the_migration()
    {
        _database.Connection.Write(database => database.MonsterTypes().Insert([new LookupEntry { Name = "Fey" }, new LookupEntry { Name = "fey" }]));
        var pixie = new Monster { Name = "Pixie", Type = "FEY" };
        Insert(pixie);

        Apply(new CanonicalMonsterTypeCasing());

        Assert.Equal("Fey", _database.Connection.Read(database => database.Monsters().FindById(pixie.Id).Type));
    }

    public void Dispose() => _database.Dispose();

    private void Insert(params Monster[] monsters) => _database.Connection.Write(database => database.Monsters().Insert(monsters));

    private void Apply(Migration migration) => _database.Connection.Write(database => migration.Up(database, NullLogger.Instance));

    private BsonDocument MonsterDocument(Guid monsterId) =>
        _database.Connection.Read(database => database.GetCollection(database.Monsters().Name).FindById(monsterId));
}
