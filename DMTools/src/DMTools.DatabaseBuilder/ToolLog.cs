using Microsoft.Extensions.Logging;

namespace DMTools.DatabaseBuilder;

/// <summary>The tool's messages.</summary>
internal static partial class ToolLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "{Count} migration(s) applied to {DatabasePath}")]
    public static partial void Migrated(ILogger logger, int count, string databasePath);

    [LoggerMessage(Level = LogLevel.Error, Message = "No database at {DatabasePath}")]
    public static partial void DatabaseMissing(ILogger logger, string databasePath);

    [LoggerMessage(Level = LogLevel.Error, Message = "No database given, and none found in the repository: give --database")]
    public static partial void NoDatabaseGiven(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "{DatabasePath} already exists: give a new file")]
    public static partial void DatabaseExists(ILogger logger, string databasePath);
}
