using CommunityToolkit.Mvvm.Input;
using DMTools.Presentation.MainMenu;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;

namespace DMTools.Presentation.Shell;

/// <summary>The main window: the page shown, going back, and the notices of the status area.</summary>
public sealed partial class ShellViewModel(INavigationService navigation, NoticeBoard notices)
{
    public INavigationService Navigation { get; } = navigation;

    public NoticeBoard Notices { get; } = notices;

    /// <summary>Shows the main menu.</summary>
    public void Start() => Navigation.ShowStartPage<MainMenuViewModel>();

    /// <summary>Whether the window may close: the page shown may ask about unsaved changes first.</summary>
    public Task<bool> CanCloseAsync() => Navigation.CanCloseAsync();

    [RelayCommand]
    private async Task GoBackAsync() => await Navigation.GoBackAsync();
}
