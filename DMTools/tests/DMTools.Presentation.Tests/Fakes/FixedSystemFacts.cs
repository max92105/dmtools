using DMTools.Presentation.Configuration;

namespace DMTools.Presentation.Tests.Fakes;

/// <summary>A computer whose facts the test chooses.</summary>
internal sealed class FixedSystemFacts(WebViewFacts? webView = null, string? pdfBrowser = FixedSystemFacts.Edge) : ISystemFacts
{
    public const string Edge = "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe";

    public string Version => "1.2.0";

    public string OperatingSystem => "Windows 11 (X64)";

    public string DatabasePath => "C:/data/DMTools/DmToolDatabase.db";

    public string LogFolder => "C:/data/DMTools/Logs";

    public WebViewFacts WebView { get; } = webView ?? new WebViewFacts("WebView2 159.0", "", null, null);

    public string? PdfBrowser => pdfBrowser;
}
