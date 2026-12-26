using System.Globalization;
using DMTools.Infrastructure.Pdf;
using DMTools.TestKit;

namespace DMTools.Infrastructure.Tests.Pdf;

public sealed class BrowserProfileTests : IDisposable
{
    private readonly TemporaryFolder _profile = TemporaryFolder.Create();

    [Fact]
    public void A_profile_without_a_lock_is_free() => Assert.False(BrowserProfile.IsInUse(_profile.Path));

    [Fact]
    public void A_lockfile_held_open_alone_means_a_browser_runs()
    {
        using (File.Open(_profile.Combine("lockfile"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.True(BrowserProfile.IsInUse(_profile.Path));
        }

        Assert.False(BrowserProfile.IsInUse(_profile.Path));
    }

    [Fact]
    public void A_singleton_lock_of_a_running_process_means_a_browser_runs()
    {
        SkipOnWindows();
        File.CreateSymbolicLink(_profile.Combine("SingletonLock"), "host-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture));

        Assert.True(BrowserProfile.IsInUse(_profile.Path));
    }

    [Fact]
    public void A_singleton_lock_left_by_a_crashed_browser_is_not_a_browser()
    {
        SkipOnWindows();
        File.CreateSymbolicLink(_profile.Combine("SingletonLock"), "host-" + int.MaxValue.ToString(CultureInfo.InvariantCulture));

        Assert.False(BrowserProfile.IsInUse(_profile.Path));
    }

    public void Dispose() => _profile.Dispose();

    /// <summary>Chromium makes the link on macOS and Linux only (and a link needs a privilege on Windows).</summary>
    private static void SkipOnWindows() => Assert.SkipWhen(OperatingSystem.IsWindows(), "The SingletonLock link is made on macOS and Linux.");
}
