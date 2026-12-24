using Avalonia.Input.Platform;
using DMTools.Presentation.Services;

namespace DMTools.App.Services;

/// <summary>The clipboard of <see cref="IClipboardService"/>: the main window's.</summary>
internal sealed class ClipboardService(AppWindows windows) : IClipboardService
{
    public async Task<bool> CopyTextAsync(string text)
    {
        // A system may give no clipboard (a minimal Linux session).
        if (windows.RequireMain().Clipboard is not { } clipboard)
        {
            return false;
        }

        try
        {
            await clipboard.SetTextAsync(text);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Another app may hold the clipboard (Windows): the user is told it was not copied.
            return false;
        }
    }
}
