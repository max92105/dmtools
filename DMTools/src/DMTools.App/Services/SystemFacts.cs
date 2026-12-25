using System.Runtime.InteropServices;
using DMTools.App.Controls;
using DMTools.Core;
using DMTools.Infrastructure.Linux;
using DMTools.Infrastructure.Pdf;
using DMTools.Persistence;
using DMTools.Presentation.Configuration;

namespace DMTools.App.Services;

/// <summary>The facts of <see cref="ISystemFacts"/>, gathered from every part of the app.</summary>
internal sealed class SystemFacts(DatabaseLocation database, UserFolders folders, ChromiumLocator browsers) : ISystemFacts
{
    private static readonly Uri WebView2Runtime = new("https://developer.microsoft.com/microsoft-edge/webview2/");

    public string Version { get; } = AppVersion.Of(typeof(SystemFacts).Assembly);

    public string OperatingSystem { get; } = $"{RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})";

    public string DatabasePath => database.DatabasePath;

    public string LogFolder => folders.Logs;

    public string? PdfBrowser => browsers.Find();

    public WebViewFacts WebView => WebViewAvailability.InstalledEngine() is { } engine
        ? new WebViewFacts(engine, "", null, null)
        : new WebViewFacts(
            null,
            (global::System.OperatingSystem.IsLinux() && LinuxPackageCommand.ForThisComputer() is null ? LinuxPackageCommand.General + " " : "")
            + WebViewAvailability.EngineReasons(),
            LinuxPackageCommand.ForThisComputer(),
            global::System.OperatingSystem.IsWindows() ? WebView2Runtime : null);
}
