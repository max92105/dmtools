namespace DMTools.Infrastructure.Processes;

/// <summary>
/// One DM Tools at a time: every copy works on the user's database, and one copy's saves must never meet another's. The
/// lock is a file in the user's DM Tools folder, opened for this process only (a share mode on Windows, flock on Linux and
/// macOS): it covers exactly the data, belongs to no thread, and is released when the process ends, even by a crash.
/// </summary>
public sealed class SingleInstanceLock : IDisposable
{
    public const string FileName = "DMTools.lock";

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
