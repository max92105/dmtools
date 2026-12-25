using System.Diagnostics;
using DMTools.Infrastructure.Processes;
using DMTools.TestKit;

namespace DMTools.Infrastructure.Tests.Processes;

public sealed class SingleInstanceLockTests : IDisposable
{
    private readonly TemporaryFolder _dataFolder = TemporaryFolder.Create();

    [Fact]
    public void A_second_DM_Tools_cannot_take_the_lock_while_the_first_holds_it()
    {
        using SingleInstanceLock? first = SingleInstanceLock.TryTake(_dataFolder.Path);
        Assert.NotNull(first);

        Assert.Null(SingleInstanceLock.TryTake(_dataFolder.Path));
    }

    [Fact]
    public async Task Once_released_the_lock_can_be_taken_again_from_any_thread()
    {
        SingleInstanceLock.TryTake(_dataFolder.Path)!.Dispose();

        SingleInstanceLock? again = await Task.Run(() => SingleInstanceLock.TryTake(_dataFolder.Path), TestContext.Current.CancellationToken);
        Assert.NotNull(again);
        again.Dispose();
        again.Dispose(); // releasing twice is harmless
    }

    [Fact]
    public void The_lock_is_taken_where_no_folder_exists_yet()
    {
        string newFolder = _dataFolder.Combine("new/DMTools");

        using SingleInstanceLock? taken = SingleInstanceLock.TryTake(newFolder);

        Assert.True(File.Exists(Path.Combine(newFolder, SingleInstanceLock.FileName)));
    }

    [Fact]
    public void Another_copy_of_this_program_is_not_taken_for_the_WPF_app()
    {
        using Process current = Process.GetCurrentProcess();

        Assert.True(SingleInstanceLock.IsSameProgram(current, Environment.ProcessPath));
        Assert.False(SingleInstanceLock.IsSameProgram(current, Path.Combine(Path.GetTempPath(), "DMTools.exe")));
        Assert.False(SingleInstanceLock.IsSameProgram(current, null));
    }

    [Fact]
    public void The_WPF_app_is_looked_for_only_on_Windows()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.False(SingleInstanceLock.IsOlderWindowsAppRunning());
        }
    }

    public void Dispose() => _dataFolder.Dispose();
}
