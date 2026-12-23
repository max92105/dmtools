using DMTools.Migrations.FiveETools;
using DMTools.Migrations.Running;
using DMTools.TestKit;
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
    public void DM_Tools_never_ships_the_build_only_migrations()
    {
        IReadOnlySet<long> buildOnly = MigrationCatalog.In(FiveEToolsMigrations.Assembly).Select(migration => migration.Version).ToHashSet();
        using TestDatabase database = TestDatabase.CreateEmpty();

        database.MigrateAsDmTools();

        Assert.DoesNotContain(ShippedVersions, buildOnly.Contains);
        Assert.DoesNotContain(database.AppliedVersions(), buildOnly.Contains);
    }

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
