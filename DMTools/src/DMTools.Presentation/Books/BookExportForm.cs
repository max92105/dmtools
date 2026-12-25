using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Core.Books;
using DMTools.Presentation.Dialogs;

namespace DMTools.Presentation.Books;

/// <summary>The export dialog: the book's title (required), the footer of its pages, its introduction, and an optional scope.</summary>
public sealed partial class BookExportForm : ObservableObject, IDialogForm
{
    public const string NoTitle = "The document needs a title.";

    public BookExportForm(BookExportRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        Summary = request.Summary;
        ScopeLabel = request.ScopeLabel;
        BookTitle = request.Title;
        Footer = request.Footer ?? request.Title;
        Intro = request.Intro;
    }

    public string Title => "Export to PDF";

    public string AcceptText => "Export PDF";

    /// <summary>What is exported, in a sentence.</summary>
    public string Summary { get; }

    /// <summary>The scope box's text; null when the export has none.</summary>
    public string? ScopeLabel { get; }

    public bool HasScope => ScopeLabel is not null;

    /// <summary>On top of the first page.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAccept), nameof(Problem))]
    public partial string BookTitle { get; set; }

    /// <summary>At the bottom of every page ("Part 1 | Classes").</summary>
    [ObservableProperty]
    public partial string Footer { get; set; }

    /// <summary>Opens the document with a decorated first letter; empty for none.</summary>
    [ObservableProperty]
    public partial string Intro { get; set; }

    [ObservableProperty]
    public partial bool IsScoped { get; set; }

    public bool CanAccept => BookTitle.Trim().Length > 0;

    /// <summary>Why the form cannot be accepted; empty when it can.</summary>
    public string Problem => CanAccept ? "" : NoTitle;

    /// <summary>What was chosen, trimmed.</summary>
    public BookExportChoice Choice => new(new BookOptions(BookTitle.Trim(), Footer.Trim(), Intro.Trim()), HasScope && IsScoped);
}
