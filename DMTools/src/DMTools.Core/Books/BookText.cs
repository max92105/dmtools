using System.Text.RegularExpressions;

namespace DMTools.Core.Books;

/// <summary>
/// Turns the plain-text descriptions of the database (one paragraph per line) into book blocks:
/// "• " / "- " lines are bullets, lines starting with "+" are list items kept as written, "a | b | c" lines make a
/// table, and a "Note:" paragraph (up to the next blank line) becomes a note box. A line that opens with a short title
/// ("Fire: ...", "Quick Fingers. ...") gets a bold-italic run-in. Longer texts (the classes) also use "## Title" /
/// "### Title" headings, "Sidebar: Title" boxes (up to the next blank line), "&gt; " quotes (a last "&gt; — Name" line
/// is the author) and centered formulas ("Spell save DC = 8 + ...").
/// </summary>
public static class BookText
{
    private const int MaxCaptionLength = 60;
    private const int MaxCaptionWords = 8;

    public static IReadOnlyList<BookBlock> Parse(string text) =>
        string.IsNullOrWhiteSpace(text) ? [] : new Parser(Lines(text)).Parse();

    /// <summary>The trimmed lines of a text, whatever its line endings.</summary>
    public static IReadOnlyList<string> Lines(string text) =>
        [.. text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n').Select(line => line.Trim())];

    /// <summary>True when the text opens with a short title ("Acid. ...", "Mastery: ...") printed as a bold-italic run-in.</summary>
    public static bool HasRunIn(string text) => BookPatterns.RunIn().IsMatch(text);

    /// <summary>True for a "• " / "- " / "* " line.</summary>
    public static bool IsBulletLine(string line) => BookPatterns.Bullet().IsMatch(line);

    /// <summary>
    /// The text in runs, plain or in italics: the *words between asterisks* (spell names) without their asterisks, as
    /// the book prints them.
    /// </summary>
    public static IReadOnlyList<TextRun> Runs(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<TextRun> runs = [];
        int position = 0;
        foreach (Match match in BookPatterns.Emphasis().Matches(text))
        {
            if (match.Index > position)
            {
                runs.Add(new TextRun(text[position..match.Index], IsItalic: false));
            }

            runs.Add(new TextRun(match.Groups[1].Value, IsItalic: true));
            position = match.Index + match.Length;
        }

        if (position < text.Length)
        {
            runs.Add(new TextRun(text[position..], IsItalic: false));
        }

        return runs;
    }

    /// <summary>True for a row of a table: "a | b | c".</summary>
    public static bool IsTableRow(string line) => line.Contains(" | ", StringComparison.Ordinal);

    /// <summary>True for a line that opens a note or a sidebar.</summary>
    private static bool OpensABox(string line) => BookPatterns.NoteStart().IsMatch(line) || BookPatterns.SidebarStart().IsMatch(line);

    /// <summary>A line that is only a short title, e.g. "Fire:".</summary>
    private static bool IsLabelOnly(string line)
    {
        var match = BookPatterns.RunIn().Match(line);
        return match.Success && match.Groups["rest"].Value.Length == 0;
    }

    private static bool IsPlainParagraph(string line) =>
        line.Length > 0
        && !OpensABox(line)
        && !BookPatterns.Heading().IsMatch(line)
        && !BookPatterns.QuoteLine().IsMatch(line)
        && !IsTableRow(line)
        && !IsBulletLine(line)
        && !line.StartsWith('+')
        && !IsLabelOnly(line);

    /// <summary>A short line without final punctuation, just before table rows, is the table's title.</summary>
    private static bool IsCaption(string text) =>
        text.Length <= MaxCaptionLength && !text.EndsWith('.') && !text.EndsWith(':') && text.Split(' ').Length <= MaxCaptionWords;

    /// <summary>Reads the lines one block at a time; each read moves past the lines it used.</summary>
    private sealed class Parser(IReadOnlyList<string> lines)
    {
        private readonly List<BookBlock> _blocks = [];
        private int _index;

        public List<BookBlock> Parse()
        {
            while (_index < lines.Count)
            {
                if (Current.Length == 0)
                {
                    _index++;
                    continue;
                }

                ReadBlock();
            }

            return _blocks;
        }

        private string Current => lines[_index];

        private bool HasLine => _index < lines.Count;

        private void ReadBlock()
        {
            string line = Current;
            if (BookPatterns.NoteStart().Match(line) is { Success: true } note)
            {
                ReadBox(new BookBlock { Kind = BookBlockKind.Note }, note.Groups[1].Value);
            }
            else if (BookPatterns.SidebarStart().Match(line) is { Success: true } sidebar)
            {
                ReadBox(new BookBlock { Kind = BookBlockKind.Note, IsSidebar = true, Text = sidebar.Groups[1].Value.Trim() }, "");
            }
            else if (BookPatterns.Heading().Match(line) is { Success: true } heading)
            {
                AddAndMoveOn(new BookBlock
                {
                    Kind = BookBlockKind.Heading,
                    Level = Math.Max(1, heading.Groups[1].Length - 1),
                    Text = heading.Groups[2].Value.Trim(),
                });
            }
            else if (BookPatterns.QuoteLine().IsMatch(line))
            {
                ReadQuote();
            }
            else if (BookPatterns.Formula().IsMatch(line))
            {
                AddAndMoveOn(new BookBlock { Kind = BookBlockKind.Formula, Text = line });
            }
            else if (IsTableRow(line))
            {
                ReadTable();
            }
            else
            {
                ReadParagraphOrItem(line);
            }
        }

        private void AddAndMoveOn(BookBlock block)
        {
            _blocks.Add(block);
            _index++;
        }

        /// <summary>A note or sidebar: every line up to the next blank line, or the next box.</summary>
        private void ReadBox(BookBlock box, string firstLine)
        {
            List<string> boxLines = firstLine.Length > 0 ? [firstLine] : [];
            for (_index++; HasLine && Current.Length > 0 && !OpensABox(Current); _index++)
            {
                boxLines.Add(Current);
            }

            _blocks.Add(box with { Lines = boxLines });
        }

        private void ReadQuote()
        {
            List<string> quoteLines = [];
            string author = "";
            for (; HasLine && BookPatterns.QuoteLine().IsMatch(Current); _index++)
            {
                string quoted = BookPatterns.QuoteLine().Match(Current).Groups[1].Value.Trim();
                if (BookPatterns.QuoteAuthor().Match(quoted) is { Success: true } by)
                {
                    author = by.Groups[1].Value;
                }
                else if (quoted.Length > 0)
                {
                    quoteLines.Add(quoted);
                }
            }

            _blocks.Add(new BookBlock { Kind = BookBlockKind.Quote, Lines = quoteLines, By = author });
        }

        private void ReadTable()
        {
            string caption = "";
            if (_blocks.Count > 0 && _blocks[^1] is { Kind: BookBlockKind.Paragraph } previous && IsCaption(previous.Text))
            {
                caption = previous.Text;
                _blocks.RemoveAt(_blocks.Count - 1);
            }

            List<string> rows = [];
            for (; HasLine && IsTableRow(Current); _index++)
            {
                rows.Add(Current);
            }

            _blocks.Add(new BookBlock { Kind = BookBlockKind.Table, Text = caption, Lines = rows });
        }

        private void ReadParagraphOrItem(string line)
        {
            if (BookPatterns.Bullet().Match(line) is { Success: true } bullet)
            {
                AddAndMoveOn(BookBlock.Bullet(bullet.Groups[1].Value));
            }
            else if (line.StartsWith('+'))
            {
                AddAndMoveOn(new BookBlock { Kind = BookBlockKind.PlainItem, Text = line });
            }
            else if (IsLabelOnly(line) && _index + 1 < lines.Count && IsPlainParagraph(lines[_index + 1]))
            {
                // "Fire:" then its text on the next line prints as "Fire: text", as in the book.
                _blocks.Add(BookBlock.Paragraph(line + " " + lines[_index + 1]));
                _index += 2;
            }
            else
            {
                AddAndMoveOn(BookBlock.Paragraph(line));
            }
        }
    }
}
