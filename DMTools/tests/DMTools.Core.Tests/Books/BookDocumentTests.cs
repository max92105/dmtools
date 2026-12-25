using DMTools.Core.Books;

namespace DMTools.Core.Tests.Books;

public class BookDocumentTests
{
    [Fact]
    public void The_page_needs_no_other_file()
    {
        string html = new BookDocument("Feats", "Feats").ToHtml();

        Assert.Contains("url('data:font/woff2;base64,", html, StringComparison.Ordinal);
        Assert.Contains("url('data:image/jpeg;base64,", html, StringComparison.Ordinal);
        Assert.DoesNotContain("url('fonts/", html, StringComparison.Ordinal);
        Assert.Contains("<script>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Title_and_footer_are_escaped()
    {
        string html = new BookDocument("Tom & Jerry", "<Part 1>").ToHtml();

        Assert.Contains("data-title=\"Tom &amp; Jerry\" data-footer=\"&lt;Part 1&gt;\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public void The_introduction_opens_with_a_drop_cap()
    {
        var document = new BookDocument("Feats", "Feats");

        document.AddIntro("Once upon a time.\nand then more.");

        Assert.Contains("<div class=\"intro\"><p class=\"drop-cap\">Once upon a time.</p><p>and then more.</p></div>\n", document.ToHtml(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_preview_shell_shows_blocks_given_later()
        => Assert.Contains("function setPreview(html)", BookDocument.PreviewShellHtml(), StringComparison.Ordinal);

    [Fact]
    public void The_preview_page_shows_the_blocks_on_a_sheet_a_column_wide()
    {
        string page = BookDocument.PreviewPage(["<h3>Alert</h3>", "<p>Always on the lookout.</p>"]);

        Assert.Contains(
            "<body class=\"preview-body\">\n<div class=\"preview-sheet\">\n<h3>Alert</h3>\n<p>Always on the lookout.</p>\n</div>\n</body>",
            page,
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_preview_page_scales_its_sheet_from_the_head_so_a_new_body_keeps_it()
    {
        string page = BookDocument.PreviewPage([]);
        string head = page[..page.IndexOf("</head>", StringComparison.Ordinal)];

        Assert.Contains("function fitSheet()", head, StringComparison.Ordinal);
        Assert.Contains("/ 364.535", head, StringComparison.Ordinal);
    }
}
