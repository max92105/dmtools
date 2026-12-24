using System.Diagnostics;

namespace DMTools.Infrastructure.Processes;

/// <summary>
/// One DM Tools at a time, the Windows app or the new one: both work on the user's database, and one app's saves must
/// never meet the other's. The lock is a file in the user's DM Tools folder, opened for this process only (a share mode
/// on Windows, flock on Linux and macOS): it covers exactly the data, belongs to no thread, and is released when the
/// process ends, even by a crash.
/// </summary>
public sealed class SingleInstanceLock : IDisposable
{
    public const string FileName = "DMTools.lock";

    /// <summary>The process name of the Windows app (DMTools.exe), released before it took the lock.</summary>
    private const string WindowsAppProcessName = "DMTools";

    private readonly FileStream _lockFile;
    private bool _isReleased;

    private SingleInstanceLock(FileStream lockFile) => _lockFile = lockFile;

    /// <summary>The lock of the DM Tools folder; null when another DM Tools holds it.</summary>
    /// <param name="dataFolder">The user's DM Tools folder (where the database is).</param>
    public static SingleInstanceLock? TryTake(string dataFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataFolder);
        Directory.CreateDirectory(dataFolder);
        try
        {
            return new SingleInstanceLock(new FileStream(
                Path.Combine(dataFolder, FileName), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None));
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether a Windows app released before the lock existed (phase 3's installer) is running: it does not take the lock,
    /// so the new app looks for its process too.
    /// </summary>
    public static bool IsOlderWindowsAppRunning()
    {
        using Process current = Process.GetCurrentProcess();
        Process[] windowsApps = Process.GetProcessesByName(WindowsAppProcessName);
        try
        {
            return windowsApps.Any(process => process.Id != current.Id);
        }
        finally
        {
            foreach (Process process in windowsApps)
            {
                process.Dispose();
            }
        }
    }

    /// <summary>Releases the lock: another DM Tools may start.</summary>
    public void Dispose()
    {
        if (_isReleased)
        {
            return;
        }

        _isReleased = true;
        _lockFile.Dispose();
    }
}
