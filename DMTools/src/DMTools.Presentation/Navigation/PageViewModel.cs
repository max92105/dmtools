using CommunityToolkit.Mvvm.ComponentModel;

namespace DMTools.Presentation.Navigation;

/// <summary>A screen of the app, shown in the main window. Pages are created by <see cref="INavigationService"/>.</summary>
public abstract class PageViewModel : ObservableObject
{
    /// <summary>The page's title, shown at the top of the window.</summary>
    public abstract string Title { get; }

    /// <summary>Called each time the page is shown: the first time, and when the user comes back to it.</summary>
    public virtual void OnShown()
    {
    }
}
