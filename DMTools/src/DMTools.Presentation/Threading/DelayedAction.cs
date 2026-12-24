namespace DMTools.Presentation.Threading;

/// <summary>
/// Runs an action once a delay has passed since the last <see cref="Restart"/> (searching when typing pauses, clearing
/// a notice), on the thread that restarted it: the UI thread, so the action may change what the screen shows.
/// </summary>
/// <param name="time">The clock (tests use a fake one).</param>
/// <param name="delay">How long to wait after the last restart.</param>
/// <param name="action">What to run.</param>
public sealed class DelayedAction(TimeProvider time, TimeSpan delay, Action action) : IDisposable
{
    private ITimer? _timer;
    private bool _disposed;

    /// <summary>Starts waiting again; the action runs once, after the delay.</summary>
    public void Restart()
    {
        _timer?.Dispose();
        SynchronizationContext? restartingContext = SynchronizationContext.Current;
        _timer = time.CreateTimer(_ => Run(restartingContext), null, delay, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Cancels a pending run, even one already on its way to the UI thread.</summary>
    public void Dispose()
    {
        _disposed = true;
        _timer?.Dispose();
    }

    // The timer fires on a thread pool thread.
    private void Run(SynchronizationContext? context)
    {
        if (context is null)
        {
            RunUnlessDisposed();
        }
        else
        {
            context.Post(_ => RunUnlessDisposed(), null);
        }
    }

    private void RunUnlessDisposed()
    {
        if (!_disposed)
        {
            action();
        }
    }
}
