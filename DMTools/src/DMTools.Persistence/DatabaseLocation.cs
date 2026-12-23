namespace DMTools.Persistence;

/// <summary>Where the databases are.</summary>
/// <param name="DatabasePath">The database DM Tools works on: the user's own, unless a tool or a test says otherwise.</param>
/// <param name="ShippedDatabasePath">The database installed with DM Tools: the first database of a new user.</param>
/// <param name="LegacyDatabasePath">Where DM Tools 1.1 kept its database (Windows only), copied on first launch if present.</param>
public sealed record DatabaseLocation(string DatabasePath, string ShippedDatabasePath, string? LegacyDatabasePath = null)
{
    public const string FileName = "DmToolDatabase.db";

    private const string UserFolderName = "DMTools";
    private const string ShippedFolderName = "Database";

    /// <summary>
    /// The current user's database, in the folder for application data the operating system gives each user
    /// (<c>%LocalAppData%\DMTools</c> on Windows, <c>~/Library/Application Support/DMTools</c> on macOS,
    /// <c>~/.local/share/DMTools</c> on Linux); the shipped database in the <c>Database</c> folder of the program.
    /// </summary>
    /// <param name="programFolder">The folder DM Tools runs from (<see cref="AppContext.BaseDirectory"/>).</param>
    /// <exception cref="InvalidOperationException">The system gives no application data folder (no home folder).</exception>
    public static DatabaseLocation ForCurrentUser(string programFolder) => new(
        Path.Combine(UserApplicationDataFolder(), UserFolderName, FileName),
        Path.Combine(programFolder, ShippedFolderName, FileName),
        LegacyDatabaseOfDmTools11());

    private static string UserApplicationDataFolder()
    {
        string folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.IsPathRooted(folder)
            ? folder
            : throw new InvalidOperationException("The system gives no folder for application data: DM Tools cannot keep its database.");
    }

    private static string? LegacyDatabaseOfDmTools11() =>
        OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), UserFolderName, FileName)
            : null;
}
