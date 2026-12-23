namespace DMTools.Persistence.Initialization;

/// <summary>What <see cref="DatabaseInitializer"/> did.</summary>
/// <param name="Creation">Where the database came from.</param>
/// <param name="MigrationsApplied">How many new migrations were applied.</param>
/// <param name="BackupPath">The copy made before applying them, or null when there was nothing to apply.</param>
public sealed record DatabaseInitializationResult(DatabaseCreation Creation, int MigrationsApplied, string? BackupPath);
