using System.CommandLine;

namespace DMTools.DatabaseBuilder.Commands;

/// <summary><c>migrate</c>: applies the pending migrations to an existing database.</summary>
internal sealed class MigrateCommand : Command
{
    public MigrateCommand(ToolContext tool)
        : base("migrate", "Applies the migrations the database doesn't have yet, including the 5e.tools imports.")
    {
        var database = new DatabaseOption();
        Options.Add(database);
        SetAction((parseResult, cancellationToken) =>
        {
            FileInfo file = parseResult.GetRequiredValue(database);
            if (!file.Exists)
            {
                ToolLog.DatabaseMissing(tool.Logger, file.FullName);
                return Task.FromResult(ExitCodes.Failed);
            }

            int applied = tool.Migrate(file.FullName, cancellationToken);
            ToolLog.Migrated(tool.Logger, applied, file.FullName);
            return Task.FromResult(ExitCodes.Succeeded);
        });
    }
}
