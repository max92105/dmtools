using DMTools.Persistence.Initialization;
using LiteDB;
using Microsoft.Extensions.Logging;

namespace DMTools.Migrations.Running;

/// <summary>
/// Applies the migrations a database doesn't have yet, in version order, each in one transaction with its record in
/// the "_migrations" collection.
/// </summary>
public sealed partial class MigrationRunner : IDatabaseMigrator
{
    private const string AppliedMigrationsCollection = "_migrations";

    private readonly IReadOnlyList<Migration> _migrations;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MigrationRunner> _logger;

    /// <exception cref="ArgumentException">Two migrations have the same version.</exception>
    public MigrationRunner(IEnumerable<Migration> migrations, TimeProvider timeProvider, ILogger<MigrationRunner> logger)
    {
        _migrations = [.. migrations.OrderBy(migration => migration.Version)];
        _timeProvider = timeProvider;
        _logger = logger;
        EnsureVersionsAreUnique(_migrations);
    }

    /// <summary>The versions recorded in <paramref name="database"/>.</summary>
    public static IReadOnlySet<long> AppliedVersions(ILiteDatabase database) =>
        database.GetCollection<MigrationRecord>(AppliedMigrationsCollection).FindAll().Select(record => record.Version).ToHashSet();

    /// <summary>The migrations <paramref name="database"/> doesn't have yet, in version order.</summary>
    public IReadOnlyList<Migration> Pending(ILiteDatabase database)
    {
        IReadOnlySet<long> applied = AppliedVersions(database);
        return [.. _migrations.Where(migration => !applied.Contains(migration.Version))];
    }

    public int CountPending(ILiteDatabase database) => Pending(database).Count;

    public int ApplyPending(ILiteDatabase database, CancellationToken cancellationToken)
    {
        IReadOnlyList<Migration> pending = Pending(database);
        foreach (Migration migration in pending)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Apply(database, migration);
        }

        return pending.Count;
    }

    private void Apply(ILiteDatabase database, Migration migration)
    {
        LogApplying(migration.Version, migration.Description);
        database.BeginTrans();
        try
        {
            migration.Up(database, _logger);
            Record(database, migration);
            database.Commit();
        }
        catch
        {
            database.Rollback();
            throw;
        }
    }

    private void Record(ILiteDatabase database, Migration migration) =>
        database.GetCollection<MigrationRecord>(AppliedMigrationsCollection).Insert(new MigrationRecord
        {
            Version = migration.Version,
            Description = migration.Description,
            AppliedOn = _timeProvider.GetUtcNow().UtcDateTime,
        });

    private static void EnsureVersionsAreUnique(IReadOnlyList<Migration> migrations)
    {
        long[] repeated = [.. migrations.GroupBy(migration => migration.Version).Where(group => group.Count() > 1).Select(group => group.Key)];
        if (repeated.Length > 0)
        {
            throw new ArgumentException($"Several migrations have the version {string.Join(", ", repeated)}.", nameof(migrations));
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Migration {Version}: {Description}")]
    private partial void LogApplying(long version, string description);
}
