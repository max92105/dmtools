using Microsoft.Extensions.Logging;

namespace DMTools.Migrations.FiveETools.Migrations;

/// <summary>What the build-only migrations tell the builder's log, written once for all of them.</summary>
internal static partial class FiveEToolsImportLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "{Part} folder: {Folder}")]
    public static partial void Folder(ILogger logger, string part, string folder);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Part} already present: skipped")]
    public static partial void AlreadyPresent(ILogger logger, string part);

    /// <param name="logger">The builder's log.</param>
    /// <param name="entry">"Fireball (PHB)", or "Wizard: School of Evocation (PHB)" for a subclass.</param>
    /// <param name="reason">Why it could not be read.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "{Entry} not imported: {Reason}")]
    public static partial void NotImported(ILogger logger, string entry, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Entry} skipped: {Reason}")]
    public static partial void Skipped(ILogger logger, string entry, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Warning}")]
    public static partial void LoaderWarning(ILogger logger, string warning);
}
