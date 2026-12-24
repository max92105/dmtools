using Avalonia.Platform;

namespace DMTools.App.Controls;

/// <summary>
/// Whether this computer has a web view engine for the previews: WebView2 on Windows, WKWebView on macOS, WPE or
/// WebKitGTK 4.1 on Linux (Avalonia's choices, in its order).
/// </summary>
internal static class WebViewAvailability
{
    /// <summary>Why there is no engine; null when there is one.</summary>
    public static string? MissingReason()
    {
        DetailedWebViewAdapterInfo[] candidates = [.. EnginesOfThisSystem().Select(WebViewAdapterInfo.GetAdapterInfo)];
        if (candidates.Any(engine => engine.IsSupported && engine.IsInstalled))
        {
            return null;
        }

        string reasons = string.Join(" ", candidates.Select(engine => engine.UnavailableReason).Where(reason => !string.IsNullOrEmpty(reason)));
        return OperatingSystem.IsLinux()
            ? "The preview needs WebKitGTK 4.1 (on Ubuntu or Debian: sudo apt install libwebkit2gtk-4.1-0). " + reasons
            : "The preview needs the system's web view. " + reasons;
    }

    private static WebViewAdapterType[] EnginesOfThisSystem() =>
        OperatingSystem.IsWindows() ? [WebViewAdapterType.WebView2]
        : OperatingSystem.IsMacOS() ? [WebViewAdapterType.WkWebView]
        : [WebViewAdapterType.WpeWebKit, WebViewAdapterType.WebKitGtk];
}
