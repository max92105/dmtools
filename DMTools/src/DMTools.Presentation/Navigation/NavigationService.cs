using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Presentation.Navigation;

/// <inheritdoc cref="INavigationService"/>
/// <param name="services">Creates the pages (registered by <see cref="PresentationServiceCollectionExtensions"/>).</param>
public sealed partial class NavigationService(IServiceProvider services) : ObservableObject, INavigationService
{
    private readonly Stack<PageViewModel> _previousPages = new();

    [ObservableProperty]
    public partial PageViewModel? CurrentPage { get; private set; }

    public bool CanGoBack => _previousPages.Count > 0;

    public void ShowStartPage<TPage>()
        where TPage : PageViewModel
    {
        while (_previousPages.Count > 0)
        {
            Forget(_previousPages.Pop());
        }

        PageViewModel? leaving = CurrentPage;
        Show(services.GetRequiredService<TPage>());
        Forget(leaving);
    }

    public async Task<bool> NavigateToAsync<TPage>(Action<TPage>? prepare = null)
        where TPage : PageViewModel
    {
        if (!await CanLeaveCurrentPageAsync())
        {
            return false;
        }

        TPage page = services.GetRequiredService<TPage>();
        prepare?.Invoke(page);
        if (CurrentPage is not null)
        {
            _previousPages.Push(CurrentPage);
        }

        Show(page);
        return true;
    }

    public async Task<bool> GoBackAsync()
    {
        if (!CanGoBack || !await CanLeaveCurrentPageAsync())
        {
            return false;
        }

        PageViewModel? leaving = CurrentPage;
        Show(_previousPages.Pop());
        Forget(leaving);
        return true;
    }

    public Task<bool> CanCloseAsync() => CanLeaveCurrentPageAsync();

    private Task<bool> CanLeaveCurrentPageAsync() =>
        CurrentPage is INavigationGuard guard ? guard.CanLeaveAsync() : Task.FromResult(true);

    private void Show(PageViewModel page)
    {
        CurrentPage = page;
        OnPropertyChanged(nameof(CanGoBack));
        page.OnShown();
    }

    // A page left for good: nothing can come back to it.
    private static void Forget(PageViewModel? page) => (page as IDisposable)?.Dispose();
}
