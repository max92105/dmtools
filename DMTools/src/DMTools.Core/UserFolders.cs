namespace DMTools.Core;

/// <summary>
/// The current user's DM Tools folder, in the folder for application data the operating system gives each user
/// (<c>%LocalAppData%\DMTools</c> on Windows, <c>~/Library/Application Support/DMTools</c> on macOS,
/// <c>~/.local/share/DMTools</c> on Linux), and its sub-folders.
/// </summary>
/// <param name="Root">The DM Tools folder: the database lives here.</param>
public sealed record UserFolders(string Root)
{
    public const string FolderName = "DMTools";

    /// <summary>The log files, which a friend sends when something fails.</summary>
    public string Logs => Path.Combine(Root, "Logs");

    /// <summary>The web view's own data (cache, settings).</summary>
    public string WebView => Path.Combine(Root, "WebView2");

    /// <exception cref="InvalidOperationException">The system gives no application data folder (no home folder).</exception>
    public static UserFolders ForCurrentUser()
    {
        // Created when missing: a new Linux account has no ~/.local/share yet, and without the option .NET then answers
        // with an empty path instead of the folder (found running DM Tools on a fresh Ubuntu).
        string applicationData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);
        return Path.IsPathRooted(applicationData)
            ? new UserFolders(Path.Combine(applicationData, FolderName))
            : throw new InvalidOperationException("The system gives no folder for application data: DM Tools cannot keep its data.");
    }
}
