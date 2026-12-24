namespace DMTools.Presentation.Navigation;

/// <summary>A page that may stop the user leaving it, or closing the window (unsaved changes).</summary>
public interface INavigationGuard
{
    /// <summary>Whether the page may be left; it may ask the user first.</summary>
    Task<bool> CanLeaveAsync();
}
