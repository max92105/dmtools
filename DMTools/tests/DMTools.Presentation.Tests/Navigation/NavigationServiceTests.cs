using DMTools.Presentation.Navigation;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Presentation.Tests.Navigation;

public sealed class NavigationServiceTests
{
    private readonly ServiceProvider _services = new ServiceCollection()
        .AddTransient<StartPage>()
        .AddTransient<OtherPage>()
        .AddTransient<GuardedPage>()
        .BuildServiceProvider();

    private NavigationService Navigation => field ??= new NavigationService(_services);

    [Fact]
    public void The_start_page_is_shown_with_nothing_to_go_back_to()
    {
        Navigation.ShowStartPage<StartPage>();

        Assert.IsType<StartPage>(Navigation.CurrentPage);
        Assert.False(Navigation.CanGoBack);
    }

    [Fact]
    public async Task Going_back_shows_the_previous_page_as_it_was()
    {
        Navigation.ShowStartPage<StartPage>();
        PageViewModel start = Navigation.CurrentPage!;
        await Navigation.NavigateToAsync<OtherPage>();

        Assert.True(await Navigation.GoBackAsync());

        Assert.Same(start, Navigation.CurrentPage);
        Assert.False(Navigation.CanGoBack);
    }

    [Fact]
    public async Task A_page_is_prepared_before_it_is_shown()
    {
        Navigation.ShowStartPage<StartPage>();

        await Navigation.NavigateToAsync<OtherPage>(page => page.Subject = "Goblin");

        OtherPage shown = Assert.IsType<OtherPage>(Navigation.CurrentPage);
        Assert.Equal("Goblin", shown.SubjectWhenShown);
    }

    [Fact]
    public async Task A_page_is_told_each_time_it_is_shown()
    {
        Navigation.ShowStartPage<StartPage>();
        var start = (StartPage)Navigation.CurrentPage!;
        await Navigation.NavigateToAsync<OtherPage>();
        await Navigation.GoBackAsync();

        Assert.Equal(2, start.ShownCount);
    }

    [Fact]
    public async Task A_page_left_for_good_is_disposed()
    {
        Navigation.ShowStartPage<StartPage>();
        await Navigation.NavigateToAsync<OtherPage>();
        var other = (OtherPage)Navigation.CurrentPage!;

        await Navigation.GoBackAsync();

        Assert.True(other.IsDisposed);
    }

    [Fact]
    public async Task A_page_that_refuses_to_be_left_stays()
    {
        Navigation.ShowStartPage<StartPage>();
        await Navigation.NavigateToAsync<GuardedPage>();
        var guarded = (GuardedPage)Navigation.CurrentPage!;
        guarded.MayLeave = false;

        Assert.False(await Navigation.GoBackAsync());
        Assert.False(await Navigation.CanCloseAsync());
        Assert.Same(guarded, Navigation.CurrentPage);
    }

    [Fact]
    public async Task A_page_covered_by_another_is_not_asked_it_stays_as_it_is()
    {
        Navigation.ShowStartPage<StartPage>();
        await Navigation.NavigateToAsync<GuardedPage>();
        var guarded = (GuardedPage)Navigation.CurrentPage!;
        guarded.MayLeave = false;

        Assert.True(await Navigation.NavigateToAsync<OtherPage>());
        Assert.True(await Navigation.GoBackAsync());
        Assert.Same(guarded, Navigation.CurrentPage);
    }

    [Fact]
    public async Task Closing_asks_every_open_page_not_only_the_one_shown()
    {
        Navigation.ShowStartPage<StartPage>();
        await Navigation.NavigateToAsync<GuardedPage>();
        ((GuardedPage)Navigation.CurrentPage!).MayLeave = false;
        await Navigation.NavigateToAsync<OtherPage>();

        Assert.False(await Navigation.CanCloseAsync());
    }

    [Fact]
    public async Task A_page_left_for_good_is_not_kept_in_memory()
    {
        Navigation.ShowStartPage<StartPage>();
        WeakReference left = await OpenThenLeaveAsync();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(left.IsAlive);
    }

    // Apart, so no local of the test keeps the page.
    private async Task<WeakReference> OpenThenLeaveAsync()
    {
        await Navigation.NavigateToAsync<OtherPage>();
        var page = new WeakReference(Navigation.CurrentPage);
        await Navigation.GoBackAsync();
        return page;
    }

    [Fact]
    public async Task Showing_the_start_page_again_forgets_the_others()
    {
        Navigation.ShowStartPage<StartPage>();
        await Navigation.NavigateToAsync<OtherPage>();
        var other = (OtherPage)Navigation.CurrentPage!;

        Navigation.ShowStartPage<StartPage>();

        Assert.False(Navigation.CanGoBack);
        Assert.True(other.IsDisposed);
    }

    private sealed class StartPage : PageViewModel
    {
        public override string Title => "Start";

        public int ShownCount { get; private set; }

        public override void OnShown() => ShownCount++;
    }

    private sealed class OtherPage : PageViewModel, IDisposable
    {
        public override string Title => "Other";

        public string Subject { get; set; } = "";

        public string? SubjectWhenShown { get; private set; }

        public bool IsDisposed { get; private set; }

        public override void OnShown() => SubjectWhenShown = Subject;

        public void Dispose() => IsDisposed = true;
    }

    private sealed class GuardedPage : PageViewModel, INavigationGuard
    {
        public override string Title => "Guarded";

        public bool MayLeave { get; set; } = true;

        public Task<bool> CanLeaveAsync() => Task.FromResult(MayLeave);
    }
}
