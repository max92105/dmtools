using System.Reflection;
using DMTools.Migrations.Running;
using DMTools.Persistence.Initialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace DMTools.Migrations;

/// <summary>Registers the migration runner as the database's <see cref="IDatabaseMigrator"/>.</summary>
public static class MigrationsServiceCollectionExtensions
{
    /// <summary>Adds the runner with the migrations shipped with DM Tools, and those of <paramref name="moreMigrations"/>.</summary>
    public static IServiceCollection AddMigrations(this IServiceCollection services, params Assembly[] moreMigrations)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IDatabaseMigrator>(provider => new MigrationRunner(
            MigrationCatalog.In([typeof(Migration).Assembly, .. moreMigrations]),
            provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILogger<MigrationRunner>>()));
        return services;
    }
}
