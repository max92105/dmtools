using System.CommandLine;
using DMTools.DatabaseBuilder.Commands;

namespace DMTools.DatabaseBuilder;

/// <summary>Builds the database shipped with DM Tools.</summary>
public static class Program
{
    public static int Main(string[] args)
    {
        using var tool = new ToolContext();
        var root = new RootCommand("Builds the database shipped with DM Tools.")
        {
            new MigrateCommand(tool),
            new BuildCommand(tool),
            new ImportSqliteCommand(tool),
            new CompareCommand(tool),
        };
        return root.Parse(args).Invoke();
    }
}
