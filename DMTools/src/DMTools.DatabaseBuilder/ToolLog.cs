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

    [LoggerMessage(Level = LogLevel.Information, Message = "The two databases hold the same content")]
    public static partial void SameContent(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Collection} differs: {FirstCount} documents and {SecondCount}; {OnlyInFirst} only in the first, {OnlyInSecond} only in the second")]
    public static partial void CollectionDiffers(ILogger logger, string collection, int firstCount, int secondCount, int onlyInFirst, int onlyInSecond);

    [LoggerMessage(Level = LogLevel.Warning, Message = "  only in the first: {Document}")]
    public static partial void OnlyInFirst(ILogger logger, string document);

    [LoggerMessage(Level = LogLevel.Warning, Message = "  only in the second: {Document}")]
    public static partial void OnlyInSecond(ILogger logger, string document);
}
