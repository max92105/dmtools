using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Sources;

namespace DMTools.Presentation.Sources;

/// <summary>
/// The boxes that choose the kinds of sources a list shows (official, homebrew, Unearthed Arcana, tweets and streams),
/// each on its own. The pages export what their list shows, so these choose what a PDF holds too.
/// </summary>
public sealed partial class SourceFilter : ObservableObject
{
    private bool _isChangingAll;

    public SourceFilter()
    {
        ShowsOfficial = ShowsHomebrew = ShowsUnearthedArcana = ShowsTweetsAndStreams = true;
    }

    /// <summary>A box was ticked or unticked (once for <see cref="ShowAll"/>).</summary>
    public event EventHandler? Changed;

    /// <summary>The published books (Player's Handbook, Xanathar's, Tasha's...) and Plane Shift.</summary>
    [ObservableProperty]
    public partial bool ShowsOfficial { get; set; }

    /// <summary>What the table created in DM Tools, and its house rules.</summary>
    [ObservableProperty]
    public partial bool ShowsHomebrew { get; set; }

    /// <summary>Playtest material (sources starting with UA).</summary>
    [ObservableProperty]
    public partial bool ShowsUnearthedArcana { get; set; }

    /// <summary>Material shared on Twitter or during live streams, never published in a book.</summary>
    [ObservableProperty]
    public partial bool ShowsTweetsAndStreams { get; set; }

    /// <summary>The kinds shown, in a sentence: "official, homebrew and Unearthed Arcana"; "no source" when none is.</summary>
    public string Description
    {
        get
        {
            List<string> shown = [.. SourceKinds.All.Where(Shows).Select(SourceKinds.Label)];
            return shown.Count switch
            {
                0 => "no source",
                1 => shown[0],
                _ => string.Join(", ", shown.Take(shown.Count - 1)) + " and " + shown[^1],
            };
        }
    }

    public bool Shows(string source) => Shows(SourceKinds.Of(source));

    public bool Shows(SourceKind kind) => kind switch
    {
        SourceKind.Homebrew => ShowsHomebrew,
        SourceKind.UnearthedArcana => ShowsUnearthedArcana,
        SourceKind.TweetsAndStreams => ShowsTweetsAndStreams,
        _ => ShowsOfficial,
    };

    /// <summary>Ticks every box (Clear Filters).</summary>
    public void ShowAll()
    {
        _isChangingAll = true;
        try
        {
            ShowsOfficial = ShowsHomebrew = ShowsUnearthedArcana = ShowsTweetsAndStreams = true;
        }
        finally
        {
            _isChangingAll = false;
        }

        OnChanged();
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName != nameof(Description) && !_isChangingAll)
        {
            OnChanged();
        }
    }

    private void OnChanged()
    {
        OnPropertyChanged(nameof(Description));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
