namespace DMTools.Presentation.Services;

/// <summary>The system's clipboard.</summary>
public interface IClipboardService
{
    /// <returns>Whether the text was copied (a system may give no clipboard).</returns>
    Task<bool> CopyTextAsync(string text);
}
