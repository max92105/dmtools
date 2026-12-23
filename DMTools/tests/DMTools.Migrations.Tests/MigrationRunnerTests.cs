using DatabaseCreationTool.Migrations;
using DMTools.TestKit;
using LiteDB;

namespace DMTools.Migrations.Tests;

public class MigrationRunnerTests
{
    private const string MigrationsCollection = "_migrations";

    private static readonly IReadOnlyList<LiteDbMigration> AllMigrations = typeof(LiteDbMigration).Assembly.GetTypes()
        .Where(type => type.IsClass && !type.IsAbstract && type.IsSubclassOf(typeof(LiteDbMigration)))
        .Select(type => (LiteDbMigration)Activator.CreateInstance(type)!)
        .OrderBy(migration => migration.Version)
        .ToList();

    [Fact]
    public void Shipped_database_has_every_migration_applied()
    {
        using TemporaryFile database = ShippedDatabase.CreateCopy();
        using var connection = new LiteDatabase(database.Path);

        List<LiteDbMigration> pending = CreateRunner(connection).Pending(skipSourceFiles: false);

        Assert.Empty(pending);
    }

    [Fact]
    public void Applying_the_shippable_migrations_again_changes_nothing()
    {
        using TemporaryFile database = ShippedDatabase.CreateCopy();
        string before = DatabaseSnapshot.Of(database.Path);

        using (var connection = new LiteDatabase(database.Path))
        {
            ForgetMigrations(connection, ShippableVersions());
            CreateRunner(connection).MigrateUp(skipSourceFiles: true);
            Assert.Empty(CreateRunner(connection).Pending(skipSourceFiles: true));
        }

        Assert.Equal(before, DatabaseSnapshot.Of(database.Path));
    }

    [Fact]
    public void Migrations_keep_what_the_user_edited_or_created()
    {
        using TemporaryFile database = ShippedDatabase.CreateCopy();
        using var connection = new LiteDatabase(database.Path);
        BsonDocument editedFeat = EditFirst(connection, "feats", Query.EQ("Source", "Homebrew"));
        BsonDocument editedTrait = EditFirst(connection, "raceTraits", Query.Not("_id", BsonValue.Null));
        var createdFeat = new BsonDocument
        {
            ["_id"] = Guid.NewGuid(),
            ["Name"] = "Feat created by the user",
            ["Source"] = "Homebrew",
            ["Description"] = "Text written in DM Tools.",
        };
        connection.GetCollection("feats").Insert(createdFeat);
        ForgetMigrations(connection, ShippableVersions());

        CreateRunner(connection).MigrateUp(skipSourceFiles: true);

        Assert.Equal(editedFeat, connection.GetCollection("feats").FindById(editedFeat["_id"]));
        Assert.Equal(editedTrait, connection.GetCollection("raceTraits").FindById(editedTrait["_id"]));
        Assert.Equal(createdFeat, connection.GetCollection("feats").FindById(createdFeat["_id"]));
    }

    [Fact]
    public void App_skips_migrations_that_need_source_files_and_leaves_them_unrecorded()
    {
        using TemporaryFile database = ShippedDatabase.CreateCopy();
        LiteDbMigration needsSourceFiles = AllMigrations.Last(migration => migration.NeedsSourceFiles);
        using var connection = new LiteDatabase(database.Path);
        ForgetMigrations(connection, [needsSourceFiles.Version]);

        CreateRunner(connection).MigrateUp(skipSourceFiles: true);

        Assert.Empty(CreateRunner(connection).Pending(skipSourceFiles: true));
        Assert.Contains(CreateRunner(connection).Pending(skipSourceFiles: false), migration => migration.Version == needsSourceFiles.Version);
    }

    private static LiteDbMigrationRunner CreateRunner(LiteDatabase connection)
    {
        var runner = new LiteDbMigrationRunner(connection) { Log = _ => { } };
        runner.LoadMigrations();
        return runner;
    }

    /// <summary>Changes the description of the first matching document, as a user would in DM Tools; returns it.</summary>
    private static BsonDocument EditFirst(LiteDatabase connection, string collection, BsonExpression query)
    {
        ILiteCollection<BsonDocument> documents = connection.GetCollection(collection);
        BsonDocument document = documents.FindOne(query);
        document["Description"] = "Edited by the user in DM Tools.";
        documents.Update(document);
        return document;
    }

    private static List<long> ShippableVersions()
        => AllMigrations.Where(migration => !migration.NeedsSourceFiles).Select(migration => migration.Version).ToList();

    /// <summary>Removes the records of these migrations, as if the database had never received them.</summary>
    private static void ForgetMigrations(LiteDatabase connection, IEnumerable<long> versions)
    {
        ILiteCollection<BsonDocument> records = connection.GetCollection(MigrationsCollection);
        foreach (long version in versions)
        {
            records.DeleteMany(Query.EQ("Version", version));
        }
    }
}
