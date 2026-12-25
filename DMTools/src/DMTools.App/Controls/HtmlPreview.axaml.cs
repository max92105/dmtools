using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using DMTools.Core;

namespace DMTools.App.Controls;

/// <summary>
/// Shows an HTML page in the system's web view, or a short message when there is none. After the first page, a new
/// <see cref="Html"/> replaces the page's body by script: no flicker, and the scroll position stays, unless the
/// <see cref="PageKey"/> changed (another monster's stat block opens at its top).
/// </summary>
internal sealed partial class HtmlPreview : UserControl
{
    public static readonly StyledProperty<string?> HtmlProperty = AvaloniaProperty.Register<HtmlPreview, string?>(nameof(Html));

    public static readonly StyledProperty<string?> PageKeyProperty = AvaloniaProperty.Register<HtmlPreview, string?>(nameof(PageKey));

    private const string BodyStart = "<body";
    private const string BodyEnd = "</body>";
    private const string NotShown = "The preview could not be shown.";

    private readonly NativeWebView? _webView;
    private readonly TaskCompletionSource<string> _firstPage = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _isFirstPageLoaded;
    private string? _waitingHtml;
    private string? _shownKey;

    public HtmlPreview()
    {
        InitializeComponent();
        // Nobody may wait for the first page (on a computer without a web view): its failure is not an error to report.
        _ = _firstPage.Task.ContinueWith(page => page.Exception, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);
        if (WebViewAvailability.MissingReason() is { } reason)
        {
            UnavailableText.Text = reason;
            UnavailableText.IsVisible = true;
            _firstPage.SetException(new InvalidOperationException(reason));
            return;
        }

        _webView = new NativeWebView { Background = Brushes.Transparent };
        _webView.EnvironmentRequested += UseTheUsersDataFolder;
        _webView.NavigationCompleted += (_, e) => OnFirstPageLoaded(e.IsSuccess);
        // The engine can be created again (moved to another window) or its process restarted: the page is shown again.
        _webView.AdapterCreated += (_, _) => ShowAgainIfShownBefore();
        _webView.ProcessTerminated += (_, _) => ShowAgainIfShownBefore();
        Host.Children.Add(_webView);
    }

    /// <summary>The page to show (a whole document: its body is between &lt;body ...&gt; and &lt;/body&gt;).</summary>
    public string? Html
    {
        get => GetValue(HtmlProperty);
        set => SetValue(HtmlProperty, value);
    }

    /// <summary>What the page is (a monster's id): a new one is shown from its top; null keeps the scroll always.</summary>
    public string? PageKey
    {
        get => GetValue(PageKeyProperty);
        set => SetValue(PageKeyProperty, value);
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
            // A failed update leaves the last page; the next edit tries again.
            string toTop = PageKey != _shownKey ? " window.scrollTo(0, 0);" : "";
            _shownKey = PageKey;
            _ = _webView!.InvokeScript("document.body.innerHTML = " + JsonSerializer.Serialize(body) + ";" + toTop)
                .ContinueWith(update => update.Exception, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);
        }
        else if (_waitingHtml is null)
        {
            _shownKey = PageKey;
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
            _waitingHtml = null;
            _webView!.IsVisible = false;
            UnavailableText.Text = NotShown;
            UnavailableText.IsVisible = true;
            _firstPage.TrySetException(new InvalidOperationException(NotShown));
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

    private void ShowAgainIfShownBefore()
    {
        if (!_isFirstPageLoaded)
        {
            return;
        }

        _isFirstPageLoaded = false;
        _waitingHtml = null;
        if (!string.IsNullOrEmpty(Html))
        {
            Show(Html);
        }
    }

    // The body's attributes (a class) stay on the page: only what is inside it is replaced.
    private static string? BodyOf(string html)
    {
        int tag = html.IndexOf(BodyStart, StringComparison.Ordinal);
        int start = tag < 0 ? -1 : html.IndexOf('>', tag);
        int end = html.LastIndexOf(BodyEnd, StringComparison.Ordinal);
        return start < 0 || end < start ? null : html[(start + 1)..end];
    }

    // The web view keeps its data (cache, settings) in the user's DM Tools folder, never next to the program.
    private static void UseTheUsersDataFolder(object? sender, WebViewEnvironmentRequestedEventArgs e)
    {
        // A sub-folder: the WPF app's web view, with other options, used the folder itself (its old data may still be there).
        string folder = Path.Combine(UserFolders.ForCurrentUser().WebView, "App");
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
