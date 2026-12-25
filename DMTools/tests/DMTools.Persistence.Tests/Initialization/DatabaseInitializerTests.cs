using DMTools.Persistence.Initialization;
using DMTools.TestKit;
using LiteDB;
using Microsoft.Extensions.Logging.Abstractions;

namespace DMTools.Persistence.Tests.Initialization;

public sealed class DatabaseInitializerTests : IDisposable
{
    private readonly TemporaryFolder _folder = TemporaryFolder.Create();
    private readonly FakeMigrator _migrator = new();

    [Fact]
    public void First_launch_copies_the_shipped_database()
    {
        DatabaseLocation location = Location(withShippedDatabase: true);

        DatabaseInitializationResult result = Initialize(location);

        Assert.Equal(DatabaseCreation.CopiedFromShippedDatabase, result.Creation);
        Assert.Equal("shipped", OriginOf(location.DatabasePath));
    }

    [Fact]
    public void The_copy_is_writable_even_when_the_installed_file_is_read_only()
    {
        DatabaseLocation location = Location(withShippedDatabase: true);
        File.SetAttributes(location.ShippedDatabasePath, FileAttributes.ReadOnly);

        Initialize(location);

        Assert.False(File.GetAttributes(location.DatabasePath).HasFlag(FileAttributes.ReadOnly));
        File.SetAttributes(location.ShippedDatabasePath, FileAttributes.Normal);
    }

    [Fact]
    public void First_launch_prefers_the_database_of_DM_Tools_1_1()
    {
        DatabaseLocation location = Location(withShippedDatabase: true, withLegacyDatabase: true);

        Assert.Equal(DatabaseCreation.CopiedFromEarlierDatabase, Initialize(location).Creation);
        Assert.Equal("legacy", OriginOf(location.DatabasePath));
    }

    [Fact]
    public void Without_the_shipped_database_DM_Tools_starts_empty()
    {
        DatabaseInitializationResult result = Initialize(Location(withShippedDatabase: false));

        Assert.Equal(DatabaseCreation.StartedEmpty, result.Creation);
    }

    [Fact]
    public void A_database_a_newer_DM_Tools_updated_is_refused_and_left_as_it_is()
    {
        DatabaseLocation location = Location(withShippedDatabase: true);
        _migrator.NewestVersion = 20;
        Initialize(location);
        DateTime written = File.GetLastWriteTimeUtc(location.DatabasePath);
        _migrator.NewestVersion = 10;
        _migrator.Pending = 1;

        NewerDatabaseException refused = Assert.Throws<NewerDatabaseException>(() => Initialize(location));

        Assert.Contains(location.DatabasePath, refused.Message, StringComparison.Ordinal);
        Assert.False(new DatabaseConnection(location.DatabasePath).Read(FakeMigrator.WasApplied));
        Assert.Equal(written, File.GetLastWriteTimeUtc(location.DatabasePath));
    }

    [Fact]
    public void The_app_marks_the_database_and_the_same_or_a_newer_app_opens_it()
    {
        DatabaseLocation location = Location(withShippedDatabase: true);
        Initialize(location);
        Assert.Equal(10, new DatabaseConnection(location.DatabasePath).Read(database => database.GetCollection("_dmtools").FindById("newestMigration")["Version"].AsInt64));

        _migrator.NewestVersion = 30;
        Initialize(location);

        Assert.Equal(30, new DatabaseConnection(location.DatabasePath).Read(database => database.GetCollection("_dmtools").FindById("newestMigration")["Version"].AsInt64));
    }

    [Fact]
    public void An_existing_database_with_nothing_new_is_left_as_it_is()
    {
        DatabaseLocation location = Location(withShippedDatabase: true);
        Initialize(location);

        DatabaseInitializationResult result = Initialize(location);

        Assert.Equal(new DatabaseInitializationResult(DatabaseCreation.AlreadyThere, 0, null), result);
        Assert.False(File.Exists(BackupPathOf(location)));
    }

