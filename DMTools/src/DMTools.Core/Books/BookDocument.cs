using System.Globalization;
using System.Text;

namespace DMTools.Core.Books;

/// <summary>
/// A document in the style of the 5e books: a title, then blocks of HTML laid out on parchment pages in two columns
/// (Books/Template). <see cref="ToHtml"/> gives one self-contained page that a PDF renderer prints.
/// </summary>
/// <param name="title">Shown on top of the first page.</param>
/// <param name="footer">Chapter name printed in the footer of every page.</param>
public sealed class BookDocument(string title, string footer)
{
    /// <summary>Width of the preview sheet in device-independent pixels: one book column (8.445 cm) and its margins.</summary>
    public const double PreviewSheetWidth = 9.645 / 2.54 * 96;

    private readonly StringBuilder _blocks = new();

    public string Title { get; } = title;

    public string Footer { get; } = footer;

    /// <summary>Adds a block: an element that book.js places as a whole (a paragraph may be split between pages).</summary>
    public void Add(string html) => _blocks.Append(html).Append('\n');

    public void AddRange(IEnumerable<string> blocks)
    {
        foreach (string html in blocks)
        {
            Add(html);
        }
    }

    /// <summary>
    /// Adds the introduction under the title, as one block: the first paragraph gets the decorative drop cap, and the
    /// block is at least as tall as the drop cap so a short introduction does not leave it hanging.
    /// </summary>
    public void AddIntro(string text)
    {
        var html = new StringBuilder("<div class=\"intro\">");
        IReadOnlyList<BookBlock> blocks = BookText.Parse(text);
        for (int index = 0; index < blocks.Count; index++)
        {
            BookBlock block = blocks[index];
            html.Append(index == 0 && block.Kind == BookBlockKind.Paragraph
                ? "<p class=\"drop-cap\">" + BookHtml.Rich(block.Text) + "</p>"
                : BookHtml.Block(block));
        }

        Add(html.Append("</div>").ToString());
    }

    public string ToHtml() =>
        new StringBuilder()
            .Append("<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<meta charset=\"utf-8\">\n")
            .Append("<title>").Append(BookHtml.Encode(Title)).Append("</title>\n")
            .Append("<style>\n").Append(BookTemplate.Styles).Append("\n</style>\n</head>\n<body>\n")
            .Append("<div id=\"book\"></div>\n")
            .Append("<div id=\"source\" data-title=\"").Append(BookHtml.Encode(Title))
            .Append("\" data-footer=\"").Append(BookHtml.Encode(Footer)).Append("\">\n")
            .Append(_blocks)
            .Append("</div>\n<script>\n").Append(BookTemplate.Script).Append("\n</script>\n</body>\n</html>\n")
            .ToString();

    /// <summary>
    /// A page showing one entry on a parchment sheet exactly one book column wide, so lines break where they will in
    /// the PDF. An editor loads it once, then calls <c>setPreview(html)</c> with the entry's blocks.
    /// </summary>
    public static string PreviewShellHtml() =>
        PreviewStart(script: "")
            .Append("<div id=\"preview\" class=\"preview-sheet\"></div>\n")
            .Append("<script>\nfunction setPreview(html) { document.getElementById('preview').innerHTML = html; }\n")
            .Append("document.addEventListener('contextmenu', function (e) { e.preventDefault(); });\n</script>\n")
            .Append("</body>\n</html>\n")
            .ToString();

    /// <summary>
    /// A whole page showing blocks on a parchment sheet exactly one book column wide, so lines break where they will in
    /// the PDF; the sheet is scaled to the width of the window. The script is in the head: a preview that replaces only
    /// the body keeps it.
    /// </summary>
    public static string PreviewPage(IEnumerable<string> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        string fitToWidth = string.Create(CultureInfo.InvariantCulture, $$"""
            function fitSheet() { document.body.style.zoom = Math.max(0.5, Math.min(2.5, (window.innerWidth - 28) / {{PreviewSheetWidth:0.###}})); }
            window.addEventListener('resize', fitSheet);
            document.addEventListener('DOMContentLoaded', fitSheet);
            document.addEventListener('contextmenu', function (e) { e.preventDefault(); });
            """);
        return PreviewStart(fitToWidth)
            .Append("<div class=\"preview-sheet\">\n")
            .AppendJoin('\n', blocks)
            .Append("\n</div>\n</body>\n</html>\n")
            .ToString();
    }

    private static StringBuilder PreviewStart(string script)
    {
        var page = new StringBuilder()
            .Append("<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<meta charset=\"utf-8\">\n")
            .Append("<style>\n").Append(BookTemplate.Styles).Append("\n</style>\n");
        if (script.Length > 0)
        {
            page.Append("<script>\n").Append(script).Append("\n</script>\n");
        }

        return page.Append("</head>\n<body class=\"preview-body\">\n");
    }
}
