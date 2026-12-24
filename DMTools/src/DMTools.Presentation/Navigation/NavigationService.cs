using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Presentation.Navigation;

/// <inheritdoc cref="INavigationService"/>
/// <param name="services">Gives the pages their services.</param>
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
        Show(Create<TPage>());
        Forget(leaving);
    }

    // The page shown is not asked: it stays behind the new one, as it is, and going back finds it.
    public Task<bool> NavigateToAsync<TPage>(Action<TPage>? prepare = null)
        where TPage : PageViewModel
    {
        TPage page = Create<TPage>();
        prepare?.Invoke(page);
        if (CurrentPage is not null)
        {
            _previousPages.Push(CurrentPage);
        }

        Show(page);
        return Task.FromResult(true);
    }

    public async Task<bool> GoBackAsync()
    {
        if (!CanGoBack || !await MayLeaveAsync(CurrentPage))
        {
            return false;
        }

        PageViewModel? leaving = CurrentPage;
        Show(_previousPages.Pop());
        Forget(leaving);
        return true;
    }

    /// <summary>Every open page is asked, the page shown first: closing the window leaves them all.</summary>
    public async Task<bool> CanCloseAsync()
    {
        foreach (PageViewModel page in OpenPages())
        {
            if (!await MayLeaveAsync(page))
            {
                return false;
            }
        }

        return true;
    }

    // Not resolved from the container: it would keep every disposable page it made until the app closes.
    private TPage Create<TPage>()
        where TPage : PageViewModel =>
        ActivatorUtilities.CreateInstance<TPage>(services);

    private IEnumerable<PageViewModel> OpenPages() =>
        CurrentPage is null ? _previousPages : _previousPages.Prepend(CurrentPage);

    private static Task<bool> MayLeaveAsync(PageViewModel? page) =>
        page is INavigationGuard guard ? guard.CanLeaveAsync() : Task.FromResult(true);

    private void Show(PageViewModel page)
    {
        CurrentPage = page;
        OnPropertyChanged(nameof(CanGoBack));
        page.OnShown();
    }

    // A page left for good: nothing can come back to it.
    private static void Forget(PageViewModel? page) => (page as IDisposable)?.Dispose();
}