    [Fact]
    public void New_migrations_are_applied_after_a_copy_of_the_database_is_kept()
    {
        DatabaseLocation location = Location(withShippedDatabase: true);
        Initialize(location);
        _migrator.Pending = 2;

        DatabaseInitializationResult result = Initialize(location);

        Assert.Equal(2, result.MigrationsApplied);
        Assert.Equal(BackupPathOf(location), result.BackupPath);
        Assert.False(new DatabaseConnection(result.BackupPath!).Read(FakeMigrator.WasApplied));
        Assert.True(new DatabaseConnection(location.DatabasePath).Read(FakeMigrator.WasApplied));
    }

    [Fact]
    public void After_a_failed_update_the_copy_from_before_it_is_kept_until_an_update_finishes()
    {
        DatabaseLocation location = Location(withShippedDatabase: true);
        Initialize(location);
        _migrator.Pending = 1;
        _migrator.FailsAfterMarking = true;

        Assert.Throws<InvalidOperationException>(() => Initialize(location));
        Assert.Throws<InvalidOperationException>(() => Initialize(location));
        _migrator.FailsAfterMarking = false;
        DatabaseInitializationResult result = Initialize(location);

        Assert.Equal(BackupPathOf(location), result.BackupPath);
        Assert.False(new DatabaseConnection(result.BackupPath!).Read(FakeMigrator.WasApplied));
        Assert.Equal("shipped", OriginOf(result.BackupPath!));
    }

    public void Dispose() => _folder.Dispose();

    private static string OriginOf(string databasePath) =>
        new DatabaseConnection(databasePath).Read(database => database.GetCollection("origin").FindAll().Single()["Name"].AsString);

    private static string BackupPathOf(DatabaseLocation location) =>
        Path.Combine(Path.GetDirectoryName(location.DatabasePath)!, "DmToolDatabase.before-update.db");

    private DatabaseInitializationResult Initialize(DatabaseLocation location) =>
        new DatabaseInitializer(location, _migrator, NullLogger<DatabaseInitializer>.Instance).Initialize();

    private DatabaseLocation Location(bool withShippedDatabase, bool withLegacyDatabase = false)
    {
        var location = new DatabaseLocation(
            _folder.Combine("user/DmToolDatabase.db"),
            _folder.Combine("program/Database/DmToolDatabase.db"),
            _folder.Combine("legacy/DmToolDatabase.db"));
        if (withShippedDatabase)
        {
            CreateDatabase(location.ShippedDatabasePath, "shipped");
        }

        if (withLegacyDatabase)
        {
            CreateDatabase(location.FirstCopySourcePath!, "legacy");
        }

        return location;
    }

    private static void CreateDatabase(string path, string marker)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        new DatabaseConnection(path).Write(database => database.GetCollection("origin").Insert(new BsonDocument { ["Name"] = marker }));
    }

    /// <summary>
    /// Has as many pending migrations as told; applying them leaves a mark in the database (outside any transaction,
    /// like a migration that failed halfway when told to fail).
    /// </summary>
    private sealed class FakeMigrator : IDatabaseMigrator
    {
        private const string MarkCollection = "fake_migrations";

        public int Pending { get; set; }

        public bool FailsAfterMarking { get; set; }

        public static bool WasApplied(ILiteDatabase database) => database.CollectionExists(MarkCollection);

        public long NewestVersion { get; set; } = 10;

        public int CountPending(ILiteDatabase database) => WasApplied(database) ? 0 : Pending;

        public int ApplyPending(ILiteDatabase database, CancellationToken cancellationToken)
        {
            if (FailsAfterMarking)
            {
                database.GetCollection("half_updated").Insert(new BsonDocument { ["Step"] = 1 });
                throw new InvalidOperationException("The update failed halfway.");
            }

            database.GetCollection(MarkCollection).Insert(new BsonDocument { ["Applied"] = Pending });
            return Pending;
        }
    }
}
