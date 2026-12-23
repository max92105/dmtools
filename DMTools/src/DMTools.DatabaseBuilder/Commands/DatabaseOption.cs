using System.CommandLine;

namespace DMTools.DatabaseBuilder.Commands;

/// <summary>The --database option: the database to work on, by default the shipped database of the repository.</summary>
internal sealed class DatabaseOption : Option<FileInfo>
{
    public DatabaseOption()
        : base("--database")
    {
        Description = "The database (default: database/DmToolDatabase.db of the repository).";
        DefaultValueFactory = _ => RepositoryDatabase.Find() is { } path
            ? new FileInfo(path)
            : throw new InvalidOperationException("The repository's database was not found: give --database.");
    }
}
