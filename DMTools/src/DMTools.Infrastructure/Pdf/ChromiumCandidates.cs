namespace DMTools.Infrastructure.Pdf;

/// <summary>
/// Where a Chromium browser that prints PDF documents is installed on each system (Edge, Chrome, Chromium, Brave), in
/// the order to try them. Pure: the folders come from the caller, so every system's list is tested on any system.
/// </summary>
internal static class ChromiumCandidates
{
    /// <summary>The program folders' browsers, Edge first (it is on every Windows 10 and 11).</summary>
    public static IReadOnlyList<string> Windows(string programFilesX86, string programFiles, string localApplicationData)
    {
        string[] roots = [programFilesX86, programFiles, localApplicationData];
        string[] installations =
        [
            Path.Combine("Microsoft", "Edge", "Application", "msedge.exe"),
            Path.Combine("Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine("Chromium", "Application", "chrome.exe"),
            Path.Combine("BraveSoftware", "Brave-Browser", "Application", "brave.exe"),
        ];
        return [.. installations.SelectMany(installation => roots.Where(root => root.Length > 0).Select(root => Path.Combine(root, installation)))];
    }

    /// <summary>The applications of the computer, then the user's own.</summary>
    public static IReadOnlyList<string> MacOS(string home)
    {
        string[] applications = ["Microsoft Edge", "Google Chrome", "Chromium", "Brave Browser"];
        string[] folders = ["/Applications", Path.Combine(home, "Applications")];
        return [.. folders.SelectMany(folder => applications.Select(application =>
            Path.Combine(folder, application + ".app", "Contents", "MacOS", application)))];
    }

    /// <summary>
    /// The browsers' commands in the folders of the PATH. Snap packages are left out: they cannot read the temporary
    /// files the page is printed from.
    /// </summary>
    public static IReadOnlyList<string> Linux(string path)
    {
        string[] commands = ["microsoft-edge", "microsoft-edge-stable", "google-chrome", "google-chrome-stable", "chromium", "chromium-browser", "brave-browser"];
        IEnumerable<string> folders = path.Split(':', StringSplitOptions.RemoveEmptyEntries).Where(folder => !IsSnapFolder(folder)).Distinct();
        return [.. commands.SelectMany(command => folders.Select(folder => Path.Combine(folder, command)))];
    }

    public static bool IsSnapFolder(string folder) => folder.StartsWith("/snap/", StringComparison.Ordinal) || folder == "/snap";
}
