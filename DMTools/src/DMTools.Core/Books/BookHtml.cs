using System.Net;
using System.Text;

namespace DMTools.Core.Books;

/// <summary>The HTML of book blocks, with the classes of the book style (Books/Template/book.css).</summary>
public static class BookHtml
{
    /// <summary>The tag of a "## " heading: h3, the book's underlined heading.</summary>
    public const int DefaultHeadingTag = 3;

    private const int HighestHeadingTag = 2;
    private const int LowestHeadingTag = 4;

    /// <param name="block">The block.</param>
    /// <param name="headingTag">The tag of a "## " heading; a "### " one is a level below. Never below h4.</param>
    public static string Block(BookBlock block, int headingTag = DefaultHeadingTag) => block.Kind switch
    {
        BookBlockKind.Heading => Heading(block, headingTag),
        BookBlockKind.Quote => Quote(block),
        BookBlockKind.Formula => Formula(block),
        BookBlockKind.Bullet => "<p class=\"li\">" + Inline(block.Text) + "</p>",
        BookBlockKind.Option => "<p class=\"li sub\">" + Inline(block.Text) + "</p>",
        BookBlockKind.PlainItem => "<p class=\"li plain\">" + Inline(block.Text) + "</p>",
        BookBlockKind.Table => Table(block),
        BookBlockKind.Note => Note(block, headingTag),
        _ => "<p>" + Inline(block.Text) + "</p>",
    };

    /// <summary>Escapes the text, with a bold-italic run-in when it opens with a short title.</summary>
    public static string Inline(string text)
    {
        var match = BookPatterns.RunIn().Match(text);
        if (!match.Success)
        {
            return Rich(text);
        }

        string runIn = "<span class=\"run-in\">" + Encode(match.Groups["title"].Value + match.Groups["punct"].Value) + "</span>";
        string rest = match.Groups["rest"].Value;
        return rest.Length == 0 ? runIn : runIn + " " + Rich(rest);
    }

    /// <summary>Escapes the text; *words between asterisks* (spell names, as the book writes them) print in italics.</summary>
    public static string Rich(string text) => BookPatterns.Emphasis().Replace(Encode(SmartQuotes(text)), "<em>$1</em>");

    /// <summary>"barbarians" → “barbarians”, as the book prints quotation marks.</summary>
    public static string SmartQuotes(string text) =>
        text.Contains('"', StringComparison.Ordinal)
            ? BookPatterns.OpeningQuote().Replace(text, "$1\u201C").Replace('"', '\u201D')
            : text;

    public static string Encode(string text) => WebUtility.HtmlEncode(text);

    private static string Heading(BookBlock block, int headingTag)
    {
        int tag = Math.Clamp(headingTag + block.Level - 1, HighestHeadingTag, LowestHeadingTag);

        // keep-next: book.js never leaves a heading alone at the bottom of a column.
        return $"<h{tag} class=\"keep-next\">{Rich(block.Text)}</h{tag}>";
    }

    private static string Quote(BookBlock block)
    {
        var html = new StringBuilder("<div class=\"quote\">");
        foreach (string line in block.Lines)
        {
            html.Append("<p>").Append(Rich(line)).Append("</p>");
        }

        if (block.By.Length > 0)
        {
            html.Append("<p class=\"by\">—").Append(Rich(block.By)).Append("</p>");
        }

        return html.Append("</div>").ToString();
    }

    private static string Formula(BookBlock block)
    {
        var match = BookPatterns.Formula().Match(block.Text);
        return match.Success
            ? "<p class=\"formula\"><strong>" + Encode(match.Groups["name"].Value) + "</strong> = " + Rich(match.Groups["rest"].Value) + "</p>"
            : "<p class=\"formula\">" + Rich(block.Text) + "</p>";
    }

    private static string Table(BookBlock block)
    {
        string title = block.Text.Length == 0 ? "" : "<h5>" + Encode(block.Text) + "</h5>";
        return "<div class=\"table-block\">" + title + TableRows(block.Lines) + "</div>";
    }

    /// <summary>The first row is the header; every row gets as many cells as the widest one.</summary>
    private static string TableRows(IReadOnlyList<string> rows)
    {
        List<List<string>> cells = [.. rows.Select(row => row.Split('|').Select(cell => cell.Trim()).ToList())];
        int width = cells.Max(row => row.Count);

        var html = new StringBuilder("<table><thead><tr>");
        foreach (string cell in Padded(cells[0], width))
        {
            html.Append("<th>").Append(Encode(cell)).Append("</th>");
        }

        html.Append("</tr></thead><tbody>");
        foreach (List<string> row in cells.Skip(1))
        {
            html.Append("<tr>");
            foreach (string cell in Padded(row, width))
            {
                html.Append("<td>").Append(Encode(cell)).Append("</td>");
            }

            html.Append("</tr>");
        }

        return html.Append("</tbody></table>").ToString();
    }

    private static IEnumerable<string> Padded(List<string> row, int width) =>
        row.Concat(Enumerable.Repeat("", Math.Max(0, width - row.Count)));

    /// <summary>
    /// A note box, titled "Note", or a sidebar with its own title. Its content is laid out like any text (paragraphs,
    /// lists, run-ins, tables), its headings as run-ins.
    /// </summary>
    private static string Note(BookBlock block, int headingTag)
    {
        string title = block.IsSidebar ? block.Text : "Note";

        // A titled sidebar may wait for the next column while the text fills this one (.float, see book.js).
        var html = new StringBuilder("<div class=\"note" + (block.IsSidebar ? " float" : "") + "\"><span class=\"bar top\"></span>");
        if (title.Length > 0)
        {
            html.Append("<h5>").Append(Rich(title)).Append("</h5>");
        }

        foreach (BookBlock inner in BookText.Parse(string.Join("\n", block.Lines)))
        {
            html.Append(inner.Kind == BookBlockKind.Heading
                ? "<p><span class=\"run-in\">" + Rich(inner.Text) + ".</span></p>"
                : Block(inner, headingTag));
        }

        return html.Append("<span class=\"bar bottom\"></span></div>").ToString();
    }
}
