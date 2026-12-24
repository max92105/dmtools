namespace DMTools.Presentation.Configuration;

/// <summary>The web view of the previews on this computer.</summary>
/// <param name="Engine">"WebView2 159.0.4402.78"; null when none is installed.</param>
/// <param name="MissingReason">Why there is none, as the engine says it; empty when it is installed.</param>
/// <param name="InstallCommand">On Linux, what to type to install WebKitGTK; null elsewhere.</param>
/// <param name="DownloadPage">Where to get it (Windows: the WebView2 Runtime); null when none applies.</param>
public sealed record WebViewFacts(string? Engine, string MissingReason, string? InstallCommand, Uri? DownloadPage)
{
    public bool IsInstalled => Engine is not null;
}
