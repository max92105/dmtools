using DMTools.Core.Books;

namespace DMTools.Core.Tests.Books;

public class BookTextTests
{
    [Fact]
    public void Each_line_is_a_paragraph_and_blank_lines_are_skipped()
    {
        IReadOnlyList<BookBlock> blocks = BookText.Parse("First.\r\n\r\nSecond.");

        Assert.Equal([BookBlock.Paragraph("First."), BookBlock.Paragraph("Second.")], blocks);
    }

    [Theory]
    [InlineData("• Fire")]
    [InlineData("- Fire")]
    [InlineData("* Fire")]
    public void A_marked_line_is_a_bullet(string line)
        => Assert.Equal(BookBlock.Bullet("Fire"), Assert.Single(BookText.Parse(line)));

    [Fact]
    public void A_line_starting_with_plus_is_kept_as_written()
        => Assert.Equal(new BookBlock { Kind = BookBlockKind.PlainItem, Text = "+1 to AC" }, Assert.Single(BookText.Parse("+1 to AC")));

    [Fact]
    public void Table_rows_take_the_short_line_before_them_as_title()
    {
        BookBlock table = Assert.Single(BookText.Parse("Wild Magic\nd6 | Effect\n1 | Fire"));

        Assert.Equal(BookBlockKind.Table, table.Kind);
        Assert.Equal("Wild Magic", table.Text);
        Assert.Equal(["d6 | Effect", "1 | Fire"], table.Lines);
    }

    [Fact]
    public void A_sentence_before_table_rows_stays_a_paragraph()
    {
        IReadOnlyList<BookBlock> blocks = BookText.Parse("Roll on this table.\nd6 | Effect");

        Assert.Equal(BookBlock.Paragraph("Roll on this table."), blocks[0]);
        Assert.Equal("", blocks[1].Text);
    }

    [Fact]
    public void A_note_takes_every_line_up_to_the_next_blank_line()
    {
        IReadOnlyList<BookBlock> blocks = BookText.Parse("Note: Read this.\n• Even a bullet\n\nAfter.");

        Assert.Equal(BookBlockKind.Note, blocks[0].Kind);
        Assert.False(blocks[0].IsSidebar);
        Assert.Equal(["Read this.", "• Even a bullet"], blocks[0].Lines);
        Assert.Equal(BookBlock.Paragraph("After."), blocks[1]);
    }

    [Fact]
    public void A_new_box_closes_the_previous_one()
    {
        IReadOnlyList<BookBlock> blocks = BookText.Parse("Note: one\nSidebar: Variant Rule\ntwo");

        Assert.Equal(["one"], blocks[0].Lines);
        Assert.True(blocks[1].IsSidebar);
        Assert.Equal("Variant Rule", blocks[1].Text);
        Assert.Equal(["two"], blocks[1].Lines);
    }

    [Theory]
    [InlineData("## Rage", 1)]
    [InlineData("### Rage", 2)]
    public void Headings_have_two_levels(string line, int level)
        => Assert.Equal(new BookBlock { Kind = BookBlockKind.Heading, Level = level, Text = "Rage" }, Assert.Single(BookText.Parse(line)));

    [Fact]
    public void A_quote_keeps_its_author_apart()
    {
        BookBlock quote = Assert.Single(BookText.Parse("> Magic is everywhere.\n> — Seret, archwizard"));

        Assert.Equal(["Magic is everywhere."], quote.Lines);
        Assert.Equal("Seret, archwizard", quote.By);
    }

    [Fact]
    public void A_save_DC_line_is_a_formula()
        => Assert.Equal(BookBlockKind.Formula, Assert.Single(BookText.Parse("Spell save DC = 8 + your proficiency bonus")).Kind);

    [Fact]
    public void A_title_alone_joins_the_next_line()
        => Assert.Equal(BookBlock.Paragraph("Fire: You burn."), Assert.Single(BookText.Parse("Fire:\nYou burn.")));

    [Theory]
    [InlineData("Quick Fingers. You can...", true)]
    [InlineData("Mastery: you gain...", true)]
    [InlineData("you can do this.", false)]
    public void A_short_capitalised_title_is_a_run_in(string text, bool expected)
        => Assert.Equal(expected, BookText.HasRunIn(text));
}
