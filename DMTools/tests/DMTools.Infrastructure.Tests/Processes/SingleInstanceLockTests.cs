using DMTools.Infrastructure.Processes;

namespace DMTools.Infrastructure.Tests.Processes;

public sealed class SingleInstanceLockTests
{
    private readonly string _name = "DMTools.Tests." + Guid.NewGuid().ToString("N");

    [Fact]
    public void A_second_DM_Tools_cannot_take_the_lock_while_the_first_holds_it() => OnOwnThread(() =>
    {
        using SingleInstanceLock? first = SingleInstanceLock.TryTake(_name);
        Assert.NotNull(first);

        Assert.Null(OnOtherThread(() => SingleInstanceLock.TryTake(_name)));
    });

    [Fact]
    public void Once_released_the_lock_can_be_taken_again() => OnOwnThread(() =>
    {
        SingleInstanceLock.TryTake(_name)!.Dispose();

        using SingleInstanceLock? again = SingleInstanceLock.TryTake(_name);
        Assert.NotNull(again);
    });

    // A mutex belongs to the thread that took it: each "DM Tools" is a thread of its own here.
    private static void OnOwnThread(Action test)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                test();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            throw failure;
        }
    }

    private static SingleInstanceLock? OnOtherThread(Func<SingleInstanceLock?> take)
    {
        SingleInstanceLock? taken = null;
        var thread = new Thread(() => taken = take());
        thread.Start();
        thread.Join();
        return taken;
    }
}
