using DMTools.Migrations.FiveETools;
using DMTools.Migrations.Running;
using DMTools.TestKit;
using DMTools.TestKit.Databases;
using LiteDB;

namespace DMTools.Migrations.Tests;

/// <summary>The data contract on the shipped database: complete, stable, and respectful of the user's work.</summary>
public sealed class ShippedDatabaseContractTests
{
    private static readonly IReadOnlyList<long> ShippedVersions = [.. MigrationCatalog.Shipped().Select(migration => migration.Version)];

    [Fact]
    public void The_shipped_database_has_every_migration_applied_including_the_build_only_ones()
    {
        using TestDatabase database = TestDatabase.CopyOfShipped();
        IEnumerable<Migration> every = MigrationCatalog.In(typeof(Migration).Assembly, FiveEToolsMigrations.Assembly);

        Assert.Empty(database.Connection.Read(TestDatabase.Runner(every).Pending));
    }

    [Fact]
    public void Applying_the_shipped_migrations_again_changes_nothing()
    {
        using TestDatabase database = TestDatabase.CopyOfShipped();
        string before = DatabaseSnapshot.Of(database.Path);
        database.Forget(ShippedVersions);

        database.MigrateAsDmTools();

        Assert.Equal(0, database.MigrateAsDmTools());
        Assert.Equal(before, DatabaseSnapshot.Of(database.Path));
    }

    [Fact]
    public void Migrations_keep_what_the_user_edited_or_created()
    {
        using TestDatabase database = TestDatabase.CopyOfShipped();
        BsonDocument editedFeat = EditFirst(database, "feats", Query.EQ("Source", "Homebrew"));
        BsonDocument editedTrait = EditFirst(database, "raceTraits", Query.Not("_id", BsonValue.Null));
        var createdFeat = new BsonDocument
        {
            ["_id"] = Guid.NewGuid(),
            ["Name"] = "Feat created by the user",
            ["Source"] = "Homebrew",
            ["Description"] = "Text written in DM Tools.",
        };
        database.Connection.Write(connection => connection.GetCollection("feats").Insert(createdFeat));
        database.Forget(ShippedVersions);

        database.MigrateAsDmTools();

        database.Connection.Read(connection =>
        {
            Assert.Equal(editedFeat, connection.GetCollection("feats").FindById(editedFeat["_id"]));
            Assert.Equal(editedTrait, connection.GetCollection("raceTraits").FindById(editedTrait["_id"]));
            Assert.Equal(createdFeat, connection.GetCollection("feats").FindById(createdFeat["_id"]));
            return true;
        });
    }

    [Fact]
    public void A_user_database_of_the_WPF_app_upgrades_without_losing_what_the_user_wrote()
    {
        using var userDatabase = new DmTools1UserDatabase();
        using TemporaryFile copy = userDatabase.CreateCopy();
        using TestDatabase database = TestDatabase.CopyOf(copy.Path);
        Dictionary<string, string> before = WrittenByTheUser(database);
        database.Forget(ShippedVersions);

        database.MigrateAsDmTools();

        Dictionary<string, string> after = WrittenByTheUser(database);
        Assert.Equal(before.Keys.Order(), after.Keys.Order());
        Assert.Empty(before.Where(document => after[document.Key] != document.Value).Select(document => document.Key + " | " + document.Value + " | " + after[document.Key]));
    }

    /// <summary>
    /// The shipped database records these: a renumbered one would import the books a second time, and one dropped would
    /// pass the other tests unnoticed. They are frozen, whatever their code becomes.
    /// </summary>
    [Fact]
    public void The_build_only_migrations_keep_their_versions_and_descriptions() =>
        Assert.Equal(
        [
            (1536196904L, "Initial import of SRD monsters, characteristics, skills, special abilities and actions"),
            (1794787200L, "Import the 5e.tools bestiary (all sources, with lair actions and copies resolved)"),
            (1794787300L, "Import the 5e.tools items and the DMG loot tables"),
            (1794787400L, "Import the 5e.tools spells and feats, and the DMG treasure tables"),
            (1794787500L, "Import the 5e.tools classes and subclasses"),
            (1794787600L, "Import the missing 5e.tools items (all books, magic variants, mundane item groups)"),
            (1794788000L, "Classes: keep the book layout of their text (headings, sidebars, quotes)"),
        ],
        MigrationCatalog.In(FiveEToolsMigrations.Assembly).OrderBy(migration => migration.Version).Select(migration => (migration.Version, migration.Description)));

    [Fact]
    public void DM_Tools_never_ships_the_build_only_migrations()
    {
        IReadOnlySet<long> buildOnly = MigrationCatalog.In(FiveEToolsMigrations.Assembly).Select(migration => migration.Version).ToHashSet();
        using TestDatabase database = TestDatabase.CreateEmpty();

        database.MigrateAsDmTools();

        Assert.NotEmpty(buildOnly);
        Assert.DoesNotContain(database.AppliedVersions(), buildOnly.Contains);
    }

    /// <summary>The documents the user wrote in the WPF app, as JSON, by collection and id.</summary>
    private static Dictionary<string, string> WrittenByTheUser(TestDatabase database) =>
        database.Connection.Read(connection => DmTools1UserDatabase.WrittenIds()
            .SelectMany(collection => collection.Value.Select(id => (Key: collection.Key + "/" + id.ToString(), Document: connection.GetCollection(collection.Key).FindById(id))))
            .ToDictionary(document => document.Key, document => document.Document is null ? "(deleted)" : JsonSerializer.Serialize(document.Document)));

    /// <summary>Changes the description of the first matching document, as a user would in DM Tools; returns it.</summary>
    private static BsonDocument EditFirst(TestDatabase database, string collection, BsonExpression query)
    {
        BsonDocument? document = null;
        database.Connection.Write(connection =>
        {
            ILiteCollection<BsonDocument> documents = connection.GetCollection(collection);
            document = documents.FindOne(query);
            document["Description"] = "Edited by the user in DM Tools.";
            documents.Update(document);
        });
        return document!;
    }
}
