using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Presentation.Threading;

namespace DMTools.Presentation.Editing;

/// <summary>
/// The live preview of an editor: the page drawn again once editing pauses, so typing stays smooth. The page is HTML
/// for the app's web view.
/// </summary>
public sealed partial class LivePreview : ObservableObject, IDisposable
{
    /// <summary>How long editing must pause before the preview is drawn again.</summary>
    public static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(400);

    private readonly DelayedAction _redraw;
    private readonly Func<string> _draw;

    /// <param name="time">The clock (tests use a fake one).</param>
    /// <param name="draw">Gives the page as it should look now.</param>
    public LivePreview(TimeProvider time, Func<string> draw)
    {
        _draw = draw;
        _redraw = new DelayedAction(time, Pause, DrawNow);
        Html = "";
    }

    /// <summary>The page shown; empty before the first drawing.</summary>
    [ObservableProperty]
    public partial string Html { get; private set; }

    /// <summary>Draws the page again once editing pauses.</summary>
    public void DrawSoon() => _redraw.Restart();

    /// <summary>Draws the page now (when an editor opens).</summary>
    public void DrawNow() => Html = _draw();

    public void Dispose() => _redraw.Dispose();
}
