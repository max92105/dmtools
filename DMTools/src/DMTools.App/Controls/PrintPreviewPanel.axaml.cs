using Avalonia;
using Avalonia.Controls;
using DMTools.Presentation.Books;

namespace DMTools.App.Controls;

/// <summary>The print preview of an editor: the entry as the PDF prints it, then its print checks and a note.</summary>
internal sealed partial class PrintPreviewPanel : UserControl
{
    public static readonly StyledProperty<string?> HtmlProperty = AvaloniaProperty.Register<PrintPreviewPanel, string?>(nameof(Html));

    public static readonly StyledProperty<PrintChecks?> ChecksProperty = AvaloniaProperty.Register<PrintPreviewPanel, PrintChecks?>(nameof(Checks));

    public static readonly StyledProperty<string> NoteProperty = AvaloniaProperty.Register<PrintPreviewPanel, string>(nameof(Note), "");

    public PrintPreviewPanel() => InitializeComponent();

    /// <summary>The page of the preview.</summary>
    public string? Html
    {
        get => GetValue(HtmlProperty);
        set => SetValue(HtmlProperty, value);
    }

    public PrintChecks? Checks
    {
        get => GetValue(ChecksProperty);
        set => SetValue(ChecksProperty, value);
    }

    /// <summary>Under the checks: what happens on save ("Spacing and punctuation are tidied...").</summary>
    public string Note
    {
        get => GetValue(NoteProperty);
        set => SetValue(NoteProperty, value);
    }
}
