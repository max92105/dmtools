namespace DMTools.Core.HouseRules;

/// <summary>
/// The text of a house rule, read as DM Tools 1.x reads it: a line starting with "##" is a sub-heading; consecutive lines
/// holding "|" make a table whose first line is the header (a line of dashes under it, as Markdown writes, is skipped);
/// every other line is a paragraph; empty lines only separate.
/// </summary>
public static class RuleText
{
    private const string HeadingMark = "##";
    private const char CellSeparator = '|';

    public static IReadOnlyList<RuleBlock> Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string[] lines = [.. text.Replace("\r", "", StringComparison.Ordinal).Split('\n').Select(line => line.Trim())];
        var blocks = new List<RuleBlock>();
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index];
            if (line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith(HeadingMark, StringComparison.Ordinal))
            {
                blocks.Add(new RuleHeading(line.TrimStart('#').Trim()));
            }
            else if (IsTableLine(line))
            {
                index = ReadTable(lines, index, blocks);
            }
            else
            {
                blocks.Add(new RuleParagraph(line));
            }
        }

        return blocks;
    }

    /// <summary>
    /// What may not show as meant, without stopping a save: a table row with another number of cells than the header
    /// ("line 12: 2 cells, the header has 3"), a table of a single line (a "|" in a sentence makes a table).
    /// </summary>
    public static IReadOnlyList<string> Warnings(string text) =>
        [.. Parse(text).OfType<RuleTable>().SelectMany(WarningsOf)];

    private static IEnumerable<string> WarningsOf(RuleTable table)
    {
        if (table.Rows.Count == 1)
        {
            yield return $"Line {table.Header.LineNumber}: a table of one line (a \"|\" makes a line a table).";
            yield break;
        }

        int headerCells = table.Header.Cells.Count;
        foreach (RuleTableRow row in table.Rows.Where(row => row.Cells.Count != headerCells))
        {
            yield return $"Line {row.LineNumber}: {Cells(row.Cells.Count)}, the header has {headerCells}.";
        }
    }

    private static string Cells(int count) => count == 1 ? "1 cell" : $"{count} cells";

    /// <returns>The index of the table's last line.</returns>
    private static int ReadTable(string[] lines, int first, List<RuleBlock> blocks)
    {
        var rows = new List<RuleTableRow>();
        int index = first;
        for (; index < lines.Length && IsTableLine(lines[index]); index++)
        {
            // Right under the header only: a row of dashes lower down is a row of the table ("no value").
            if (!(rows.Count == 1 && IsSeparatorLine(lines[index])))
            {
                rows.Add(new RuleTableRow(index + 1, CellsOf(lines[index])));
            }
        }

        if (rows.Count > 0)
        {
            blocks.Add(new RuleTable(rows));
        }

        return index - 1;
    }

    private static bool IsTableLine(string line) => line.Contains(CellSeparator, StringComparison.Ordinal);

    // "|---|:--:|": only bars, dashes, colons and spaces, with at least one dash.
    private static bool IsSeparatorLine(string line) =>
        line.Contains('-', StringComparison.Ordinal) && line.All(character => character is '|' or '-' or ':' or ' ');

    private static string[] CellsOf(string line) => [.. line.Trim(CellSeparator).Split(CellSeparator).Select(cell => cell.Trim())];
}
