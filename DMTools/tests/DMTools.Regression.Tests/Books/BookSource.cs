using DMTools.Core.Books;

namespace DMTools.Regression.Tests.Books;

/// <summary>
/// The content of a book document: its blocks, before book.js lays them out. The page around them (styles, fonts and
/// scripts inlined from Books/Template) is left out: it is the same for every export.
/// </summary>
internal static class BookSource
{
    private const string SourceStart = "<div id=\"source\"";
    private const string SourceEnd = "</div>\n<script>";

    public static string Of(BookDocument document)
    {
        string html = document.ToHtml();
        int start = html.IndexOf(SourceStart, StringComparison.Ordinal);
        if (start < 0)
        {
            throw new InvalidOperationException($"The book HTML has no \"{SourceStart}\" block: did BookDocument.ToHtml change?");
        }

        int sourceEnd = html.IndexOf(SourceEnd, start, StringComparison.Ordinal);
        if (sourceEnd < 0)
        {
            throw new InvalidOperationException("The book's source block is not followed by its script: did BookDocument.ToHtml change?");
        }

        int end = sourceEnd + "</div>".Length;
        return html[start..end] + "\n";
    }
}
