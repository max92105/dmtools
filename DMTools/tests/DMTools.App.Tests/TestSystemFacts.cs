using DMTools.Presentation.Configuration;

namespace DMTools.App.Tests;

/// <summary>A computer whose facts the tests choose (the app's own would read this machine).</summary>
internal sealed class TestSystemFacts : ISystemFacts
{
    public string Version => "1.2.0";

    public string OperatingSystem => "Test system (X64)";

    public string DatabasePath => "/data/DMTools/DmToolDatabase.db";

    public string LogFolder => "/data/DMTools/Logs";

    public WebViewFacts WebView { get; } = new("WebView2 159.0", "", null, null);

    public string? PdfBrowser => "/usr/bin/chromium";
}
