using CommunityToolkit.Mvvm.Input;

namespace DMTools.Presentation.MainMenu;

/// <summary>A button of the main menu: a screen of DM Tools.</summary>
/// <param name="Title">The screen's name.</param>
/// <param name="Open">Opens the screen.</param>
public sealed record MainMenuEntry(string Title, IAsyncRelayCommand Open);
