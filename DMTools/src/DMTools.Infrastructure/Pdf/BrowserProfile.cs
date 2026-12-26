namespace DMTools.Infrastructure.Pdf;

/// <summary>
/// Whether a Chromium browser still runs on a profile folder: while it runs, it holds <c>lockfile</c> open alone (Windows)
/// or keeps the <c>SingletonLock</c> link (macOS, Linux); it lets both go when it exits.
/// </summary>
internal static class BrowserProfile
{
    private const string WindowsLock = "lockfile";
    private const string PosixLock = "SingletonLock";

    public static bool IsInUse(string profileFolder) =>
        IsHeldOpen(Path.Combine(profileFolder, WindowsLock)) || Exists(Path.Combine(profileFolder, PosixLock));

    private static bool IsHeldOpen(string lockFile)
    {
        if (!File.Exists(lockFile))
        {
            return false;
        }

        try
        {
            using FileStream stream = File.Open(lockFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return false;
        }
        catch (IOException)
        {
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return true;
        }
    }

    /// <summary>The lock is a link to "host-pid", which does not exist as a file: the link itself is what counts.</summary>
    private static bool Exists(string link)
    {
        var info = new FileInfo(link);
        return info.Exists || info.LinkTarget != null;
    }
}
