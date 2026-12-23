using DMTools.DatabaseBuilder.Commands;
using DMTools.TestKit;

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
}
