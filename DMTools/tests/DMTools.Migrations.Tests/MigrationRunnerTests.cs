using DMTools.Migrations.Running;
using LiteDB;
using Microsoft.Extensions.Logging;

namespace DMTools.Migrations.Tests;

public sealed class MigrationRunnerTests : IDisposable
{
    private readonly TestDatabase _database = TestDatabase.CreateEmpty();

    [Fact]
    public void Migrations_are_applied_in_version_order_and_recorded()
    {
        var order = new List<long>();
        MigrationRunner runner = TestDatabase.Runner([new RecordingMigration(3, order), new RecordingMigration(1, order), new RecordingMigration(2, order)]);

        int applied = _database.Connection.Use(database => runner.ApplyPending(database, CancellationToken.None));

        Assert.Equal(3, applied);
        Assert.Equal([1, 2, 3], order);
        Assert.Equal([1, 2, 3], _database.AppliedVersions().Order());
    }

    [Fact]
    public void The_newest_version_is_the_highest_migration_shipped()
    {
        var order = new List<long>();

        Assert.Equal(5, TestDatabase.Runner([new RecordingMigration(1, order), new RecordingMigration(5, order), new RecordingMigration(4, order)]).NewestVersion);
        Assert.Equal(0, TestDatabase.Runner([]).NewestVersion);
    }

    [Fact]
    public void An_applied_migration_is_not_applied_again()
    {
        var order = new List<long>();
        MigrationRunner runner = TestDatabase.Runner([new RecordingMigration(1, order)]);
        _database.Connection.Use(database => runner.ApplyPending(database, CancellationToken.None));

        int appliedAgain = _database.Connection.Use(database => runner.ApplyPending(database, CancellationToken.None));

        Assert.Equal(0, appliedAgain);
        Assert.Single(order);
    }

    [Fact]
    public void A_failing_migration_leaves_nothing_behind_and_stays_pending()
    {
        MigrationRunner runner = TestDatabase.Runner([new FailingMigration()]);

        Assert.Throws<InvalidOperationException>(() => _database.Connection.Use(database => runner.ApplyPending(database, CancellationToken.None)));

        Assert.Empty(_database.AppliedVersions());
        Assert.False(_database.Connection.Read(database => database.CollectionExists(FailingMigration.Collection)
            && database.GetCollection(FailingMigration.Collection).Count() > 0));
    }

    [Fact]
    public void Cancelling_stops_before_the_next_migration()
    {
        var order = new List<long>();
        using var cancellation = new CancellationTokenSource();
        MigrationRunner runner = TestDatabase.Runner([new RecordingMigration(1, order, cancellation.Cancel), new RecordingMigration(2, order)]);

        Assert.Throws<OperationCanceledException>(() => _database.Connection.Use(database => runner.ApplyPending(database, cancellation.Token)));

        Assert.Equal([1], _database.AppliedVersions());
    }

    [Fact]
    public void Migrations_refuse_to_run_inside_a_transaction_already_open()
    {
        MigrationRunner runner = TestDatabase.Runner([new RecordingMigration(1, [])]);

        Assert.Throws<InvalidOperationException>(() => _database.Connection.Write(database => runner.ApplyPending(database, CancellationToken.None)));
    }

    [Fact]
    public void Two_migrations_with_the_same_version_are_refused() =>
        Assert.Throws<ArgumentException>(() => TestDatabase.Runner([new RecordingMigration(1, []), new RecordingMigration(1, [])]));

    public void Dispose() => _database.Dispose();

    private sealed class RecordingMigration(long version, List<long> order, Action? whenApplied = null) : Migration
    {
        public override long Version => version;

        public override string Description => "Test migration " + version;

        public override void Up(ILiteDatabase database, ILogger logger)
        {
            order.Add(version);
            whenApplied?.Invoke();
        }
    }

    private sealed class FailingMigration : Migration
    {
        public const string Collection = "half_done";

        public override long Version => 1;

        public override string Description => "Fails halfway";

        public override void Up(ILiteDatabase database, ILogger logger)
        {
            database.GetCollection(Collection).Insert(new BsonDocument { ["Step"] = 1 });
            throw new InvalidOperationException("Halfway");
        }
    }
}
