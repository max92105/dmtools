using DMTools.Presentation.Navigation;

namespace DMTools.App.Tests;

public sealed class ViewLocatorTests
{
    [Fact]
    public void Every_page_has_a_view()
    {
        Type[] pages = [.. typeof(PageViewModel).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(PageViewModel)) && !type.IsAbstract)];

        Assert.Empty(pages.Except(ViewLocator.ViewModelTypes));
    }
}
