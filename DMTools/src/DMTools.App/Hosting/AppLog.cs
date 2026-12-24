using Microsoft.Extensions.Logging;

namespace DMTools.App.Hosting;

/// <summary>What the app writes in its log.</summary>
internal static partial class AppLog
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "DM Tools {Version} (preview) started, database {DatabasePath}")]
    public static partial void Started(ILogger logger, string version, string databasePath);

    [LoggerMessage(EventId = 2, Level = LogLevel.Error, Message = "DM Tools could not start")]
    public static partial void StartFailed(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "An error reached the screen")]
    public static partial void UnhandledOnScreen(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 4, Level = LogLevel.Error, Message = "A background task failed without anyone waiting for it")]
    public static partial void UnobservedTask(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 5, Level = LogLevel.Critical, Message = "DM Tools stopped on an error")]
    public static partial void StoppedByError(ILogger logger, Exception exception);
}
