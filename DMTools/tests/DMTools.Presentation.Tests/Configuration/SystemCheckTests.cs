using DMTools.Core.Books;
using DMTools.Presentation.Configuration;
using DMTools.Presentation.Tests.Fakes;

namespace DMTools.Presentation.Tests.Configuration;

public sealed class SystemCheckTests
{
    private readonly RecordedOutside _outside = new();
    private readonly RecordedNotices _notices = new();

    [Fact]
    public void With_everything_installed_every_line_is_fine()
    {
        SystemCheck check = Check(new WebViewFacts("WebView2 159.0", "", null, null));

        Assert.Equal(["DM Tools", "Database", "Log", "Web view (previews)", "PDF engine (exports)"], check.Lines.Select(line => line.Name));
        Assert.DoesNotContain(check.Lines, line => line.IsWarning);
        Assert.Equal("1.2.0 on Windows 11 (X64)", check.Lines[0].Detail);
    }

    [Fact]
    public async Task On_Linux_without_WebKitGTK_the_command_is_given_and_copied()
    {
        SystemCheckLine webView = Check(new WebViewFacts(null, "libwebkit2gtk not found.", "sudo apt install libwebkit2gtk-4.1-0", null)).Lines.Single(IsWebView);

        Assert.True(webView.IsWarning);
        Assert.Contains("sudo apt install libwebkit2gtk-4.1-0", webView.Detail, StringComparison.Ordinal);
        await webView.Action!.ExecuteAsync(null);
        Assert.Equal(["sudo apt install libwebkit2gtk-4.1-0"], _outside.Copied);
    }

    [Fact]
    public void On_a_Linux_without_a_known_command_the_advice_is_given_without_a_copy_button()
    {
        SystemCheckLine webView = Check(new WebViewFacts(null, "Install WebKitGTK 4.1 with your distribution's package manager.", null, null)).Lines.Single(IsWebView);

        Assert.True(webView.IsWarning);
        Assert.False(webView.HasAction);
        Assert.Contains("package manager", webView.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task On_Windows_without_WebView2_the_download_page_opens()
    {
        var page = new Uri("https://developer.microsoft.com/microsoft-edge/webview2/");
        SystemCheckLine webView = Check(new WebViewFacts(null, "Not installed.", null, page)).Lines.Single(IsWebView);

        await webView.Action!.ExecuteAsync(null);

        Assert.Equal([page.ToString()], _outside.Opened);
    }

    [Fact]
    public async Task The_log_folder_opens_and_a_refusal_is_told()
    {
        SystemCheckLine log = Check(new WebViewFacts("WebView2", "", null, null)).Lines.Single(line => line.Name == "Log");

        await log.Action!.ExecuteAsync(null);
        Assert.Equal(["C:/data/DMTools/Logs"], _outside.Opened);

        _outside.Fails = true;
        await log.Action!.ExecuteAsync(null);
        Assert.Single(_notices.Shown);
    }

    [Fact]
    public async Task The_report_is_every_line_with_warnings_marked()
    {
        SystemCheck check = Check(new WebViewFacts(null, "None.", null, null));

        await check.CopyReportCommand.ExecuteAsync(null);

        string report = Assert.Single(_outside.Copied);
        Assert.StartsWith("DM Tools: 1.2.0 on Windows 11 (X64)", report, StringComparison.Ordinal);
        Assert.Contains("[!] Web view (previews): Not installed", report, StringComparison.Ordinal);
    }

    [Fact]
    public void The_browser_that_prints_the_PDF_is_shown()
    {
        SystemCheckLine pdf = Check(new WebViewFacts("WebView2", "", null, null)).Lines[^1];

        Assert.False(pdf.IsWarning);
        Assert.Equal(FixedSystemFacts.Edge, pdf.Detail);
    }

    [Fact]
    public async Task Without_a_browser_the_PDF_line_says_what_to_install_and_opens_Chrome_s_page()
    {
        SystemCheckLine pdf = new SystemCheck(new FixedSystemFacts(pdfBrowser: null), _outside, _outside, _notices).Lines[^1];

        Assert.True(pdf.IsWarning);
        Assert.Equal(SystemCheck.NoPdfBrowser, pdf.Detail);
        Assert.Equal("Get Chrome", pdf.ActionText);
        await pdf.Action!.ExecuteAsync(null);
        Assert.Equal([PdfEngineNotFoundException.BrowserDownloadPage.ToString()], _outside.Opened);
    }

    private static bool IsWebView(SystemCheckLine line) => line.Name == "Web view (previews)";

    private SystemCheck Check(WebViewFacts webView) => new(new FixedSystemFacts(webView), _outside, _outside, _notices);
}
