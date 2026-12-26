using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace DMTools.Infrastructure.Pdf;

/// <summary>
/// Whether a Chromium browser still runs on a profile folder. While it runs it holds <c>lockfile</c> open alone, and the
/// system removes the file when the browser exits, even by a crash (Windows); or it keeps the <c>SingletonLock</c> link
/// to "host-pid", which a crash leaves behind, so the link counts only while that process lives (macOS, Linux).
/// </summary>
internal static class BrowserProfile
{
    private const string WindowsLock = "lockfile";
    private const string PosixLock = "SingletonLock";

    public static bool IsInUse(string profileFolder) =>
        IsHeldOpen(Path.Combine(profileFolder, WindowsLock)) || IsHeldByLivingProcess(Path.Combine(profileFolder, PosixLock));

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
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return false; // The browser let it go meanwhile.
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    /// <summary>The link names "host-pid": it holds the profile while that process runs; a target that names none, always.</summary>
    private static bool IsHeldByLivingProcess(string link)
    {
        var info = new FileInfo(link);
        if (info.LinkTarget is not { } target)
        {
            return info.Exists;
        }

        string pidText = target[(target.LastIndexOf('-') + 1)..];
        return !int.TryParse(pidText, NumberStyles.None, CultureInfo.InvariantCulture, out int pid) || IsRunning(pid);
    }

    private static bool IsRunning(int pid)
    {
        try
        {
            using Process process = Process.GetProcessById(pid);
            return !process.HasExited;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return false;
        }
        catch (Win32Exception)
        {
            return true; // It runs, but the system does not let us look at it.
        }
    }
}
