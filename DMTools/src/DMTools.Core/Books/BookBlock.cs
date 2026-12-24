namespace DMTools.Core.Books;

/// <summary>One block of a description, as it is laid out in the book.</summary>
public sealed record BookBlock
{
    public BookBlockKind Kind { get; init; }

    /// <summary>The text of a paragraph or list item; the title of a table or sidebar.</summary>
    public string Text { get; init; } = "";

    /// <summary>The paragraphs of a note or quote, or the rows of a table (cells separated by '|').</summary>
    public IReadOnlyList<string> Lines { get; init; } = [];

    /// <summary>A heading: 1 for "## Title", 2 for "### Title".</summary>
    public int Level { get; init; }

    /// <summary>A note: true for a titled "Sidebar:" box (its <see cref="Text"/> is the title).</summary>
    public bool IsSidebar { get; init; }

    /// <summary>A quote: its author ("Seret, archwizard"); empty when there is none.</summary>
    public string By { get; init; } = "";

    public static BookBlock Paragraph(string text) => new() { Kind = BookBlockKind.Paragraph, Text = text };

    public static BookBlock Bullet(string text) => new() { Kind = BookBlockKind.Bullet, Text = text };

    public static BookBlock Option(string text) => new() { Kind = BookBlockKind.Option, Text = text };
}
