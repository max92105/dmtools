using DMTools.Infrastructure.Pdf;

namespace DMTools.Infrastructure.Tests.Pdf;

public class ChromiumCandidatesTests
{
    [Fact]
    public void Windows_looks_for_Edge_first_then_the_other_browsers()
    {
        IReadOnlyList<string> candidates = ChromiumCandidates.Windows(@"C:\Program Files (x86)", @"C:\Program Files", @"C:\Users\me\AppData\Local");

        Assert.EndsWith(Path.Combine("Microsoft", "Edge", "Application", "msedge.exe"), candidates[0], StringComparison.Ordinal);
        Assert.Contains(candidates, candidate => candidate.EndsWith("chrome.exe", StringComparison.Ordinal));
        Assert.EndsWith("brave.exe", candidates[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void Windows_skips_a_missing_folder()
        => Assert.All(ChromiumCandidates.Windows("", @"C:\Program Files", ""), candidate => Assert.StartsWith(@"C:\Program Files", candidate, StringComparison.Ordinal));

    [Fact]
    public void MacOS_looks_in_the_applications_then_the_users_own()
    {
        IReadOnlyList<string> candidates = ChromiumCandidates.MacOS("/Users/me");

        Assert.Equal(Path.Combine("/Applications", "Microsoft Edge.app", "Contents", "MacOS", "Microsoft Edge"), candidates[0]);
        Assert.Contains(Path.Combine("/Users/me", "Applications", "Google Chrome.app", "Contents", "MacOS", "Google Chrome"), candidates);
    }

    [Fact]
    public void Linux_looks_in_the_PATH_but_not_in_snap_packages()
    {
        IReadOnlyList<string> candidates = ChromiumCandidates.Linux("/usr/local/bin:/snap/bin:/usr/bin::/usr/bin");

        Assert.Contains(Path.Combine("/usr/bin", "google-chrome"), candidates);
        Assert.Contains(Path.Combine("/usr/local/bin", "chromium"), candidates);
        Assert.DoesNotContain(candidates, candidate => candidate.StartsWith("/snap", StringComparison.Ordinal));
        Assert.Equal(candidates.Count, candidates.Distinct().Count());
    }
}
