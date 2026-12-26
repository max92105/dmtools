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
    public void A_singleton_lock_means_a_browser_runs()
    {
        File.WriteAllText(_profile.Combine("SingletonLock"), "");

        Assert.True(BrowserProfile.IsInUse(_profile.Path));
    }

    public void Dispose() => _profile.Dispose();
}
