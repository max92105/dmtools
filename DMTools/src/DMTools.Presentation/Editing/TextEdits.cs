using DMTools.Core.Books;

namespace DMTools.Presentation.Editing;

/// <summary>A text and what is selected in it (a caret is an empty selection).</summary>
/// <param name="Text">The whole text, lines separated by "\n".</param>
/// <param name="SelectionStart">Where the selection starts.</param>
/// <param name="SelectionLength">How long the selection is; 0 for a caret.</param>
public sealed record EditedText(string Text, int SelectionStart, int SelectionLength)
{
    public int SelectionEnd => SelectionStart + SelectionLength;
}

/// <summary>
/// What the formatting buttons of the description boxes do, on the text and the selection of the box: bullets, lines
/// inserted on lines of their own, a note at the end, italics. The text's lines are separated by "\n" (the boxes write it).
/// </summary>
public static class TextEdits
{
    public const string Bullet = "• ";

    private const string OptionsLeadIn = "Choose one of the following:";
    private const string TableTitle = "Table Title";
    private const string NoteStart = "Note: ";
    private const char Asterisk = '*';

    /// <summary>
    /// Starts the selected lines (or the caret's line) with "• "; when they all have a bullet, takes it away. Blank lines
    /// are left as they are.
    /// </summary>
    public static EditedText ToggleBullets(EditedText edited)
    {
        ArgumentNullException.ThrowIfNull(edited);
        string text = edited.Text;
        int start = Math.Clamp(edited.SelectionStart, 0, text.Length);
        int end = Math.Clamp(edited.SelectionEnd, start, text.Length);
        int from = start == 0 ? 0 : text.LastIndexOf('\n', start - 1) + 1;

        // A selection ending just after a line break does not take in the next line.
        int lastLineEnd = text.IndexOf('\n', end > start && text[end - 1] == '\n' ? end - 1 : end);
        int to = lastLineEnd < 0 ? text.Length : lastLineEnd;

        string[] lines = text[from..to].Split('\n');
        bool allBullets = lines.Where(line => line.Trim().Length > 0).All(line => BookText.IsBulletLine(line.Trim()));
        string block = string.Join('\n', lines.Select(line => ToggledLine(line, allBullets)));
        return new EditedText(text[..from] + block + text[to..], from, block.Length);
    }

    /// <summary>"Choose one of the following:" and two empty options, at the caret on lines of their own; the caret on the first.</summary>
    public static EditedText InsertOptions(EditedText edited) =>
        InsertOnOwnLines(edited, $"{OptionsLeadIn}\n{Bullet}\n{Bullet}", caretOffset: OptionsLeadIn.Length + 1 + Bullet.Length, selectLength: 0);

    /// <summary>A table (its title, a header and two rows) at the caret on lines of its own; its title selected.</summary>
    public static EditedText InsertTable(EditedText edited) =>
        InsertOnOwnLines(edited, $"{TableTitle}\nd6 | Effect\n1 | \n2 | ", caretOffset: 0, selectLength: TableTitle.Length);

    /// <summary>The Note sidebar at the end, after a blank line; the caret in it.</summary>
    public static EditedText AppendNote(EditedText edited)
    {
        ArgumentNullException.ThrowIfNull(edited);
        string text = edited.Text.TrimEnd();
        string result = (text.Length == 0 ? "" : text + "\n\n") + NoteStart;
        return new EditedText(result, result.Length, 0);
    }

    /// <summary>
    /// Puts the selection between asterisks, which print it in italics (*misty step*); takes them away when it already is
    /// between two, or holds them. Without a selection, writes the two asterisks with the caret between them (or takes away
    /// two around the caret). Italics stay on one line: a selection over several lines is left as it is.
    /// </summary>
    public static EditedText Italicize(EditedText edited)
    {
        ArgumentNullException.ThrowIfNull(edited);
        string text = edited.Text;
        int start = Math.Clamp(edited.SelectionStart, 0, text.Length);
        int end = Math.Clamp(edited.SelectionEnd, start, text.Length);
        string selected = text[start..end];
        if (selected.Contains('\n', StringComparison.Ordinal))
        {
            return edited;
        }

        if (start > 0 && end < text.Length && text[start - 1] == Asterisk && text[end] == Asterisk)
        {
            return new EditedText(text[..(start - 1)] + selected + text[(end + 1)..], start - 1, end - start);
        }

        if (selected.Length >= 2 && selected[0] == Asterisk && selected[^1] == Asterisk)
        {
            return new EditedText(text[..start] + selected[1..^1] + text[end..], start, selected.Length - 2);
        }

        return new EditedText(text[..start] + Asterisk + selected + Asterisk + text[end..], start + 1, end - start);
    }

    private static string ToggledLine(string line, bool removeBullet)
    {
        string trimmed = line.Trim();
        if (trimmed.Length == 0)
        {
            return line;
        }

        return removeBullet ? trimmed[1..].TrimStart() : Bullet + trimmed;
    }

    private static EditedText InsertOnOwnLines(EditedText edited, string insert, int caretOffset, int selectLength)
    {
        ArgumentNullException.ThrowIfNull(edited);
        string text = edited.Text;
        int at = Math.Clamp(edited.SelectionEnd, 0, text.Length);
        string before = text[..at];
        string after = text[at..];
        bool breakBefore = before.Length > 0 && !before.EndsWith('\n');
        bool breakAfter = after.Length > 0 && !after.StartsWith('\n');
        string lines = (breakBefore ? "\n" : "") + insert + (breakAfter ? "\n" : "");
        int start = before.Length + (breakBefore ? 1 : 0);
        return new EditedText(before + lines + after, start + caretOffset, selectLength);
    }
}
