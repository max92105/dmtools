namespace DMTools.Infrastructure.Processes;

/// <summary>
/// One DM Tools at a time, the Windows app or the new one: both work on the user's database, and one app's saves must
/// never meet the other's. Held from start to exit by a named system mutex (per user session).
/// </summary>
public sealed class SingleInstanceLock : IDisposable
{
    private const string MutexName = "DMTools.OneAtATime";

    private readonly Mutex _mutex;

    private SingleInstanceLock(Mutex mutex) => _mutex = mutex;

    /// <summary>The lock; null when another DM Tools holds it.</summary>
    /// <remarks>Must be disposed on the thread that took it (a mutex belongs to its thread).</remarks>
    public static SingleInstanceLock? TryTake() => TryTake(MutexName);

    /// <summary>Releases the lock: another DM Tools may start.</summary>
    public void Dispose()
    {
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }

    /// <param name="mutexName">The lock's name (tests use their own, not to meet a DM Tools running on the machine).</param>
    internal static SingleInstanceLock? TryTake(string mutexName)
    {
        var mutex = new Mutex(initiallyOwned: false, mutexName);
        try
        {
            if (mutex.WaitOne(TimeSpan.Zero))
            {
                return new SingleInstanceLock(mutex);
            }
        }
        catch (AbandonedMutexException)
        {
            // A DM Tools that stopped without releasing it (a crash): the lock is ours now.
            return new SingleInstanceLock(mutex);
        }

        mutex.Dispose();
        return null;
    }
}
