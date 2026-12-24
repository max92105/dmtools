using CommunityToolkit.Mvvm.Input;

namespace DMTools.Presentation.MainMenu;

/// <summary>A button of the main menu: a screen of DM Tools, available here or still only in the Windows app.</summary>
/// <param name="Title">The screen's name.</param>
/// <param name="Open">Opens the screen; null while the screen is only in the Windows app.</param>
public sealed record MainMenuEntry(string Title, IAsyncRelayCommand? Open = null)
{
    public const string StillInWindowsApp = "Not in the new app yet: this screen is in the Windows app.";

    public bool IsAvailable => Open is not null;

    /// <summary>Why the button is disabled; null when it is available.</summary>
    public string? Hint => IsAvailable ? null : StillInWindowsApp;
}
