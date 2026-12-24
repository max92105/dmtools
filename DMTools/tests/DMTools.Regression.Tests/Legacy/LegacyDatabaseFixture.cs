using Data.Constants;
using DMTools.Helpers;
using DMTools.TestKit;
using LiteDB;

namespace DMTools.Regression.Tests.Legacy;

/// <summary>A copy of the shipped database, used by the WPF code through DatabaseInfo.DatabasePath.</summary>
public sealed class LegacyDatabaseFixture : IDisposable
{
    private readonly TemporaryFile _database = ShippedDatabase.CreateCopy();

    public LegacyDatabaseFixture()
    {
        DatabaseInfo.DatabasePath = _database.Path;
        StatBlockHelper.Initialize();
    }

    /// <summary>The first monster with this name (several books may share a name).</summary>
    public Guid MonsterId(string name)
    {
        using var database = new LiteDatabase($"Filename={_database.Path};ReadOnly=true");
        return database.GetCollection("monsters").FindOne(Query.EQ("Name", name))["_id"].AsGuid;
    }

    public void Dispose() => _database.Dispose();
}
