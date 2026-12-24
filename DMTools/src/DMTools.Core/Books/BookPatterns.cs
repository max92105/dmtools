using System.Text.RegularExpressions;

namespace DMTools.Core.Books;

/// <summary>The patterns of the plain-text descriptions, shared by the parser and the HTML of the blocks.</summary>
internal static partial class BookPatterns
{
    /// <summary>"Note: text" opens a note box (up to the next blank line).</summary>
    [GeneratedRegex(@"^note\s*:\s*(.*)$", RegexOptions.IgnoreCase)]
    public static partial Regex NoteStart();

    /// <summary>"Sidebar: Title" opens a titled box (up to the next blank line).</summary>
    [GeneratedRegex(@"^sidebar\s*:\s*(.*)$", RegexOptions.IgnoreCase)]
    public static partial Regex SidebarStart();

    [GeneratedRegex(@"^(#{1,3})\s+(.+)$")]
    public static partial Regex Heading();

    [GeneratedRegex(@"^>\s?(.*)$")]
    public static partial Regex QuoteLine();

    /// <summary>The last line of a quote: "— Seret, archwizard".</summary>
    [GeneratedRegex(@"^[—–]\s*(.+)$")]
    public static partial Regex QuoteAuthor();

    /// <summary>"Spell save DC = 8 + your proficiency bonus + ...".</summary>
    [GeneratedRegex(@"^(?<name>[A-Z][\w ]{0,40}?(?:save DC|attack modifier))\s+=\s+(?<rest>.+)$")]
    public static partial Regex Formula();

    [GeneratedRegex(@"^[•\-\*]\s+(.*)$")]
    public static partial Regex Bullet();

    /// <summary>1 to 8 words, each capitalised (or a short joining word), then '.' or ':': "Quick Fingers. ...".</summary>
    [GeneratedRegex(@"^(?<title>[A-Z0-9][\w'’\-/]*(?:\s+(?:[A-Z0-9(][\w'’\-/)]*|of|the|and|or|to|a|an|in|on|with|for|from|per|into|by|at|as|vs)){0,7})(?<punct>[.:])(?:\s+(?<rest>.*))?$")]
    public static partial Regex RunIn();

    /// <summary>*Words between asterisks*: spell names, which the book prints in italics.</summary>
    [GeneratedRegex(@"\*([^*\n]+?)\*")]
    public static partial Regex Emphasis();

    /// <summary>A straight quotation mark that opens a quotation.</summary>
    [GeneratedRegex(@"(^|[\s(\[{—–/])""")]
    public static partial Regex OpeningQuote();
}
