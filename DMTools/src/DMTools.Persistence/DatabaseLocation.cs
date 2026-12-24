using DMTools.Core;

namespace DMTools.Persistence;

/// <summary>Where the databases are.</summary>
/// <param name="DatabasePath">The database DM Tools works on: the user's own, unless a tool or a test says otherwise.</param>
/// <param name="ShippedDatabasePath">The database installed with DM Tools: the first database of a new user.</param>
/// <param name="FirstCopySourcePath">
/// A database copied, if present, when the user has none yet, before the shipped one: DM Tools 1.1's (Windows only), or
/// the user's own for the preview of the new app.
/// </param>
public sealed record DatabaseLocation(string DatabasePath, string ShippedDatabasePath, string? FirstCopySourcePath = null)
{
    public const string FileName = "DmToolDatabase.db";

    private const string ShippedFolderName = "Database";

    /// <summary>
    /// The current user's database, in the folder for application data the operating system gives each user
    /// (<c>%LocalAppData%\DMTools</c> on Windows, <c>~/Library/Application Support/DMTools</c> on macOS,
    /// <c>~/.local/share/DMTools</c> on Linux); the shipped database in the <c>Database</c> folder of the program.
    /// </summary>
    /// <param name="programFolder">The folder DM Tools runs from (<see cref="AppContext.BaseDirectory"/>).</param>
    /// <exception cref="InvalidOperationException">The system gives no application data folder (no home folder).</exception>
    public static DatabaseLocation ForCurrentUser(string programFolder) =>
        InFolder(UserFolders.ForCurrentUser(), programFolder, LegacyDatabaseOfDmTools11());

    /// <summary>The database of a DM Tools folder; the shipped database in the <c>Database</c> folder of the program.</summary>
    /// <param name="folders">The DM Tools folder the database lives in.</param>
    /// <param name="programFolder">The folder DM Tools runs from (<see cref="AppContext.BaseDirectory"/>).</param>
    /// <param name="firstCopySourcePath">A database copied, if present, when the folder has none yet.</param>
    public static DatabaseLocation InFolder(UserFolders folders, string programFolder, string? firstCopySourcePath) => new(
        Path.Combine(folders.Root, FileName),
        Path.Combine(programFolder, ShippedFolderName, FileName),
        firstCopySourcePath);

    private static string? LegacyDatabaseOfDmTools11() =>
        OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), UserFolders.FolderName, FileName)
            : null;
}
