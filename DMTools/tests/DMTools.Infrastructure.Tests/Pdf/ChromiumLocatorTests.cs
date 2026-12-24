using DMTools.Infrastructure.Pdf;

namespace DMTools.Infrastructure.Tests.Pdf;

public class ChromiumLocatorTests
{
    [Fact]
    public void The_first_usable_candidate_is_the_browser()
    {
        var locator = new ChromiumLocator(() => ["edge", "chrome", "brave"], candidate => candidate != "edge");

        Assert.Equal("chrome", locator.Find());
    }

    [Fact]
    public void No_browser_is_found_when_none_is_installed()
        => Assert.Null(new ChromiumLocator(() => ["edge"], _ => false).Find());
}
