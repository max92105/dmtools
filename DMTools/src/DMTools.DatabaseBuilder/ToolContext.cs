using DMTools.Migrations.FiveETools;
using DMTools.Migrations.Running;
using DMTools.Persistence;
using Microsoft.Extensions.Logging;

namespace DMTools.DatabaseBuilder;

/// <summary>What the commands share: logging to the console and the migrations, including the build-only ones.</summary>
internal sealed class ToolContext
{
    public ToolContext()
    {
        LoggerFactory = Microsoft.Extensions.Logging.LoggerFactory.Create(logging => logging.AddSimpleConsole(console => console.SingleLine = true));
        Logger = LoggerFactory.CreateLogger("DatabaseBuilder");
    }

    public ILoggerFactory LoggerFactory { get; }

    public ILogger Logger { get; }

    /// <summary>Applies every migration <paramref name="databasePath"/> doesn't have yet; returns how many.</summary>
    public int Migrate(string databasePath, CancellationToken cancellationToken)
    {
        var runner = new MigrationRunner(
            MigrationCatalog.In(typeof(Migrations.Migration).Assembly, FiveEToolsMigrations.Assembly),
            TimeProvider.System,
            LoggerFactory.CreateLogger<MigrationRunner>());
        return new DatabaseConnection(databasePath).Read(database => runner.ApplyPending(database, cancellationToken));
    }
}
