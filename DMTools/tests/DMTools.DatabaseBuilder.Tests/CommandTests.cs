using DMTools.DatabaseBuilder.Commands;
using DMTools.TestKit;
using LiteDB;

namespace DMTools.DatabaseBuilder.Tests;

/// <summary>The tool's commands, as the shell runs them.</summary>
public sealed class CommandTests
{
    [Fact]
    public void Migrate_on_the_shipped_database_has_nothing_to_apply()
    {
        using TemporaryFile database = ShippedDatabase.CreateCopy();

        Assert.Equal(ExitCodes.Succeeded, Program.Main(["migrate", "--database", database.Path]));
    }

    [Fact]
    public void Migrate_refuses_a_database_that_is_not_there()
    {
        using TemporaryFile missing = TemporaryFile.Create(".db");

        Assert.Equal(ExitCodes.Failed, Program.Main(["migrate", "--database", missing.Path]));
        Assert.False(File.Exists(missing.Path));
    }

    [Fact]
    public void Compare_finds_a_database_the_same_as_its_copy_with_new_ids()
    {
        using TemporaryFile database = ShippedDatabase.CreateCopy();
        using TemporaryFile copy = TemporaryFile.CopyOf(database.Path);
        GiveAMonsterANewId(copy.Path);

        Assert.Equal(ExitCodes.Succeeded, Program.Main(["compare", "--first", database.Path, "--second", copy.Path]));
    }

    [Fact]
    public void Compare_finds_a_changed_text()
    {
        using TemporaryFile database = ShippedDatabase.CreateCopy();
        using TemporaryFile copy = TemporaryFile.CopyOf(database.Path);
        using (var changed = new LiteDatabase(copy.Path))
        {
            ILiteCollection<BsonDocument> feats = changed.GetCollection("feats");
            BsonDocument feat = feats.FindAll().First();
            feat["Description"] = "Changed.";
            feats.Update(feat);
        }

        Assert.Equal(ExitCodes.Failed, Program.Main(["compare", "--first", database.Path, "--second", copy.Path]));
    }

    [Fact]
    public void Compare_finds_an_action_moved_to_another_monster()
    {
        using TemporaryFile database = ShippedDatabase.CreateCopy();
        using TemporaryFile copy = TemporaryFile.CopyOf(database.Path);
        using (var changed = new LiteDatabase(copy.Path))
        {
            ILiteCollection<BsonDocument> actions = changed.GetCollection("actions");
            BsonDocument action = actions.FindAll().First();
            action["MonsterId"] = changed.GetCollection("monsters").FindAll().First(monster => monster["_id"] != action["MonsterId"])["_id"];
            actions.Update(action);
        }

        Assert.Equal(ExitCodes.Failed, Program.Main(["compare", "--first", database.Path, "--second", copy.Path]));
    }

    [Fact]
    public void Compare_fails_on_a_database_that_does_not_exist()
    {
        using TemporaryFile database = ShippedDatabase.CreateCopy();

        Assert.Equal(ExitCodes.Failed, Program.Main(["compare", "--first", database.Path, "--second", database.Path + ".missing"]));
    }

    [Fact]
    public void Build_refuses_to_overwrite_a_database()
    {
        using TemporaryFile database = ShippedDatabase.CreateCopy();

        Assert.Equal(ExitCodes.Failed, Program.Main(["build", "--output", database.Path]));
    }

    [Fact]
    public void Import_refuses_a_target_database_that_is_not_there()
    {
        using var old = new OldSqliteDatabase();
        using TemporaryFile missing = TemporaryFile.Create(".db");

        Assert.Equal(ExitCodes.Failed, Program.Main(["import-sqlite", "--source", old.Path, "--database", missing.Path]));
        Assert.False(File.Exists(missing.Path));
    }

    /// <summary>A monster under a new id, every part of it following, as a new build gives them: the same content.</summary>
    private static void GiveAMonsterANewId(string path)
    {
        using var database = new LiteDatabase(path);
        ILiteCollection<BsonDocument> monsters = database.GetCollection("monsters");
        BsonDocument monster = monsters.FindAll().First();
        BsonValue oldId = monster["_id"];
        var newId = new BsonValue(Guid.NewGuid());
        monsters.Delete(oldId);
        monster["_id"] = newId;
        monsters.Insert(monster);
        foreach (string name in database.GetCollectionNames())
        {
            ILiteCollection<BsonDocument> parts = database.GetCollection(name);
            foreach (BsonDocument part in parts.Find(Query.EQ("MonsterId", oldId)).ToList())
            {
                part["MonsterId"] = newId;
                parts.Update(part);
            }
        }
    }
}
