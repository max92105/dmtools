using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace DMTools.Helpers.Book
{
    /// <summary>Option is a bullet nested under a benefit that ends with ":" (only made by the exporters, never parsed).</summary>
    public enum BookBlockKind { Paragraph, Bullet, Option, PlainItem, Table, Note, Heading, Quote, Formula }

    /// <summary>One block of a description, as it is laid out in the book.</summary>
    public class BookBlock
    {
        public BookBlockKind Kind { get; set; }

        /// <summary>The text of a paragraph or list item; the title of a table.</summary>
        public string Text { get; set; }

        /// <summary>The paragraphs of a note or quote, or the rows of a table (cells separated by '|').</summary>
        public List<string> Lines { get; set; } = new List<string>();

        /// <summary>A heading: 1 for "## Title", 2 for "### Title". A note: true when it is a "Sidebar:" (its Text is the title).</summary>
        public int Level { get; set; }
        public bool IsSidebar { get; set; }

        /// <summary>A quote: its author ("— Seret, archwizard"), or null.</summary>
        public string By { get; set; }

        public static BookBlock Paragraph(string text) => new BookBlock { Kind = BookBlockKind.Paragraph, Text = text };
        public static BookBlock Bullet(string text) => new BookBlock { Kind = BookBlockKind.Bullet, Text = text };
    }

    /// <summary>
    /// Turns the plain-text descriptions of the database (one paragraph per line) into book blocks:
    /// "• " / "- " lines are bullets, lines starting with "+" are list items kept as written,
    /// "a | b | c" lines make a table, and a "Note:" paragraph (up to the next blank line) becomes a sidebar.
    /// A line that opens with a short title ("Fire: ...", "Quick Fingers. ...") gets a bold-italic run-in.
    /// Longer texts (the classes) also use "## Title" / "### Title" headings, "Sidebar: Title" boxes (up to the next blank
    /// line), "&gt; " quotes (a last "&gt; — Name" line is the author) and centered formulas ("Spell save DC = 8 + ...").
    /// </summary>
    public static class BookText
    {
        private static readonly Regex NoteRx = new Regex(@"^note\s*:\s*(.*)$", RegexOptions.IgnoreCase);
        private static readonly Regex SidebarRx = new Regex(@"^sidebar\s*:\s*(.*)$", RegexOptions.IgnoreCase);
        private static readonly Regex HeadingRx = new Regex(@"^(#{1,3})\s+(.+)$");
        private static readonly Regex QuoteRx = new Regex(@"^>\s?(.*)$");
        private static readonly Regex QuoteByRx = new Regex(@"^[—–]\s*(.+)$");
        private static readonly Regex FormulaRx = new Regex(@"^(?<name>[A-Z][\w ]{0,40}?(?:save DC|attack modifier))\s+=\s+(?<rest>.+)$");
        private static readonly Regex BulletRx = new Regex(@"^[•\-\*]\s+(.*)$");

        // 1 to 6 words, each capitalised (or a short joining word), then '.' or ':'.
        private static readonly Regex RunInRx = new Regex(
            @"^(?<title>[A-Z0-9][\w'’\-/]*(?:\s+(?:[A-Z0-9(][\w'’\-/)]*|of|the|and|or|to|a|an|in|on|with|for|from|per|into|by|at|as|vs)){0,7})(?<punct>[.:])(?:\s+(?<rest>.*))?$");

        public static List<BookBlock> Parse(string text)
        {
            var blocks = new List<BookBlock>();
            if (string.IsNullOrWhiteSpace(text)) return blocks;

            var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').Select(l => l.Trim()).ToList();
            BookBlock note = null;

            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i];
                if (line.Length == 0) { note = null; continue; }

                var noteMatch = NoteRx.Match(line);
                if (noteMatch.Success)
                {
                    note = new BookBlock { Kind = BookBlockKind.Note };
                    if (noteMatch.Groups[1].Value.Length > 0) note.Lines.Add(noteMatch.Groups[1].Value);
                    blocks.Add(note);
                    continue;
                }
                var sidebarMatch = SidebarRx.Match(line);
                if (sidebarMatch.Success)
                {
                    note = new BookBlock { Kind = BookBlockKind.Note, IsSidebar = true, Text = sidebarMatch.Groups[1].Value.Trim() };
                    blocks.Add(note);
                    continue;
                }
                if (note != null) { note.Lines.Add(line); continue; }

                var heading = HeadingRx.Match(line);
                if (heading.Success)
                {
                    blocks.Add(new BookBlock { Kind = BookBlockKind.Heading, Level = Math.Max(1, heading.Groups[1].Length - 1), Text = heading.Groups[2].Value.Trim() });
                    continue;
                }

                if (QuoteRx.IsMatch(line))
                {
                    var quote = new BookBlock { Kind = BookBlockKind.Quote };
                    for (; i < lines.Count && QuoteRx.IsMatch(lines[i]); i++)
                    {
                        string quoted = QuoteRx.Match(lines[i]).Groups[1].Value.Trim();
                        var by = QuoteByRx.Match(quoted);
                        if (by.Success) quote.By = by.Groups[1].Value;
                        else if (quoted.Length > 0) quote.Lines.Add(quoted);
                    }
                    i--;
                    blocks.Add(quote);
                    continue;
                }

                if (FormulaRx.IsMatch(line)) { blocks.Add(new BookBlock { Kind = BookBlockKind.Formula, Text = line }); continue; }

                if (IsTableRow(line))
                {
                    var table = new BookBlock { Kind = BookBlockKind.Table };

                    // A short line just before the rows is the table's title ("Aberrant Dragonmark Flaws").
                    var previous = blocks.LastOrDefault();
                    if (previous != null && previous.Kind == BookBlockKind.Paragraph && IsCaption(previous.Text))
                    {
                        table.Text = previous.Text;
                        blocks.RemoveAt(blocks.Count - 1);
                    }

                    while (i < lines.Count && IsTableRow(lines[i])) table.Lines.Add(lines[i++]);
                    i--;
                    blocks.Add(table);
                    continue;
                }

                var bullet = BulletRx.Match(line);
                if (bullet.Success) blocks.Add(BookBlock.Bullet(bullet.Groups[1].Value));
                else if (line.StartsWith("+")) blocks.Add(new BookBlock { Kind = BookBlockKind.PlainItem, Text = line });
                else if (IsLabelOnly(line) && i + 1 < lines.Count && IsPlainParagraph(lines[i + 1]))
                    blocks.Add(BookBlock.Paragraph(line + " " + lines[++i])); // "Fire:" + next line → "Fire: text", as in the book
                else blocks.Add(BookBlock.Paragraph(line));
            }
            return blocks;
        }

        /// <summary>True when the text opens with a short title ("Acid. ...", "Mastery: ...") printed as a bold-italic run-in.</summary>
        public static bool HasRunIn(string text) => RunInRx.IsMatch(text ?? "");

        /// <summary>True for a "• " / "- " / "* " line.</summary>
        public static bool IsBulletLine(string line) => BulletRx.IsMatch(line ?? "");

        /// <summary>A line that is only a short title, e.g. "Fire:".</summary>
        private static bool IsLabelOnly(string line)
        {
            var m = RunInRx.Match(line);
            return m.Success && m.Groups["rest"].Value.Length == 0;
        }

        private static bool IsPlainParagraph(string line)
            => line.Length > 0 && !NoteRx.IsMatch(line) && !SidebarRx.IsMatch(line) && !HeadingRx.IsMatch(line) && !QuoteRx.IsMatch(line)
               && !IsTableRow(line) && !BulletRx.IsMatch(line) && !line.StartsWith("+") && !IsLabelOnly(line);

        private static bool IsTableRow(string line) => line.Contains(" | ");

        private static bool IsCaption(string text)
            => text.Length <= 60 && !text.EndsWith(".") && !text.EndsWith(":") && text.Split(' ').Length <= 8;

        public static string Render(BookBlock block) => RenderAt(block, 3);

        /// <param name="headingTag">The tag of a "## " heading (3: h3, the book's underlined heading); a "### " one is a level below. Never below h4.</param>
        public static string RenderAt(BookBlock block, int headingTag)
        {
            switch (block.Kind)
            {
                case BookBlockKind.Heading:
                {
                    int tag = Math.Min(4, Math.Max(2, headingTag + block.Level - 1));
                    // keep-next: book.js never leaves a heading alone at the bottom of a column.
                    return "<h" + tag + " class=\"keep-next\">" + Rich(block.Text) + "</h" + tag + ">";
                }

                case BookBlockKind.Quote:
                {
                    var sb = new StringBuilder("<div class=\"quote\">");
                    foreach (string line in block.Lines) sb.Append("<p>").Append(Rich(line)).Append("</p>");
                    if (!string.IsNullOrEmpty(block.By)) sb.Append("<p class=\"by\">—").Append(Rich(block.By)).Append("</p>");
                    return sb.Append("</div>").ToString();
                }

                case BookBlockKind.Formula:
                {
                    var m = FormulaRx.Match(block.Text ?? "");
                    return m.Success
                        ? "<p class=\"formula\"><strong>" + Encode(m.Groups["name"].Value) + "</strong> = " + Rich(m.Groups["rest"].Value) + "</p>"
                        : "<p class=\"formula\">" + Rich(block.Text) + "</p>";
                }

                case BookBlockKind.Bullet:
                    return "<p class=\"li\">" + Inline(block.Text) + "</p>";

                case BookBlockKind.Option:
                    return "<p class=\"li sub\">" + Inline(block.Text) + "</p>";

                case BookBlockKind.PlainItem:
                    return "<p class=\"li plain\">" + Inline(block.Text) + "</p>";

                case BookBlockKind.Table:
                    return "<div class=\"table-block\">"
                        + (string.IsNullOrEmpty(block.Text) ? "" : "<h5>" + Encode(block.Text) + "</h5>")
                        + RenderTable(block.Lines) + "</div>";

                case BookBlockKind.Note:
                {
                    string title = block.IsSidebar ? block.Text : "Note";
                    // A titled sidebar may wait for the next column while the text fills this one (.float, see book.js).
                    var sb = new StringBuilder("<div class=\"note" + (block.IsSidebar ? " float" : "") + "\"><span class=\"bar top\"></span>");
                    if (!string.IsNullOrEmpty(title)) sb.Append("<h5>").Append(Rich(title)).Append("</h5>");
                    // The content is laid out like any text (paragraphs, lists, run-ins, tables), without headings or boxes.
                    foreach (var inner in Parse(string.Join("\n", block.Lines)))
                        sb.Append(inner.Kind == BookBlockKind.Heading ? "<p><span class=\"run-in\">" + Rich(inner.Text) + ".</span></p>" : RenderAt(inner, headingTag));
                    return sb.Append("<span class=\"bar bottom\"></span></div>").ToString();
                }

                default:
                    return "<p>" + Inline(block.Text) + "</p>";
            }
        }

        /// <summary>Escapes the text, with a bold-italic run-in when it opens with a short title.</summary>
        public static string Inline(string text)
        {
            text = text ?? "";
            var m = RunInRx.Match(text);
            if (m.Success)
            {
                string runIn = "<span class=\"run-in\">" + Encode(m.Groups["title"].Value + m.Groups["punct"].Value) + "</span>";
                string rest = m.Groups["rest"].Value;
                return rest.Length == 0 ? runIn : runIn + " " + Rich(rest);
            }
            return Rich(text);
        }

        private static readonly Regex EmphasisRx = new Regex(@"\*([^*\n]+?)\*");

        /// <summary>Escapes the text; *words between asterisks* (spell names, as the book writes them) print in italics.</summary>
        public static string Rich(string text) => EmphasisRx.Replace(Encode(SmartQuotes(text)), "<em>$1</em>");

        private static readonly Regex OpenQuoteRx = new Regex(@"(^|[\s(\[{—–/])""");

        /// <summary>"barbarians" → “barbarians”, as the book prints quotation marks.</summary>
        public static string SmartQuotes(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('"') < 0) return text;
            return OpenQuoteRx.Replace(text, "$1\u201C").Replace('"', '\u201D');
        }

        public static string Encode(string text) => WebUtility.HtmlEncode(text ?? "");

        private static string RenderTable(List<string> rows)
        {
            var cells = rows.Select(r => r.Split('|').Select(c => c.Trim()).ToList()).ToList();
            int width = cells.Max(r => r.Count);
            var sb = new StringBuilder("<table><thead><tr>");
            foreach (string c in Pad(cells[0], width)) sb.Append("<th>").Append(Encode(c)).Append("</th>");
            sb.Append("</tr></thead><tbody>");
            foreach (var row in cells.Skip(1))
            {
                sb.Append("<tr>");
                foreach (string c in Pad(row, width)) sb.Append("<td>").Append(Encode(c)).Append("</td>");
                sb.Append("</tr>");
            }
            return sb.Append("</tbody></table>").ToString();
        }

        private static IEnumerable<string> Pad(List<string> row, int width) => row.Concat(Enumerable.Repeat("", Math.Max(0, width - row.Count)));
    }
}
