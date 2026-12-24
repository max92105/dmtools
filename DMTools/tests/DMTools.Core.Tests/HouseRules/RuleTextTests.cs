using DMTools.Core.HouseRules;
using DMTools.TestKit;
using LiteDB;

namespace DMTools.Core.Tests.HouseRules;

public sealed class RuleTextTests
{
    [Fact]
    public void Headings_paragraphs_and_tables_are_found_empty_lines_only_separate()
    {
        IReadOnlyList<RuleBlock> blocks = RuleText.Parse("## Resting\r\nA short rest takes an hour.\n\n| Rest | Hit Dice |\n| Short | Spend |\nAfter the table.");

        Assert.Equal(4, blocks.Count);
        Assert.Equal(new RuleHeading("Resting"), blocks[0]);
        Assert.Equal(new RuleParagraph("A short rest takes an hour."), blocks[1]);
        var table = Assert.IsType<RuleTable>(blocks[2]);
        Assert.Equal(["Rest", "Hit Dice"], table.Header.Cells);
        Assert.Equal(["Short", "Spend"], Assert.Single(table.Body).Cells);
        Assert.Equal(new RuleParagraph("After the table."), blocks[3]);
    }

    [Theory]
    [InlineData("##Exhaustion", "Exhaustion")]
    [InlineData("###  Deep heading", "Deep heading")]
    [InlineData("## A | B", "A | B")]
    public void A_heading_needs_no_space_takes_any_number_of_marks_and_comes_before_tables(string line, string heading) =>
        Assert.Equal(new RuleHeading(heading), Assert.Single(RuleText.Parse(line)));

    [Fact]
    public void Lines_are_not_joined_each_one_is_a_paragraph() =>
        Assert.Equal(2, RuleText.Parse("First line\nSecond line").Count);

    [Fact]
    public void Cells_lose_their_outer_bars_and_spaces_and_may_be_empty()
    {
        var table = (RuleTable)Assert.Single(RuleText.Parse("| a | b |\na || c"));

        Assert.Equal(["a", "b"], table.Rows[0].Cells);
        Assert.Equal(["a", "", "c"], table.Rows[1].Cells);
        Assert.Equal(3, table.ColumnCount);
    }

    [Fact]
    public void A_line_holding_a_bar_is_a_table_even_in_a_sentence() =>
        // As DM Tools 1.x did: the rule a friend learns is "a | makes a table".
        Assert.IsType<RuleTable>(Assert.Single(RuleText.Parse("Roll a d20 | add your bonus")));

    [Fact]
    public void A_Markdown_separator_line_is_skipped()
    {
        var table = (RuleTable)Assert.Single(RuleText.Parse("| Rest | Hours |\n|---|:--:|\n| Long | 8 |"));

        Assert.Equal(2, table.Rows.Count);
        Assert.Equal(["Long", "8"], table.Rows[1].Cells);
    }

    [Fact]
    public void A_row_of_dashes_lower_in_a_table_is_a_row()
    {
        var table = (RuleTable)Assert.Single(RuleText.Parse("Score | Bonus\n10 | 0\n- | -"));

        Assert.Equal(["-", "-"], table.Rows[2].Cells);
    }

    [Fact]
    public void A_blank_line_ends_a_table() =>
        Assert.Equal(2, RuleText.Parse("a | b\nc | d\n\ne | f\ng | h").OfType<RuleTable>().Count());

    [Fact]
    public void Rows_keep_their_line_numbers() =>
        Assert.Equal([2, 4], ((RuleTable)RuleText.Parse("\na | b\n|-|-|\nc | d")[0]).Rows.Select(row => row.LineNumber));

    [Fact]
    public void Warnings_name_the_line_of_a_short_row_and_a_one_line_table()
    {
        Assert.Empty(RuleText.Warnings("a | b\nc | d"));
        Assert.Equal(["Line 2: 1 cell, the header has 2."], RuleText.Warnings("a | b\nc |"));
        Assert.Single(RuleText.Warnings("Roll a d20 | add your bonus"));
    }

    [Fact]
    public void Every_house_rule_of_the_shipped_database_shows_and_its_tables_are_even()
    {
        using var database = new LiteDatabase($"Filename={ShippedDatabase.Path};ReadOnly=true");
        string[] contents = [.. database.GetCollection("houseRules").FindAll().Select(rule => rule["Content"].AsString ?? "")];

        Assert.NotEmpty(contents);
        Assert.All(contents, content => Assert.NotEmpty(RuleText.Parse(content)));
        Assert.All(contents, content => Assert.Empty(RuleText.Warnings(content)));
    }
}
