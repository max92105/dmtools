using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Presentation.Threading;

namespace DMTools.Presentation.Notices;

/// <summary>
/// The notice shown in the main window's status area (never over the page: a web view there would hide it), cleared
/// <see cref="ShowFor"/> after the last one.
/// </summary>
public sealed partial class NoticeBoard : ObservableObject, INoticeService, IDisposable
{
    public static readonly TimeSpan ShowFor = TimeSpan.FromSeconds(4);

    private readonly DelayedAction _clear;

    /// <param name="time">The clock (tests use a fake one).</param>
    public NoticeBoard(TimeProvider time)
    {
        _clear = new DelayedAction(time, ShowFor, () => Notice = "");
        Notice = "";
    }

    /// <summary>The notice shown; empty when there is none.</summary>
    [ObservableProperty]
    public partial string Notice { get; private set; }

    public void Show(string message)
    {
        Notice = message;
        _clear.Restart();
    }

    public void Dispose() => _clear.Dispose();
}
