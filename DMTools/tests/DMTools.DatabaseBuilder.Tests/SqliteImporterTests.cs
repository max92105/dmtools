using DMTools.DatabaseBuilder.SqliteImport;
using DMTools.Domain.Monsters;
using DMTools.Persistence;
using DMTools.Persistence.Documents;
using DMTools.TestKit;
using Microsoft.Extensions.Logging.Abstractions;

namespace DMTools.DatabaseBuilder.Tests;

public sealed class SqliteImporterTests : IDisposable
{
    private static readonly Guid GoblinId = Guid.NewGuid();

    private readonly TemporaryFile _liteDatabase = TemporaryFile.Create(".db");
    private readonly DatabaseConnection _connection;

    public SqliteImporterTests() => _connection = new DatabaseConnection(_liteDatabase.Path);

    [Fact]
    public void Monsters_and_their_parts_are_copied_with_their_ids()
    {
        using var old = new OldSqliteDatabase();
        old.Execute(GoblinRows());

        Import(old);

        _connection.Read(database =>
        {
            Monster goblin = database.Monsters().FindById(GoblinId);
            Assert.Equal(("Goblin", "", 0.25m, "30 ft."), (goblin.Name, goblin.Subtype, goblin.ChallengeRating, goblin.Speed));
            Assert.Equal(14, Assert.Single(database.AbilityScores().FindAll()).Score);
            Assert.Equal(6, Assert.Single(database.MonsterSkills().FindAll()).Bonus);
            Assert.Equal("Nimble Escape", Assert.Single(database.MonsterTraits().FindAll()).Name);
            MonsterAction scimitar = Assert.Single(database.MonsterActions().FindAll());
            Assert.Equal(("Scimitar", 4, true), (scimitar.Name, scimitar.AttackBonus, scimitar.IsBonus));
            Assert.Equal("Aria", Assert.Single(database.PlayerCharacters().FindAll()).Name);
            return true;
        });
    }

    [Fact]
    public void A_record_already_there_is_skipped()
    {
        using var old = new OldSqliteDatabase();
        old.Execute(GoblinRows());
        Import(old);

        Import(old);

        Assert.Equal(1, _connection.Read(database => database.Monsters().Count()));
    }

    [Fact]
    public void An_older_database_without_player_characters_or_action_flags_still_imports()
    {
        using var old = new OldSqliteDatabase(withPlayerCharacters: false, withBonusAndReactionColumns: false);
        old.Execute(GoblinRows()[..^2]);
        old.Execute($"INSERT INTO Actions VALUES ('{Guid.NewGuid()}', '{GoblinId}', 'Scimitar', 'Slash.', 4, '1d6', 2, 0)");

        Import(old);

        Assert.False(_connection.Read(database => Assert.Single(database.MonsterActions().FindAll()).IsBonus));
        Assert.Equal(0, _connection.Read(database => database.PlayerCharacters().Count()));
    }

    [Fact]
    public void A_table_that_cannot_be_read_is_skipped_and_the_others_are_imported()
    {
        using var old = new OldSqliteDatabase();
        old.Execute(GoblinRows());
        old.Execute("INSERT INTO Skills VALUES ('not a guid', 'nor this', 'x', 1)");

        Import(old);

        Assert.Equal(1, _connection.Read(database => database.Monsters().Count()));
        Assert.Equal("Nimble Escape", _connection.Read(database => Assert.Single(database.MonsterTraits().FindAll()).Name));
    }

    public void Dispose() => _liteDatabase.Dispose();

    private void Import(OldSqliteDatabase old) =>
        _connection.Write(new SqliteImporter(old.Path, NullLogger.Instance).ImportInto);

    private static string[] GoblinRows() =>
    [
        $"INSERT INTO Monsters VALUES ('{GoblinId}', 'Goblin', 'Small', 'Humanoid', NULL, 'Neutral Evil', 15, 7, '2d6', '30 ft.', NULL, NULL, NULL, NULL, 'darkvision 60 ft.', 'Common, Goblin', 0.25)",
        $"INSERT INTO Characteristics VALUES ('{Guid.NewGuid()}', '{GoblinId}', '{Abilities.Dexterity.Id}', 14, 0)",
        $"INSERT INTO Skills VALUES ('{Guid.NewGuid()}', '{GoblinId}', '{Skills.Stealth.Id}', 6)",
        $"INSERT INTO SpecialAbilities VALUES ('{Guid.NewGuid()}', '{GoblinId}', 'Nimble Escape', 'Disengage or Hide.', NULL)",
        $"INSERT INTO Actions VALUES ('{Guid.NewGuid()}', '{GoblinId}', 'Scimitar', 'Slash.', 4, '1d6', 2, 0, 1, 0)",
        $"INSERT INTO PlayerCharacters VALUES ('{Guid.NewGuid()}', 'Aria', 14, 2, 5)",
    ];
}
