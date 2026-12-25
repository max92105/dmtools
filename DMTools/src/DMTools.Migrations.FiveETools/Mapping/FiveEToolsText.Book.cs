using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>5e.tools entries as the book's text: the layout of the book kept in the PDF export's text conventions.</summary>
public static partial class FiveEToolsText
{
    /// <summary>
    /// Like <see cref="Render(JToken?)"/>, but keeps what the book's layout needs, in the text conventions of the PDF
    /// export (DMTools.Core Books/BookText):
    /// <list type="bullet">
    /// <item>the first <paramref name="headingLevels"/> levels of named sections become "## Title" / "### Title" lines
    /// (deeper ones stay run-in titles, "Title. text");</item>
    /// <item>a sidebar (inset) is a "Sidebar: Title" line, its content, then a blank line;</item>
    /// <item>a quote is made of "&gt; " lines, its author on a last "&gt; — Name" line;</item>
    /// <item>spell names and italic text are written *between asterisks*.</item>
    /// </list>
    /// </summary>
    public static string RenderBook(JToken? token, int headingLevels)
    {
        var lines = new List<string>();
        RenderBookInto(token, lines, 0, headingLevels);

        // The lines trimmed; a blank line kept only where it ends a sidebar, never two in a row or at the start. A text
        // that ends with a sidebar keeps that last blank line, so text appended to it later is not taken into the sidebar.
        var result = new List<string>();
        foreach (string line in lines.Select(line => line.Trim()))
        {
            if (line.Length > 0 || (result.Count > 0 && result[^1].Length > 0))
            {
                result.Add(line);
            }
        }

        return string.Join("\n", result);
    }

    /// <summary><paramref name="depth"/> is the depth of the objects found in <paramref name="token"/> (an array adds none).</summary>
    private static void RenderBookInto(JToken? token, List<string> lines, int depth, int headingLevels)
    {
        switch (token)
        {
            case null or { Type: JTokenType.Null }:
                return;
            case JArray array:
                foreach (JToken child in array)
                {
                    RenderBookInto(child, lines, depth, headingLevels);
                }

                return;
            case JObject entry:
                RenderBookEntry(entry, lines, depth, headingLevels);
                return;
            default:
                RenderInto(token, lines, TextStyle.Book);
                return;
        }
    }

    private static void RenderBookEntry(JObject entry, List<string> lines, int depth, int headingLevels)
    {
        string? name = NameOf(entry, TextStyle.Book);
        JToken? content = entry["entries"] ?? entry["entry"] ?? entry["items"];
        switch (TypeOf(entry))
        {
            case "inset" or "insetReadaloud":
                lines.Add("Sidebar:" + (string.IsNullOrEmpty(name) ? "" : " " + name));
                lines.AddRange(BookLines(content, depth + 1).Where(line => !string.IsNullOrWhiteSpace(line)));
                lines.Add("");
                return;
            case "quote":
                RenderQuote(entry, content, lines, depth);
                return;
            case "entries" or "section" or "variant" or "variantInner" or "variantSub" or "options":
                RenderBookSection(name, content, lines, depth, headingLevels);
                return;
            case "list":
                lines.AddRange(ArrayOf(entry["items"]).Select(item => "• " + JoinedBookLines(item, depth + 1)));
                return;
            case "item" or "itemSpell" or "itemSub":
                string body = JoinedBookLines(entry["entry"] ?? entry["entries"], depth + 1);
                lines.Add(string.IsNullOrEmpty(name) ? body : (name.TrimEnd('.', ':') + ". " + body).Trim());
                return;
            default:
                // table, inline, spellcasting, link, abilityDc...: as the plain render, in the book's style.
                RenderInto(entry, lines, TextStyle.Book);
                return;
        }
    }

    private static void RenderQuote(JObject quote, JToken? content, List<string> lines, int depth)
    {
        lines.AddRange(BookLines(content, depth + 1).Where(line => !string.IsNullOrWhiteSpace(line)).Select(line => "> " + line.Trim()));
        string by = quote["by"] != null ? StripTags((string?)quote["by"], TextStyle.Book) : "";
        string from = quote["from"] != null ? StripTags((string?)quote["from"], TextStyle.Book) : "";
        if (by.Length > 0 || from.Length > 0)
        {
            lines.Add("> — " + by + (by.Length > 0 && from.Length > 0 ? ", " : "") + (from.Length > 0 ? "*" + from + "*" : ""));
        }
    }

    /// <summary>A section: a heading at the first levels, a run-in title deeper, or only its content when it has no name.</summary>
    private static void RenderBookSection(string? name, JToken? content, List<string> lines, int depth, int headingLevels)
    {
        if (string.IsNullOrEmpty(name))
        {
            RenderBookInto(content, lines, depth + 1, headingLevels);
            return;
        }

        if (depth >= 1 && depth <= headingLevels)
        {
            lines.Add(new string('#', depth + 1) + " " + name);
            RenderBookInto(content, lines, depth + 1, headingLevels);
            return;
        }

        var inner = new List<string>();
        RenderBookInto(content, inner, depth + 1, headingLevels);
        int first = inner.FindIndex(line => !string.IsNullOrWhiteSpace(line));

        // A run-in title starts the first paragraph, not a heading, list or table of the section.
        if (first < 0)
        {
            lines.Add(name + ".");
        }
        else if (IsPlainLine(inner[first]))
        {
            inner[first] = name + ". " + inner[first];
        }
        else
        {
            inner.Insert(first, name + ".");
        }

        lines.AddRange(inner);
    }

    /// <summary>The book lines of an entry with no headings.</summary>
    private static List<string> BookLines(JToken? token, int depth)
    {
        var lines = new List<string>();
        RenderBookInto(token, lines, depth, 0);
        return lines;
    }

    private static string JoinedBookLines(JToken? token, int depth) =>
        string.Join(" ", BookLines(token, depth).Where(line => !string.IsNullOrWhiteSpace(line)).Select(line => line.Trim()));

    /// <summary>A paragraph, not a heading, list item, table row, quote or sidebar line.</summary>
    private static bool IsPlainLine(string line)
    {
        string start = line.TrimStart();
        return start.Length > 0 && !start.StartsWith('#') && !start.StartsWith("• ", StringComparison.Ordinal) && !start.StartsWith('>')
            && !start.StartsWith("Sidebar:", StringComparison.Ordinal) && !start.Contains(" | ", StringComparison.Ordinal);
    }
}
