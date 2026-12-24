namespace DMTools.Core.HouseRules;

/// <summary>A block of a house rule's text: a heading, a paragraph or a table (<see cref="RuleText.Parse"/>).</summary>
public abstract record RuleBlock;

/// <summary>A sub-heading: a line starting with "##".</summary>
public sealed record RuleHeading(string Text) : RuleBlock;

/// <summary>A line of text.</summary>
public sealed record RuleParagraph(string Text) : RuleBlock;

/// <summary>A line of a table: its cells, and where it is in the text (1 for the first line).</summary>
public sealed record RuleTableRow(int LineNumber, IReadOnlyList<string> Cells);

/// <summary>Consecutive lines holding "|"; the first one is the header.</summary>
public sealed record RuleTable(IReadOnlyList<RuleTableRow> Rows) : RuleBlock
{
    public RuleTableRow Header => Rows[0];

    public IEnumerable<RuleTableRow> Body => Rows.Skip(1);

    /// <summary>The cells of the longest row (shorter rows are shown with empty cells).</summary>
    public int ColumnCount => Rows.Max(row => row.Cells.Count);
}
