using LiteDB;
using Microsoft.Extensions.Logging;

namespace DMTools.Persistence.Initialization;

/// <summary>
/// Prepares the user's database when DM Tools starts.
/// <list type="number">
/// <item>On first launch, creates it: a copy of an earlier database when there is one
/// (<see cref="DatabaseLocation.FirstCopySourcePath"/>: DM Tools 1.1's, or the user's own for the preview of the new
/// app), else of the database installed with DM Tools.</item>
/// <item>After an update of DM Tools, applies the migrations it doesn't have yet, after keeping a copy of it
/// (<c>DmToolDatabase.before-update.db</c>). Migrations add data and structure and never overwrite what the user
/// changed (DMTools.Migrations README).</item>
/// </list>
/// </summary>
public sealed partial class DatabaseInitializer(
    DatabaseLocation location,
    IDatabaseMigrator migrator,
    ILogger<DatabaseInitializer> logger)
{
    private const string BackupSuffix = ".before-update";

    // The copy taken before an update stays under this name until the update finishes: if it fails, the next launch
    // keeps that first copy instead of replacing it with the half-updated database.
    private const string UnfinishedBackupSuffix = ".before-unfinished-update";

    private readonly DatabaseConnection _connection = new(location);

    /// <exception cref="IOException">The database could not be created, copied or opened.</exception>
    /// <exception cref="LiteException">The database is damaged or a migration failed.</exception>
    public DatabaseInitializationResult Initialize(CancellationToken cancellationToken = default)
    {
        DatabaseCreation creation = File.Exists(location.DatabasePath) ? DatabaseCreation.AlreadyThere : CreateDatabase();

        int pending = _connection.Read(migrator.CountPending);
        if (pending == 0)
        {
            return new DatabaseInitializationResult(creation, 0, BackupPath: null);
        }

        string unfinishedBackupPath = BackupPath(UnfinishedBackupSuffix);
        KeepCopyBeforeUpdate(unfinishedBackupPath);
        int applied = _connection.Use(database => migrator.ApplyPending(database, cancellationToken));
        string backupPath = BackupPath(BackupSuffix);
        File.Move(unfinishedBackupPath, backupPath, overwrite: true);

        LogMigrated(applied, backupPath);
        return new DatabaseInitializationResult(creation, applied, backupPath);
    }

    private DatabaseCreation CreateDatabase()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(location.DatabasePath))!);

        if (location.FirstCopySourcePath is { } earlierPath && File.Exists(earlierPath))
        {
            CopyAsUserDatabase(earlierPath);
            return DatabaseCreation.CopiedFromEarlierDatabase;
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
        // Copied under another name first: a copy cut short is never taken for the user's database at the next launch.
        string partialCopyPath = location.DatabasePath + ".partial";
        File.Copy(sourcePath, partialCopyPath, overwrite: true);
        File.Move(partialCopyPath, location.DatabasePath);
        // An installed file can be read only; the user's copy must not be.
        File.SetAttributes(location.DatabasePath, FileAttributes.Normal);
        LogCreated(location.DatabasePath, sourcePath);
    }

    private void KeepCopyBeforeUpdate(string unfinishedBackupPath)
    {
        if (File.Exists(unfinishedBackupPath))
        {
            LogKeepingUnfinishedBackup(unfinishedBackupPath);
            return;
        }

        File.Copy(location.DatabasePath, unfinishedBackupPath);
    }

    private string BackupPath(string suffix) =>
        Path.Combine(
            Path.GetDirectoryName(Path.GetFullPath(location.DatabasePath))!,
            Path.GetFileNameWithoutExtension(location.DatabasePath) + suffix + Path.GetExtension(location.DatabasePath));

    [LoggerMessage(Level = LogLevel.Information, Message = "Database created at {DatabasePath} from {SourcePath}")]
    private partial void LogCreated(string databasePath, string sourcePath);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The database installed with DM Tools is missing ({ShippedDatabasePath}): starting with an empty database")]
    private partial void LogShippedDatabaseMissing(string shippedDatabasePath);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The last update did not finish: keeping the copy taken before it ({BackupPath})")]
    private partial void LogKeepingUnfinishedBackup(string backupPath);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Count} migration(s) applied; copy of the database before them: {BackupPath}")]
    private partial void LogMigrated(int count, string backupPath);
}
