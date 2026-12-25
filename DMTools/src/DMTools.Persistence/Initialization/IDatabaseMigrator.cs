using LiteDB;

namespace DMTools.Persistence.Initialization;

/// <summary>Applies the migrations a database doesn't have yet (implemented by DMTools.Migrations).</summary>
public interface IDatabaseMigrator
{
    /// <summary>The version of the newest migration this DM Tools has (0 for none).</summary>
    long NewestVersion { get; }

    /// <summary>How many migrations <paramref name="database"/> doesn't have yet.</summary>
    int CountPending(ILiteDatabase database);

    /// <summary>Applies the pending migrations in order; returns how many were applied.</summary>
    /// <param name="database">The database, opened by <see cref="DatabaseConnection"/>.</param>
    /// <param name="cancellationToken">Checked between migrations: a migration is never stopped halfway.</param>
    int ApplyPending(ILiteDatabase database, CancellationToken cancellationToken);
}
