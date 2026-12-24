using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using DMTools.App.Hosting;

namespace DMTools.App.Controls;

/// <summary>
/// Shows an HTML page in the system's web view, or a short message when there is none. After the first page, a new
/// <see cref="Html"/> replaces the page's body by script: no flicker, and the scroll position stays.
/// </summary>
internal sealed partial class HtmlPreview : UserControl
{
    public static readonly StyledProperty<string?> HtmlProperty = AvaloniaProperty.Register<HtmlPreview, string?>(nameof(Html));

    private const string BodyStart = "<body>";
    private const string BodyEnd = "</body>";

    private readonly NativeWebView? _webView;
    private readonly TaskCompletionSource<string> _firstPage = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _isFirstPageLoaded;
    private string? _waitingHtml;

    public HtmlPreview()
    {
        InitializeComponent();
        if (WebViewAvailability.MissingReason() is { } reason)
        {
            UnavailableText.Text = reason;
            UnavailableText.IsVisible = true;
            _firstPage.SetException(new InvalidOperationException(reason));
            return;
        }

        _webView = new NativeWebView { Background = Brushes.Transparent };
        _webView.EnvironmentRequested += UseThePreviewsDataFolder;
        _webView.NavigationCompleted += (_, e) => OnFirstPageLoaded(e.IsSuccess);
        Host.Children.Add(_webView);
    }

    /// <summary>The page to show (a whole document: its body is between &lt;body&gt; and &lt;/body&gt;).</summary>
    public string? Html
    {
        get => GetValue(HtmlProperty);
        set => SetValue(HtmlProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == HtmlProperty && _webView is not null && !string.IsNullOrEmpty(Html))
        {
            Show(Html);
        }
    }

    /// <summary>Waits until the first page is shown (the CI smoke run checks the web view this way).</summary>
    /// <returns>The web view engine that shows it ("WebKitGtk 2.48").</returns>
    /// <exception cref="InvalidOperationException">There is no web view engine, or the page did not load.</exception>
    /// <exception cref="TimeoutException">The page was not shown within <paramref name="timeLimit"/>.</exception>
    public Task<string> WaitForFirstPageAsync(TimeSpan timeLimit) => _firstPage.Task.WaitAsync(timeLimit);

    private void Show(string html)
    {
        if (_isFirstPageLoaded && BodyOf(html) is { } body)
        {
            _ = _webView!.InvokeScript("document.body.innerHTML = " + JsonSerializer.Serialize(body) + ";");
        }
        else if (_waitingHtml is null)
        {
            _waitingHtml = html;
            _webView!.NavigateToString(html, null!);
        }
        else
        {
            _waitingHtml = html;
        }
    }

    private void OnFirstPageLoaded(bool isSuccess)
    {
        if (_isFirstPageLoaded)
        {
            return;
        }

        if (!isSuccess)
        {
            _firstPage.TrySetException(new InvalidOperationException("The web view could not show the page."));
            return;
        }

        _firstPage.TrySetResult(_webView!.AdapterInfo is { } engine ? engine.Type + " " + engine.Version : "the system web view");
        string? shown = _waitingHtml;
        _isFirstPageLoaded = true;
        _waitingHtml = null;
        // The page may have changed while the first one loaded.
        if (Html is { } latest && latest != shown)
        {
            Show(latest);
        }
    }

    private static string? BodyOf(string html)
    {
        int start = html.IndexOf(BodyStart, StringComparison.Ordinal);
        int end = html.LastIndexOf(BodyEnd, StringComparison.Ordinal);
        return start < 0 || end < start ? null : html[(start + BodyStart.Length)..end];
    }

    // The web view keeps its data (cache, settings) in the preview's folder, never next to the program.
    private static void UseThePreviewsDataFolder(object? sender, WebViewEnvironmentRequestedEventArgs e)
    {
        string folder = PreviewFolders.ForCurrentUser().WebView;
        switch (e)
        {
            case WindowsWebView2EnvironmentRequestedEventArgs webView2:
                webView2.UserDataFolder = folder;
                break;
            case GtkWebViewEnvironmentRequestedEventArgs gtk:
                gtk.BaseDataDirectory = Path.Combine(folder, "data");
                gtk.BaseCacheDirectory = Path.Combine(folder, "cache");
                break;
            case LinuxWpeWebViewEnvironmentRequestedEventArgs wpe:
                wpe.DataDirectory = Path.Combine(folder, "data");
                wpe.CacheDirectory = Path.Combine(folder, "cache");
                break;
        }
    }
}
