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

    /// <summary>The process name of the WPF app (DMTools.exe), which takes no lock; this app's program has the same name.</summary>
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
    /// Whether the WPF app (which takes no lock) is running in this Windows session: a <c>DMTools</c> program run from
    /// another file than this one.
    /// Only on Windows, where it exists; another copy of this app, or Velopack running it to install or update, is the same
    /// file and is left to the lock.
    /// </summary>
    public static bool IsOlderWindowsAppRunning()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        using Process current = Process.GetCurrentProcess();
        Process[] windowsApps = Process.GetProcessesByName(WindowsAppProcessName);
        try
        {
            // Another Windows user's DM Tools works on that user's own folder and lock: it is no concern here.
            return windowsApps.Any(process => process.Id != current.Id && process.SessionId == current.SessionId
                && !IsSameProgram(process, Environment.ProcessPath));
        }
        finally
        {
            foreach (Process process in windowsApps)
            {
                process.Dispose();
            }
        }
    }

    /// <summary>Whether the process runs this program's file; a process that cannot be read counts as another program.</summary>
    public static bool IsSameProgram(Process process, string? programPath)
    {
        ArgumentNullException.ThrowIfNull(process);
        try
        {
            return programPath is not null
                && string.Equals(process.MainModule?.FileName, programPath, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return false;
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
