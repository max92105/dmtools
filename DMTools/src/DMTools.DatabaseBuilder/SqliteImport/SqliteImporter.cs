using DMTools.Domain;
using DMTools.Domain.Characters;
using DMTools.Domain.Monsters;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace DMTools.DatabaseBuilder.SqliteImport;

/// <summary>
/// Copies the content of a database of the old, SQLite-based DM Tools: monsters with their ability scores, skills,
/// traits and actions, and player characters. A record already in the LiteDB database (same id) is skipped, and a
/// table that can't be read is reported and skipped, so as much as possible is recovered.
/// </summary>
internal sealed partial class SqliteImporter(string sqlitePath, ILogger logger)
{
    /// <summary>Copies what is missing into <paramref name="database"/>; the SQLite file is closed afterwards (no pooling).</summary>
    public void ImportInto(ILiteDatabase database)
    {
        using var connection = new SqliteConnection(
            new SqliteConnectionStringBuilder { DataSource = sqlitePath, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        connection.Open();
        WarnIfDamaged(connection);

        ImportTable(connection, "Monsters", database.Monsters(), ToMonster);
        ImportTable(connection, "Characteristics", database.AbilityScores(), ToAbilityScore);
        ImportTable(connection, "Skills", database.MonsterSkills(), ToMonsterSkill);
        ImportTable(connection, "SpecialAbilities", database.MonsterTraits(), ToMonsterTrait);
        ImportTable(connection, "Actions", database.MonsterActions(), ToMonsterAction);
        ImportTable(connection, "PlayerCharacters", database.PlayerCharacters(), ToPlayerCharacter);
    }

    private void ImportTable<TEntity>(SqliteConnection connection, string table, ILiteCollection<TEntity> collection, Func<SqliteRow, TEntity> toEntity)
        where TEntity : IEntity
    {
        if (!TableExists(connection, table))
        {
            LogTableMissing(logger, table);
            return;
        }

        try
        {
            (int imported, int skipped) = CopyRows(connection, table, collection, toEntity);
            LogTableImported(logger, table, imported, skipped);
        }
        catch (Exception exception) when (exception is SqliteException or FormatException or InvalidCastException or OverflowException)
        {
            LogTableFailed(logger, table, exception.Message);
        }
    }

    private static (int Imported, int Skipped) CopyRows<TEntity>(SqliteConnection connection, string table, ILiteCollection<TEntity> collection, Func<SqliteRow, TEntity> toEntity)
        where TEntity : IEntity
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM " + QuotedName(table);
        using SqliteDataReader reader = command.ExecuteReader();
        var row = new SqliteRow(reader);
        int imported = 0, skipped = 0;
        while (reader.Read())
        {
            TEntity entity = toEntity(row);
            if (collection.FindById(entity.Id) is not null)
            {
                skipped++;
                continue;
            }

            collection.Insert(entity);
            imported++;
        }

        return (imported, skipped);
    }

    private static bool TableExists(SqliteConnection connection, string table)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = $name";
        command.Parameters.AddWithValue("$name", table);
        return command.ExecuteScalar() is not null;
    }

    private void WarnIfDamaged(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA integrity_check";
        if (command.ExecuteScalar() is string result && result != "ok")
        {
            LogDamaged(logger, result);
        }
    }

    // The table names are this class's constants; quoted all the same.
    private static string QuotedName(string table) => "\"" + table.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

    private static Monster ToMonster(SqliteRow row) => new()
    {
        Id = row.GuidOf("Id"),
        Name = row.TextOf("Name"),
        Size = row.TextOf("Size"),
        Type = row.TextOf("Type"),
        Subtype = row.OptionalTextOf("Subtype"),
        Alignment = row.TextOf("Alignment"),
        ArmorClass = row.IntOf("ArmorClass"),
        HitPoints = row.IntOf("HitPoints"),
        HitDice = row.TextOf("HitDice"),
        Speed = row.TextOf("Speed"),
        DamageVulnerabilities = row.OptionalTextOf("DamageVulnerabilities"),
        DamageResistances = row.OptionalTextOf("DamageResistances"),
        DamageImmunities = row.OptionalTextOf("DamageImmunities"),
        ConditionImmunities = row.OptionalTextOf("ConditionImmunities"),
        Senses = row.TextOf("Senses"),
        Languages = row.TextOf("Languages"),
        ChallengeRating = row.DecimalOf("ChallengeRating"),
    };

    private static AbilityScore ToAbilityScore(SqliteRow row) => new()
    {
        Id = row.GuidOf("Id"),
        MonsterId = row.GuidOf("MonsterId"),
        AbilityId = row.GuidOf("CharacteristicTypeId"),
        Score = row.IntOf("Score"),
        SavingThrowBonus = row.IntOf("Save"),
    };

    private static MonsterSkill ToMonsterSkill(SqliteRow row) => new()
    {
        Id = row.GuidOf("Id"),
        MonsterId = row.GuidOf("MonsterId"),
        SkillId = row.GuidOf("SkillTypeId"),
        Bonus = row.IntOf("Save"),
    };

    private static MonsterTrait ToMonsterTrait(SqliteRow row) => new()
    {
        Id = row.GuidOf("Id"),
        MonsterId = row.GuidOf("MonsterId"),
        Name = row.TextOf("Name"),
        Description = row.TextOf("Description"),
        AttackBonus = row.IntOr("AttackBonus", 0),
    };

    private static MonsterAction ToMonsterAction(SqliteRow row) => new()
    {
        Id = row.GuidOf("Id"),
        MonsterId = row.GuidOf("MonsterId"),
        Name = row.TextOf("Name"),
        Description = row.TextOf("Description"),
        AttackBonus = row.IntOr("AttackBonus", 0),
        DamageDice = row.OptionalTextOf("DamageDice"),
        DamageBonus = row.IntOr("DamageBonus", 0),
        IsLegendary = row.BoolOf("IsLegendary"),
        IsBonus = row.BoolOrFalse("IsBonus"),
        IsReaction = row.BoolOrFalse("IsReaction"),
    };

    private static PlayerCharacter ToPlayerCharacter(SqliteRow row) => new()
    {
        Id = row.GuidOf("Id"),
        Name = row.TextOf("Name"),
        ArmorClass = row.IntOf("ArmorClass"),
        InitiativeBonus = row.IntOr("InitiativeBonus", 0),
        Level = row.IntOr("Level", 1),
    };

    [LoggerMessage(Level = LogLevel.Information, Message = "{Table}: {Imported} imported, {Skipped} already there")]
    private static partial void LogTableImported(ILogger logger, string table, int imported, int skipped);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Table}: no such table, skipped")]
    private static partial void LogTableMissing(ILogger logger, string table);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Table} could not be read and was skipped: {Reason}")]
    private static partial void LogTableFailed(ILogger logger, string table, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The SQLite database is damaged ({Result}): importing as much as possible")]
    private static partial void LogDamaged(ILogger logger, string result);
}
