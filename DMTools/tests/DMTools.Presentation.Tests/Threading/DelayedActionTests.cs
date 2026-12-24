using DMTools.Presentation.Threading;
using Microsoft.Extensions.Time.Testing;

namespace DMTools.Presentation.Tests.Threading;

public sealed class DelayedActionTests
{
    private readonly FakeTimeProvider _time = new();

    [Fact]
    public void It_runs_once_after_the_last_restart()
    {
        int runs = 0;
        using var action = new DelayedAction(_time, TimeSpan.FromSeconds(1), () => runs++);

        action.Restart();
        _time.Advance(TimeSpan.FromMilliseconds(600));
        action.Restart();
        _time.Advance(TimeSpan.FromMilliseconds(600));
        Assert.Equal(0, runs);

        _time.Advance(TimeSpan.FromMilliseconds(400));
        Assert.Equal(1, runs);
    }

    [Fact]
    public void Once_disposed_it_does_not_run()
    {
        int runs = 0;
        var action = new DelayedAction(_time, TimeSpan.FromSeconds(1), () => runs++);

        action.Restart();
        action.Dispose();
        _time.Advance(TimeSpan.FromSeconds(2));

        Assert.Equal(0, runs);
    }
}
