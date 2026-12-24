using Avalonia.Platform;
using DMTools.Infrastructure.Linux;

namespace DMTools.App.Controls;

/// <summary>
/// Whether this computer has a web view engine for the previews: WebView2 on Windows, WKWebView on macOS, WPE or
/// WebKitGTK 4.1 on Linux (Avalonia's choices, in its order).
/// </summary>
internal static class WebViewAvailability
{
    /// <summary>The engine the previews use, with its version ("WebView2 159.0.4402.78"); null when there is none.</summary>
    public static string? InstalledEngine() =>
        EnginesOfThisSystem().Select(WebViewAdapterInfo.GetAdapterInfo).FirstOrDefault(engine => engine.IsSupported && engine.IsInstalled) is { } installed
            ? (installed.Type + " " + installed.Version).Trim()
            : null;

    /// <summary>Why there is no engine; null when there is one.</summary>
    public static string? MissingReason()
    {
        DetailedWebViewAdapterInfo[] candidates = [.. EnginesOfThisSystem().Select(WebViewAdapterInfo.GetAdapterInfo)];
        if (candidates.Any(engine => engine.IsSupported && engine.IsInstalled))
        {
            return null;
        }

        string reasons = string.Join(" ", candidates.Select(engine => engine.UnavailableReason).Where(reason => !string.IsNullOrEmpty(reason)));
        string install = LinuxPackageCommand.ForThisComputer() is { } command ? "The preview needs WebKitGTK 4.1: " + command + "." : "The preview needs the system's web view.";
        return install + " Configuration shows what is missing. " + reasons;
    }

    private static WebViewAdapterType[] EnginesOfThisSystem() =>
        OperatingSystem.IsWindows() ? [WebViewAdapterType.WebView2]
        : OperatingSystem.IsMacOS() ? [WebViewAdapterType.WkWebView]
        : [WebViewAdapterType.WpeWebKit, WebViewAdapterType.WebKitGtk];
}
