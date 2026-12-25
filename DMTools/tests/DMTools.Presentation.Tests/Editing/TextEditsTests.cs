using DMTools.Presentation.Editing;

namespace DMTools.Presentation.Tests.Editing;

public sealed class TextEditsTests
{
    [Fact]
    public void Bullets_start_the_selected_lines_and_the_selection_covers_them()
    {
        var edited = new EditedText("Intro:\nfirst\nsecond\nlast", 8, 7);

        EditedText bulleted = TextEdits.ToggleBullets(edited);

        Assert.Equal("Intro:\n• first\n• second\nlast", bulleted.Text);
        Assert.Equal((7, 16), (bulleted.SelectionStart, bulleted.SelectionLength));
    }

    [Fact]
    public void Bullets_go_away_when_every_selected_line_has_one()
    {
        EditedText plain = TextEdits.ToggleBullets(new EditedText("• first\n\n- second", 0, 17));

        Assert.Equal("first\n\nsecond", plain.Text);
    }

    [Fact]
    public void Without_a_selection_the_caret_line_gets_the_bullet()
    {
        EditedText bulleted = TextEdits.ToggleBullets(new EditedText("one\ntwo\nthree", 5, 0));

        Assert.Equal("one\n• two\nthree", bulleted.Text);
    }

    [Fact]
    public void A_selection_ending_after_a_line_break_leaves_the_next_line_alone()
    {
        EditedText bulleted = TextEdits.ToggleBullets(new EditedText("one\ntwo", 0, 4));

        Assert.Equal("• one\ntwo", bulleted.Text);
    }

    [Fact]
    public void Options_go_on_lines_of_their_own_with_the_caret_on_the_first()
    {
        EditedText withOptions = TextEdits.InsertOptions(new EditedText("You gain this benefit. Then more.", 22, 0));

        Assert.Equal("You gain this benefit.\nChoose one of the following:\n• \n• \n Then more.", withOptions.Text);
        Assert.Equal("You gain this benefit.\nChoose one of the following:\n• ".Length, withOptions.SelectionStart);
    }

    [Fact]
    public void A_table_goes_at_the_caret_with_its_title_selected()
    {
        EditedText withTable = TextEdits.InsertTable(new EditedText("Line one\n", 9, 0));

        Assert.Equal("Line one\nTable Title\nd6 | Effect\n1 | \n2 | ", withTable.Text);
        Assert.Equal((9, "Table Title".Length), (withTable.SelectionStart, withTable.SelectionLength));
    }

    [Fact]
    public void A_note_goes_at_the_end_after_a_blank_line()
    {
        EditedText withNote = TextEdits.AppendNote(new EditedText("A benefit.\n\n", 0, 0));

        Assert.Equal("A benefit.\n\nNote: ", withNote.Text);
        Assert.Equal(withNote.Text.Length, withNote.SelectionStart);
    }

    [Fact]
    public void Edits_of_an_empty_text_or_at_its_end_stay_inside_it()
    {
        Assert.Equal(new EditedText("", 0, 0), TextEdits.ToggleBullets(new EditedText("", 0, 0)));
        Assert.Equal("• last", TextEdits.ToggleBullets(new EditedText("last", 4, 0)).Text);
        Assert.Equal("Line\nTable Title\nd6 | Effect\n1 | \n2 | ", TextEdits.InsertTable(new EditedText("Line", 4, 0)).Text);
        Assert.Equal("• one", TextEdits.ToggleBullets(new EditedText("one", 2, 99)).Text);
    }

    [Fact]
    public void Italics_wrap_the_selection_and_unwrap_it_when_it_already_is()
    {
        EditedText italic = TextEdits.Italicize(new EditedText("cast misty step", 5, 10));
        Assert.Equal(("cast *misty step*", 6, 10), (italic.Text, italic.SelectionStart, italic.SelectionLength));

        EditedText plain = TextEdits.Italicize(italic);
        Assert.Equal(("cast misty step", 5, 10), (plain.Text, plain.SelectionStart, plain.SelectionLength));
    }

    [Fact]
    public void Italics_without_a_selection_leave_the_caret_between_the_asterisks()
    {
        EditedText italic = TextEdits.Italicize(new EditedText("cast ", 5, 0));

        Assert.Equal(("cast **", 6), (italic.Text, italic.SelectionStart));
    }

    [Fact]
    public void Italics_selected_with_their_asterisks_or_around_the_caret_are_taken_away()
    {
        Assert.Equal(new EditedText("cast misty step", 5, 10), TextEdits.Italicize(new EditedText("cast *misty step*", 5, 12)));
        Assert.Equal(new EditedText("cast ", 5, 0), TextEdits.Italicize(TextEdits.Italicize(new EditedText("cast ", 5, 0))));
    }

    [Fact]
    public void Italics_never_span_two_lines()
    {
        var edited = new EditedText("one\ntwo", 0, 7);

        Assert.Same(edited, TextEdits.Italicize(edited));
    }

    [Fact]
    public void A_note_in_an_empty_text_is_the_whole_text() =>
        Assert.Equal("Note: ", TextEdits.AppendNote(new EditedText("", 0, 0)).Text);
}
