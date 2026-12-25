namespace DMTools.Presentation.Services;

/// <summary>Opens things outside DM Tools, with the system's own apps.</summary>
public interface ILauncherService
{
    /// <summary>Opens a folder in the system's file manager.</summary>
    /// <returns>Whether the system opened it (a minimal desktop may have no file manager).</returns>
    Task<bool> OpenFolderAsync(string path);

    /// <summary>Opens a web page in the system's browser.</summary>
    /// <returns>Whether the system opened it.</returns>
    Task<bool> OpenWebPageAsync(Uri page);

    /// <summary>Opens a file with the system's app for it (a PDF in the PDF viewer).</summary>
    /// <returns>Whether the system opened it.</returns>
    Task<bool> OpenFileAsync(string path);
}
