using DMTools.Core.Books;

namespace DMTools.Core.Tests.Books;

public class BookHtmlTests
{
    [Fact]
    public void Text_is_escaped()
        => Assert.Equal("<p>A &lt;b&gt; &amp; c</p>", BookHtml.Block(BookBlock.Paragraph("A <b> & c")));

    [Fact]
    public void Words_between_asterisks_are_italic()
        => Assert.Equal("You can cast <em>misty step</em>.", BookHtml.Rich("You can cast *misty step*."));

    [Fact]
    public void Straight_quotation_marks_become_curly()
        => Assert.Equal("He said \u201Chi\u201D.", BookHtml.SmartQuotes("He said \"hi\"."));

    [Fact]
    public void A_run_in_title_is_bold_italic()
        => Assert.Equal("<span class=\"run-in\">Acid.</span> It burns.", BookHtml.Inline("Acid. It burns."));

    [Fact]
    public void A_note_box_is_titled_Note()
    {
        string html = BookHtml.Block(Assert.Single(BookText.Parse("Note: Watch your step.")));

        Assert.Equal("<div class=\"note\"><span class=\"bar top\"></span><h5>Note</h5><p>Watch your step.</p><span class=\"bar bottom\"></span></div>", html);
    }

    [Fact]
    public void Headings_never_go_below_h4()
        => Assert.StartsWith("<h4 ", BookHtml.Block(new BookBlock { Kind = BookBlockKind.Heading, Level = 2, Text = "Deep" }, headingTag: 4));

    [Fact]
    public void Short_table_rows_get_empty_cells()
    {
        string html = BookHtml.Block(Assert.Single(BookText.Parse("a | b | c\n1 | 2")));

        Assert.Contains("<tr><td>1</td><td>2</td><td></td></tr>", html, StringComparison.Ordinal);
    }
}
