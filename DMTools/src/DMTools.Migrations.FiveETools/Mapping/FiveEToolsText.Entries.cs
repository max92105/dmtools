using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>
/// 5e.tools data text as plain text: inline tags ({@hit 5}, {@spell fireball}...) and nested "entries" structures
/// (lists, tables, sub-entries, spellcasting blocks), following the plain-text rules of the 5e.tools renderer
/// (Renderer.stripTags).
/// </summary>
public static partial class FiveEToolsText
{
    /// <summary>Renders an entries array or entry object as plain text (paragraphs separated by new lines).</summary>
    public static string Render(JToken? token) => Render(token, TextStyle.Plain);

    /// <summary>Renders on one line (list items and inline content).</summary>
    public static string RenderInline(JToken? token) => RenderInline(token, TextStyle.Plain);

    internal static string Render(JToken? token, TextStyle style)
    {
        var lines = new List<string>();
        RenderInto(token, lines, style);
        return string.Join("\n", lines.Select(line => line.Trim()).Where(line => line.Length > 0));
    }

    internal static string RenderInline(JToken? token, TextStyle style) => Render(token, style).Replace("\n", " ", StringComparison.Ordinal);

    internal static void RenderInto(JToken? token, List<string> lines, TextStyle style)
    {
        switch (token)
        {
            case null or { Type: JTokenType.Null }:
                return;
            case { Type: JTokenType.String }:
                lines.Add(StripTags((string?)token, style));
                return;
            case JArray array:
                foreach (JToken child in array)
                {
                    RenderInto(child, lines, style);
                }

                return;
            case JObject entry:
                RenderEntry(entry, lines, style);
                return;
            default:
                lines.Add(token.ToString());
                return;
        }
    }

    private static void RenderEntry(JObject entry, List<string> lines, TextStyle style)
    {
        string? name = NameOf(entry, style);
        switch (TypeOf(entry))
        {
            case "list":
                lines.AddRange(ArrayOf(entry["items"]).Select(item => "• " + RenderInline(item, style)));
                return;
            case "item" or "itemSpell" or "itemSub":
                string body = RenderInline(entry["entry"] ?? entry["entries"], style);
                lines.Add(((name ?? "") + " " + body).Trim());
                return;
            case "table":
                RenderTable(entry, lines, style);
                return;
            case "inline" or "inlineBlock":
                lines.Add(string.Concat(ArrayOf(entry["entries"]).Select(part => RenderInline(part, style))));
                return;
            case "spellcasting":
                lines.Add(RenderSpellcasting(entry, includeName: true, style));
                return;
            case "link":
                lines.Add(StripTags((string?)entry["text"], style));
                return;
            case "abilityDc":
                lines.Add($"{name} save DC = 8 + your proficiency bonus + your {AttributesText(entry["attributes"])} modifier");
                return;
            case "abilityAttackMod":
                lines.Add($"{name} attack modifier = your proficiency bonus + your {AttributesText(entry["attributes"])} modifier");
                return;
            case "dice":
                lines.Add(entry["toRoll"] is JArray rolls ? string.Join(" + ", rolls.Select(roll => $"{(int?)roll["number"] ?? 1}d{(int?)roll["faces"] ?? 6}")) : "");
                return;
            default:
                // entries, inset, insetReadaloud, variant, variantInner, variantSub, section, options, quote...
                RenderSection(entry, name, lines, style);
                return;
        }
    }

    /// <summary>A named section's content, its name as a run-in title of the first paragraph.</summary>
    private static void RenderSection(JObject entry, string? name, List<string> lines, TextStyle style)
    {
        var inner = new List<string>();
        RenderInto(entry["entries"] ?? entry["entry"] ?? entry["items"], inner, style);
        if (string.IsNullOrEmpty(name))
        {
            lines.AddRange(inner);
            return;
        }

        if (inner.Count == 0)
        {
            lines.Add(name + ".");
            return;
        }

        inner[0] = name + ". " + inner[0];
        lines.AddRange(inner);
    }

    private static void RenderTable(JObject table, List<string> lines, TextStyle style)
    {
        if (table["caption"] != null)
        {
            lines.Add(StripTags((string?)table["caption"], style));
        }

        if (table["colLabels"] is JArray labels)
        {
            lines.Add(string.Join(" | ", labels.Select(label => RenderInline(label, style))));
        }

        foreach (JToken row in ArrayOf(table["rows"]))
        {
            JToken? cells = row is JObject rowObject && rowObject["row"] != null ? rowObject["row"] : row;
            if (cells is JArray cellArray)
            {
                lines.Add(string.Join(" | ", cellArray.Select(cell => RenderCell(cell, style))));
            }
        }
    }

    private static string RenderCell(JToken cell, TextStyle style)
    {
        if (cell is not JObject cellObject || (string?)cellObject["type"] != "cell")
        {
            return RenderInline(cell, style);
        }

        if (cellObject["roll"] is not JObject roll)
        {
            return RenderInline(cellObject["entry"], style);
        }

        return roll["exact"] != null ? (string?)roll["exact"] ?? "" : $"{roll["min"]}–{roll["max"]}";
    }

    private static string AttributesText(JToken? attributes)
    {
        if (attributes is not JArray array)
        {
            return "";
        }

        List<string> names = [.. array.Select(attribute => AbilityFull((string?)attribute))];
        return names.Count <= 1 ? string.Concat(names) : string.Join(", ", names.Take(names.Count - 1)) + " or " + names[^1];
    }

    /// <summary>The entry's type; "entries" when it has none.</summary>
    internal static string TypeOf(JObject entry) => (string?)entry["type"] ?? "entries";

    /// <summary>The entry's name without tags; null when it has none.</summary>
    internal static string? NameOf(JObject entry, TextStyle style) => entry["name"] != null ? StripTags((string?)entry["name"], style) : null;

    /// <summary>The array, or an empty one for anything else.</summary>
    internal static JArray ArrayOf(JToken? token) => token as JArray ?? [];
}
