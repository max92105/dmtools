using System.ComponentModel;

namespace DMTools.Presentation.Navigation;

/// <summary>
/// Moves between the pages of the main window, view model first: the page asked for is created, and its view found from
/// it. The pages left behind are kept (going back finds them as they were). A page is asked before it is left for good
/// (going back, closing the window), never when a new page only covers it.
/// </summary>
public interface INavigationService : INotifyPropertyChanged
{
    /// <summary>The page shown; null before the first one.</summary>
    PageViewModel? CurrentPage { get; }

    /// <summary>Whether there is a page to go back to.</summary>
    bool CanGoBack { get; }

    /// <summary>Shows the first page, forgetting any other.</summary>
    void ShowStartPage<TPage>()
        where TPage : PageViewModel;

    /// <summary>Shows a new page over the page shown, which stays as it is for going back.</summary>
    /// <param name="prepare">Gives the new page what it needs before it is shown (the monster to edit...).</param>
    /// <returns>Whether the page was shown.</returns>
    Task<bool> NavigateToAsync<TPage>(Action<TPage>? prepare = null)
        where TPage : PageViewModel;

    /// <summary>Goes back to the previous page, unless the page shown refuses to be left.</summary>
    /// <returns>Whether the previous page was shown.</returns>
    Task<bool> GoBackAsync();

    /// <summary>Whether the window may close: every open page is asked, as when it is left.</summary>
    Task<bool> CanCloseAsync();
}
