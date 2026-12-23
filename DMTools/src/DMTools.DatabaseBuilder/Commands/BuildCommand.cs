using System.CommandLine;

namespace DMTools.DatabaseBuilder.Commands;

/// <summary><c>build</c>: makes a new database from nothing, by applying every migration.</summary>
internal sealed class BuildCommand : Command
{
    public BuildCommand(ToolContext tool)
        : base("build", "Makes a new database by applying every migration, including the 5e.tools imports.")
    {
        var output = new Option<FileInfo>("--output") { Description = "The new database file.", Required = true };
        Options.Add(output);
        SetAction((parseResult, cancellationToken) =>
        {
            FileInfo file = parseResult.GetRequiredValue(output);
            if (file.Exists)
            {
                ToolLog.DatabaseExists(tool.Logger, file.FullName);
                return Task.FromResult(ExitCodes.Failed);
            }

            file.Directory?.Create();
            int applied = tool.Migrate(file.FullName, cancellationToken);
            ToolLog.Migrated(tool.Logger, applied, file.FullName);
            return Task.FromResult(ExitCodes.Succeeded);
        });
    }
}
