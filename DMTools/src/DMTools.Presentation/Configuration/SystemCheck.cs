using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Books;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Services;

namespace DMTools.Presentation.Configuration;

/// <summary>
/// What a friend sends when something does not work: the version and system, where the data and the log are, and the
/// state of the web view, each with what to do about it. "Copy report" copies it all as text.
/// </summary>
public sealed partial class SystemCheck
{
    private readonly ILauncherService _launcher;
    private readonly IClipboardService _clipboard;
    private readonly INoticeService _notices;

    public SystemCheck(ISystemFacts facts, ILauncherService launcher, IClipboardService clipboard, INoticeService notices)
    {
        ArgumentNullException.ThrowIfNull(facts);
        _launcher = launcher;
        _clipboard = clipboard;
        _notices = notices;
        Lines =
        [
            new("DM Tools", CheckStatus.Fine, facts.Version + " on " + facts.OperatingSystem),
            new("Database", CheckStatus.Fine, facts.DatabasePath, "Open folder", OpenFolder(Path.GetDirectoryName(facts.DatabasePath) ?? facts.DatabasePath)),
            new("Log", CheckStatus.Fine, facts.LogFolder, "Open folder", OpenFolder(facts.LogFolder)),
            WebViewLine(facts.WebView),
            PdfLine(facts.PdfBrowser),
        ];
    }

    /// <summary>The PDF line when no browser can print: the exports say the same.</summary>
    public const string NoPdfBrowser = PdfEngineNotFoundException.DefaultMessage;

    private const string PdfName = "PDF engine (exports)";

    public IReadOnlyList<SystemCheckLine> Lines { get; }

    /// <summary>Every line as text.</summary>
    public string Report => string.Join(Environment.NewLine, Lines.Select(line => line.ReportLine));

    [RelayCommand]
    private async Task CopyReportAsync() => await CopyAsync(Report, "Report copied.");

    private SystemCheckLine WebViewLine(WebViewFacts webView)
    {
        const string Name = "Web view (previews)";
        if (webView.IsInstalled)
        {
            return new SystemCheckLine(Name, CheckStatus.Fine, webView.Engine!);
        }

        if (webView.InstallCommand is { } command)
        {
            return new SystemCheckLine(Name, CheckStatus.Warning, "Not installed. To install it: " + command, "Copy command",
                new AsyncRelayCommand(() => CopyAsync(command, "Command copied.")));
        }

        string missing = "Not installed: the previews stay empty. " + webView.MissingReason;
        return webView.DownloadPage is { } page
            ? new SystemCheckLine(Name, CheckStatus.Warning, missing, "Get it", new AsyncRelayCommand(() => OpenPageAsync(page)))
            : new SystemCheckLine(Name, CheckStatus.Warning, missing);
    }

    private SystemCheckLine PdfLine(string? browser) =>
        browser is null
            ? new SystemCheckLine(PdfName, CheckStatus.Warning, NoPdfBrowser, "Get Chrome",
                new AsyncRelayCommand(() => OpenPageAsync(PdfEngineNotFoundException.BrowserDownloadPage)))
            : new SystemCheckLine(PdfName, CheckStatus.Fine, browser);

    private AsyncRelayCommand OpenFolder(string folder) => new(async () =>
    {
        if (!await _launcher.OpenFolderAsync(folder))
        {
            _notices.Show("The system could not open the folder: " + folder);
        }
    });

    private async Task OpenPageAsync(Uri page)
    {
        if (!await _launcher.OpenWebPageAsync(page))
        {
            _notices.Show("The system could not open " + page);
        }
    }

    private async Task CopyAsync(string text, string done) =>
        _notices.Show(await _clipboard.CopyTextAsync(text) ? done : "The system gave no clipboard: select the text and copy it.");
}
