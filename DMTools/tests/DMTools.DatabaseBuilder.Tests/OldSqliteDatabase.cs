using DMTools.TestKit;
using Microsoft.Data.Sqlite;

namespace DMTools.DatabaseBuilder.Tests;

/// <summary>A small database of the old SQLite-based DM Tools, with its table layout, for one test.</summary>
internal sealed class OldSqliteDatabase : IDisposable
{
    private readonly TemporaryFile _file = TemporaryFile.Create(".sqlite");

    public OldSqliteDatabase(bool withPlayerCharacters = true, bool withBonusAndReactionColumns = true)
    {
        string actionFlags = withBonusAndReactionColumns ? ", IsBonus INTEGER, IsReaction INTEGER" : "";
        Execute(
            "CREATE TABLE Monsters (Id TEXT, Name TEXT, Size TEXT, Type TEXT, Subtype TEXT, Alignment TEXT, ArmorClass INTEGER, " +
            "HitPoints INTEGER, HitDice TEXT, Speed TEXT, DamageVulnerabilities TEXT, DamageResistances TEXT, DamageImmunities TEXT, " +
            "ConditionImmunities TEXT, Senses TEXT, Languages TEXT, ChallengeRating REAL)",
            "CREATE TABLE Characteristics (Id TEXT, MonsterId TEXT, CharacteristicTypeId TEXT, Score INTEGER, Save INTEGER)",
            "CREATE TABLE Skills (Id TEXT, MonsterId TEXT, SkillTypeId TEXT, Save INTEGER)",
            "CREATE TABLE SpecialAbilities (Id TEXT, MonsterId TEXT, Name TEXT, Description TEXT, AttackBonus INTEGER)",
            $"CREATE TABLE Actions (Id TEXT, MonsterId TEXT, Name TEXT, Description TEXT, AttackBonus INTEGER, DamageDice TEXT, DamageBonus INTEGER, IsLegendary INTEGER{actionFlags})");
        if (withPlayerCharacters)
        {
            Execute("CREATE TABLE PlayerCharacters (Id TEXT, Name TEXT, ArmorClass INTEGER, InitiativeBonus INTEGER, Level INTEGER)");
        }
    }

    public string Path => _file.Path;

    public void Execute(params string[] statements)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = _file.Path, Pooling = false }.ToString());
        connection.Open();
        foreach (string statement in statements)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = statement;
            command.ExecuteNonQuery();
        }
    }

    public void Dispose() => _file.Dispose();
}
