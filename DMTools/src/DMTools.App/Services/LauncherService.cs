using Avalonia.Platform.Storage;
using DMTools.Presentation.Services;

namespace DMTools.App.Services;

/// <summary>The launcher of <see cref="ILauncherService"/>: the system's file manager and browser.</summary>
internal sealed class LauncherService(AppWindows windows) : ILauncherService
{
    public Task<bool> OpenFolderAsync(string path) =>
        Directory.Exists(path)
            ? windows.RequireMain().Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(path))
            : Task.FromResult(false);

    public Task<bool> OpenWebPageAsync(Uri page) => windows.RequireMain().Launcher.LaunchUriAsync(page);
}
