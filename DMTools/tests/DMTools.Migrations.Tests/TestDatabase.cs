using DMTools.Migrations.Running;
using DMTools.Persistence;
using DMTools.Persistence.Documents;
using DMTools.TestKit;
using LiteDB;
using Microsoft.Extensions.Logging.Abstractions;

namespace DMTools.Migrations.Tests;

/// <summary>A database file for one test (a copy of the shipped database, or a new empty one) and ways to migrate it.</summary>
internal sealed class TestDatabase : IDisposable
{
    private readonly TemporaryFile _file;

    private TestDatabase(TemporaryFile file)
    {
        _file = file;
        Connection = new DatabaseConnection(file.Path);
    }

    public DatabaseConnection Connection { get; }

    public string Path => _file.Path;

    public static TestDatabase CopyOfShipped() => new(ShippedDatabase.CreateCopy());

    public static TestDatabase CreateEmpty() => new(TemporaryFile.Create(".db"));

    /// <summary>A copy of the database file, deleted with the test database.</summary>
    public static TestDatabase CopyOf(string path) => new(TemporaryFile.CopyOf(path));

    public static MigrationRunner Runner(IEnumerable<Migration> migrations) =>
        new(migrations, TimeProvider.System, NullLogger<MigrationRunner>.Instance);

    /// <summary>Applies the pending migrations shipped with DM Tools, as DM Tools does when it starts.</summary>
    public int MigrateAsDmTools() => Connection.Use(database => Runner(MigrationCatalog.Shipped()).ApplyPending(database, CancellationToken.None));

    /// <summary>Removes the records of these migrations, as if the database had never received them.</summary>
    public void Forget(IEnumerable<long> versions) =>
        Connection.Write(database =>
        {
            foreach (long version in versions)
            {
                database.GetCollection(CollectionNames.AppliedMigrations).DeleteMany(Query.EQ(nameof(MigrationRecord.Version), version));
            }
        });

    public IReadOnlySet<long> AppliedVersions() => Connection.Read(MigrationRunner.AppliedVersions);

    public void Dispose() => _file.Dispose();
}
