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

        Assert.Equal(["DM Tools", "Database", "Log", "Web view (previews)"], check.Lines.Select(line => line.Name));
        Assert.DoesNotContain(check.Lines, line => line.IsWarning);
        Assert.Equal("1.2.0 on Windows 11 (X64)", check.Lines[0].Detail);
    }

    [Fact]
    public async Task On_Linux_without_WebKitGTK_the_command_is_given_and_copied()
    {
        SystemCheckLine webView = Check(new WebViewFacts(null, "libwebkit2gtk not found.", "sudo apt install libwebkit2gtk-4.1-0", null)).Lines[^1];

        Assert.True(webView.IsWarning);
        Assert.Contains("sudo apt install libwebkit2gtk-4.1-0", webView.Detail, StringComparison.Ordinal);
        await webView.Action!.ExecuteAsync(null);
        Assert.Equal(["sudo apt install libwebkit2gtk-4.1-0"], _outside.Copied);
    }

    [Fact]
    public void On_a_Linux_without_a_known_command_the_advice_is_given_without_a_copy_button()
    {
        SystemCheckLine webView = Check(new WebViewFacts(null, "Install WebKitGTK 4.1 with your distribution's package manager.", null, null)).Lines[^1];

        Assert.True(webView.IsWarning);
        Assert.False(webView.HasAction);
        Assert.Contains("package manager", webView.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task On_Windows_without_WebView2_the_download_page_opens()
    {
        var page = new Uri("https://developer.microsoft.com/microsoft-edge/webview2/");
        SystemCheckLine webView = Check(new WebViewFacts(null, "Not installed.", null, page)).Lines[^1];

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

    private SystemCheck Check(WebViewFacts webView) => new(new FixedSystemFacts(webView), _outside, _outside, _notices);
}
