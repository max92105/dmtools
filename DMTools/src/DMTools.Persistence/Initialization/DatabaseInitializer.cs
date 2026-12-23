using LiteDB;
using Microsoft.Extensions.Logging;

namespace DMTools.Persistence.Initialization;

/// <summary>
/// Prepares the user's database when DM Tools starts.
/// <list type="number">
/// <item>On first launch, creates it: a copy of DM Tools 1.1's database when there is one (Windows), else of the
/// database installed with DM Tools.</item>
/// <item>After an update of DM Tools, applies the migrations it doesn't have yet, after keeping a copy of it
/// (<c>DmToolDatabase.before-update.db</c>). Migrations add data and structure and never overwrite what the user
/// changed (DMTools.Migrations README).</item>
/// </list>
/// </summary>
public sealed partial class DatabaseInitializer(
    DatabaseLocation location,
    DatabaseConnection connection,
    IDatabaseMigrator migrator,
    ILogger<DatabaseInitializer> logger)
{
    private const string BackupSuffix = ".before-update";

    /// <exception cref="IOException">The database could not be created, copied or opened.</exception>
    /// <exception cref="LiteException">The database is damaged or a migration failed.</exception>
    public DatabaseInitializationResult Initialize(CancellationToken cancellationToken = default)
    {
        DatabaseCreation creation = File.Exists(location.DatabasePath) ? DatabaseCreation.AlreadyThere : CreateDatabase();

        int pending = connection.Read(migrator.CountPending);
        if (pending == 0)
        {
            return new DatabaseInitializationResult(creation, 0, BackupPath: null);
        }

        string backupPath = BackUp();
        int applied = connection.Read(database => migrator.ApplyPending(database, cancellationToken));
        LogMigrated(applied, backupPath);
        return new DatabaseInitializationResult(creation, applied, backupPath);
    }

    private DatabaseCreation CreateDatabase()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(location.DatabasePath))!);

        if (location.LegacyDatabasePath is { } legacyPath && File.Exists(legacyPath))
        {
            CopyAsUserDatabase(legacyPath);
            return DatabaseCreation.CopiedFromDmTools11;
        }

        if (File.Exists(location.ShippedDatabasePath))
        {
            CopyAsUserDatabase(location.ShippedDatabasePath);
            return DatabaseCreation.CopiedFromShippedDatabase;
        }

        LogShippedDatabaseMissing(location.ShippedDatabasePath);
        return DatabaseCreation.StartedEmpty;
    }

    private void CopyAsUserDatabase(string sourcePath)
    {
        File.Copy(sourcePath, location.DatabasePath);
        // An installed file can be read only; the user's copy must not be.
        File.SetAttributes(location.DatabasePath, FileAttributes.Normal);
        LogCreated(location.DatabasePath, sourcePath);
    }

    private string BackUp()
    {
        string folder = Path.GetDirectoryName(Path.GetFullPath(location.DatabasePath))!;
        string backupPath = Path.Combine(
            folder, Path.GetFileNameWithoutExtension(location.DatabasePath) + BackupSuffix + Path.GetExtension(location.DatabasePath));
        File.Copy(location.DatabasePath, backupPath, overwrite: true);
        return backupPath;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Database created at {DatabasePath} from {SourcePath}")]
    private partial void LogCreated(string databasePath, string sourcePath);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The database installed with DM Tools is missing ({ShippedDatabasePath}): starting with an empty database")]
    private partial void LogShippedDatabaseMissing(string shippedDatabasePath);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Count} migration(s) applied; copy of the database before them: {BackupPath}")]
    private partial void LogMigrated(int count, string backupPath);
}
