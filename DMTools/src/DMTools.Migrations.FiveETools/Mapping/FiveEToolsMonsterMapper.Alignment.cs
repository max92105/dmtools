using DMTools.Domain.Monsters;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>The alignment of a monster: 5e.tools alignment codes → "Lawful Evil", "Any Non-Good Alignment"... (Parser.alignmentListToFull).</summary>
public static partial class FiveEToolsMonsterMapper
{
    private static string MapAlignment(JToken? alignment)
    {
        string text = AlignmentListText(alignment as JArray);
        if (string.IsNullOrWhiteSpace(text))
        {
            return "Unaligned";
        }

        return Alignments.All.FirstOrDefault(known => string.Equals(known, text, StringComparison.OrdinalIgnoreCase)) ?? FiveEToolsText.TitleCase(text);
    }

    private static string AlignmentListText(JArray? list)
    {
        if (list == null || list.Count == 0)
        {
            return "";
        }

        if (list.Any(code => code.Type != JTokenType.String))
        {
            return string.Join(" or ", list.OfType<JObject>().Select(alternative =>
                alternative["special"] != null || alternative["chance"] != null || alternative["note"] != null
                    ? AlignmentText(alternative)
                    : AlignmentListText(alternative["alignment"] as JArray)));
        }

        List<string?> codes = [.. list.Select(code => (string?)code)];
        return CodesText(codes) ?? string.Join(" ", codes.Select(AlignmentCodeText));
    }

    /// <summary>The wording of a set of codes ("any non-good alignment"), or null when it is the codes one after the other.</summary>
    private static string? CodesText(List<string?> codes) => codes.Count switch
    {
        1 => AlignmentCodeText(codes[0]),
        3 when codes.Contains("NX") && codes.Contains("NY") && codes.Contains("N") => "any neutral alignment",
        5 when !codes.Contains("G") => "any non-good alignment",
        5 when !codes.Contains("E") => "any non-evil alignment",
        5 when !codes.Contains("L") => "any non-lawful alignment",
        5 when !codes.Contains("C") => "any non-chaotic alignment",
        4 when !codes.Contains("L") && !codes.Contains("NX") => "any chaotic alignment",
        4 when !codes.Contains("G") && !codes.Contains("NY") => "any evil alignment",
        4 when !codes.Contains("C") && !codes.Contains("NX") => "any lawful alignment",
        4 when !codes.Contains("E") && !codes.Contains("NY") => "any good alignment",
        6 => "any alignment",
        _ => null,
    };

    /// <summary>A special alignment, or alignments with their chance and note ("chaotic evil (50%)").</summary>
    private static string? AlignmentText(JObject alignment)
    {
        if (alignment["special"] != null)
        {
            return (string?)alignment["special"];
        }

        return AlignmentListText(alignment["alignment"] as JArray)
            + (alignment["chance"] != null ? $" ({FiveEToolsText.ValueText(alignment["chance"])}%)" : "")
            + (alignment["note"] != null ? $" ({FiveEToolsText.ValueText(alignment["note"])})" : "");
    }

    private static string? AlignmentCodeText(string? code) => (code ?? "").ToUpperInvariant() switch
    {
        "L" => "lawful",
        "N" => "neutral",
        "NX" => "neutral (law/chaos axis)",
        "NY" => "neutral (good/evil axis)",
        "C" => "chaotic",
        "G" => "good",
        "E" => "evil",
        "U" => "unaligned",
        "A" => "any alignment",
        _ => code,
    };
}
