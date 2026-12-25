using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using DMTools.Core.Books;

namespace DMTools.App.Controls;

/// <summary>
/// A text written in the book's conventions (BookText), with the app's controls: headings, paragraphs with *italics*,
/// bullets, quotes, notes and sidebars, tables as lines; selectable; styled by the theme's "book" classes.
/// </summary>
internal sealed class BookTextView : StackPanel
{
    public static readonly StyledProperty<IReadOnlyList<BookBlock>?> BlocksProperty =
        AvaloniaProperty.Register<BookTextView, IReadOnlyList<BookBlock>?>(nameof(Blocks));

    public static readonly StyledProperty<bool> IsAsideProperty = AvaloniaProperty.Register<BookTextView, bool>(nameof(IsAside));

    private const string Bullet = "• ";

    public IReadOnlyList<BookBlock>? Blocks
    {
        get => GetValue(BlocksProperty);
        set => SetValue(BlocksProperty, value);
    }

    /// <summary>In italics, softer (the class's "About").</summary>
    public bool IsAside
    {
        get => GetValue(IsAsideProperty);
        set => SetValue(IsAsideProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BlocksProperty || change.Property == IsAsideProperty)
        {
            Children.Clear();
            foreach (BookBlock block in Blocks ?? [])
            {
                Children.Add(Build(block));
            }
        }
    }

    private Control Build(BookBlock block) => block.Kind switch
    {
        BookBlockKind.Heading => Text(block.Text, block.Level <= 1 ? "bookHeading" : "bookSubheading"),
        BookBlockKind.Bullet => Indented(Paragraph(Bullet + block.Text), 12),
        BookBlockKind.Option => Indented(Paragraph(Bullet + block.Text), 28),
        BookBlockKind.Quote => Quote(block),
        BookBlockKind.Note => Note(block),
        BookBlockKind.Table => Paragraph(string.Join("\n", (block.Text.Length > 0 ? [block.Text] : Array.Empty<string>()).Concat(block.Lines))),
        _ => Paragraph(block.Text),
    };

    private static SelectableTextBlock Text(string text, string styleClass)
    {
        var control = new SelectableTextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
        control.Classes.Add(styleClass);
        return control;
    }

    /// <summary>A paragraph whose *words between asterisks* are in italics.</summary>
    private SelectableTextBlock Paragraph(string text)
    {
        var paragraph = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap, Inlines = [] };
        paragraph.Classes.Add(IsAside ? "bookAside" : "bookParagraph");
        foreach (TextRun run in BookText.Runs(text))
        {
            paragraph.Inlines.Add(new Run(run.Text) { FontStyle = run.IsItalic ? FontStyle.Italic : FontStyle.Normal });
        }

        return paragraph;
    }

    private static Control Indented(Control control, double left)
    {
        control.Margin = new Thickness(left, 1, 0, 1);
        return control;
    }

    private StackPanel Quote(BookBlock block)
    {
        var quote = new StackPanel();
        quote.Classes.Add("bookQuote");
        quote.Children.Add(Paragraph(string.Join("\n", block.Lines)));
        if (block.By.Length > 0)
        {
            SelectableTextBlock by = Paragraph("— " + block.By);
            by.HorizontalAlignment = HorizontalAlignment.Right;
            quote.Children.Add(by);
        }

        return quote;
    }

    /// <summary>A "Note:" box, or a titled sidebar, with its own blocks inside.</summary>
    private Border Note(BookBlock block)
    {
        var inside = new StackPanel();
        string title = block.IsSidebar ? block.Text : "Note";
        if (title.Length > 0)
        {
            inside.Children.Add(Text(title, "bookNoteTitle"));
        }

        inside.Children.Add(new BookTextView { IsAside = IsAside, Blocks = BookText.Parse(string.Join("\n", block.Lines)) });
        var note = new Border { Child = inside };
        note.Classes.Add("bookNote");
        return note;
    }
}
