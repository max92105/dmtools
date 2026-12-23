using System.CommandLine;
using Microsoft.Extensions.Logging;

namespace DMTools.DatabaseBuilder.Commands;

/// <summary>The --database option: the database to work on, by default the shipped database of the repository.</summary>
internal sealed class DatabaseOption : Option<FileInfo?>
{
    public DatabaseOption()
        : base("--database")
    {
        Description = "The database (default: database/DmToolDatabase.db of the repository).";
        DefaultValueFactory = _ => RepositoryDatabase.Find() is { } path ? new FileInfo(path) : null;
    }

    /// <summary>The existing database file given or found, or null after reporting why there is none.</summary>
    public FileInfo? ExistingDatabase(ParseResult parseResult, ILogger logger)
    {
        FileInfo? file = parseResult.GetValue(this);
        if (file is null)
        {
            ToolLog.NoDatabaseGiven(logger);
            return null;
        }

        if (!file.Exists)
        {
            ToolLog.DatabaseMissing(logger, file.FullName);
            return null;
        }

        return file;
    }
}
