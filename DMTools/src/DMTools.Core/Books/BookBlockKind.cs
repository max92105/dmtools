namespace DMTools.Core.Books;

/// <summary>What a block of a description is, as the books lay it out.</summary>
public enum BookBlockKind
{
    Paragraph,

    /// <summary>A "• " item of a list.</summary>
    Bullet,

    /// <summary>A bullet nested under a benefit that ends with ":" (made by the feat layout, never parsed).</summary>
    Option,

    /// <summary>A line starting with "+", kept as written in a list.</summary>
    PlainItem,

    /// <summary>"a | b | c" rows, with an optional title.</summary>
    Table,

    /// <summary>A "Note:" box, or a titled "Sidebar:" box.</summary>
    Note,

    /// <summary>"## Title" or "### Title".</summary>
    Heading,

    /// <summary>"&gt; " lines, with an optional author.</summary>
    Quote,

    /// <summary>A centered formula: "Spell save DC = 8 + ...".</summary>
    Formula,
}
