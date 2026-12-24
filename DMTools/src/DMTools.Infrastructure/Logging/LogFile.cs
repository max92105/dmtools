using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;

namespace DMTools.Infrastructure.Logging;

/// <summary>DM Tools' log file: one file a day in the logs folder, a week kept, so a friend can send it when something fails.</summary>
public static class LogFile
{
    private const string FileNamePattern = "dmtools-.log";
    private const int DaysKept = 7;
    private const long MaxFileSizeInBytes = 10 * 1024 * 1024;

    /// <summary>Writes the log to <paramref name="logFolder"/> as well.</summary>
    public static ILoggingBuilder AddLogFile(this ILoggingBuilder logging, string logFolder)
    {
        Serilog.Core.Logger fileLogger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .WriteTo.File(
                Path.Combine(logFolder, FileNamePattern),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: DaysKept,
                fileSizeLimitBytes: MaxFileSizeInBytes,
                rollOnFileSizeLimit: true,
                formatProvider: System.Globalization.CultureInfo.InvariantCulture)
            .CreateLogger();
        return logging.AddSerilog(fileLogger, dispose: true);
    }
}
