using Avalonia.Controls;

namespace DMTools.App.Services;

/// <summary>The window services open their dialogs and file pickers over.</summary>
internal sealed class AppWindows
{
    public Window? Main { get; set; }

    /// <exception cref="InvalidOperationException">The main window is not open yet.</exception>
    public Window RequireMain() => Main ?? throw new InvalidOperationException("The main window is not open yet.");
}
