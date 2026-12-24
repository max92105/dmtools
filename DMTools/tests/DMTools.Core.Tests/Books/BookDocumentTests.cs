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
}
