using System.Globalization;
using System.Text.RegularExpressions;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>The inline tags of 5e.tools text ({@hit 5}, {@spell fireball}...), as the 5e.tools renderer strips them.</summary>
public static partial class FiveEToolsText
{
    /// <summary>Replaces every {@tag ...} with its plain-text form (innermost first, so nesting works).</summary>
    public static string StripTags(string? text) => StripTags(text, TextStyle.Plain);

    /// <summary>"str" → "Strength"; another text is kept as it is.</summary>
    public static string AbilityFull(string? abbreviation) => (abbreviation ?? "").ToLowerInvariant() switch
    {
        "str" => "Strength",
        "dex" => "Dexterity",
        "con" => "Constitution",
        "int" => "Intelligence",
        "wis" => "Wisdom",
        "cha" => "Charisma",
        _ => abbreviation ?? "",
    };

    internal static string StripTags(string? text, TextStyle style)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }

        string previous;
        do
        {
            previous = text;
            text = InnermostTag().Replace(text, match => TagToText(match.Groups[1].Value, match.Groups[2].Success ? match.Groups[2].Value : "", style));
        }
        while (text != previous);
        return text;
    }

    private static string TagToText(string tag, string text, TextStyle style)
    {
        string[] parts = text.Split('|');
        string first = parts[0];
        string display = parts.Length > 1 ? parts[1] : "";
        return RuleTag(tag, text, first, display, parts) ?? FormattingTag(tag, first, style) ?? EntityName(tag, first, parts, style);
    }

    /// <summary>The tags of the rules (attacks, dice, saves...); null for another tag.</summary>
    private static string? RuleTag(string tag, string text, string first, string display, string[] parts) => tag switch
    {
        "h" => "Hit: ",
        "m" => "Miss: ",
        "hom" => "Hit or Miss: ",
        "atk" => AttackTagToFull(text, isRoll: false),
        "atkr" => AttackTagToFull(text, isRoll: true),
        "hit" or "d20" or "initiative" => display.Length > 0 ? display : SignedNumber(first),
        "damage" or "dice" or "autodice" => display.Length > 0 ? display : first.Replace(";", "/", StringComparison.Ordinal),
        "recharge" => Recharge(first),
        "chance" => display.Length > 0 ? display : first + " percent",
        "dc" => "DC " + (display.Length > 0 ? display : first),
        "dcYourSpellSave" => first.Length > 0 ? first : "your spell save DC",
        "hitYourSpellAttack" => first.Length > 0 ? first : "your spell attack modifier",
        "actSave" => AbilityFull(first) + " Saving Throw:",
        "actSaveSuccess" => "Success:",
        "actSaveFail" => "Failure:",
        "actSaveSuccessOrFail" => "Failure or Success:",
        "actTrigger" => "Trigger:",
        "actResponse" => "Response:",
        "scaledice" or "scaledamage" => parts.Length > 4 && parts[4].Length > 0 ? parts[4] : parts.Length > 2 ? parts[2] : first,
        _ => null,
    };

    /// <summary>The text-only tags and the links whose first part is the text shown; null for another tag.</summary>
    private static string? FormattingTag(string tag, string first, TextStyle style) => tag switch
    {
        "i" or "italic" => style == TextStyle.Book && first.Length > 0 ? "*" + first + "*" : first,
        "b" or "bold" or "s" or "strike" or "u" or "underline" or "sup" or "sub" or "kbd" or "code" or "note" or "tip"
            or "style" or "font" or "highlight" or "color" or "help" or "comic" => first,
        "book" or "adventure" or "filter" or "link" or "loader" or "5etools" or "footnote" or "homebrew" or "area" or "cite" => first,
        _ => null,
    };

    /// <summary>An entity link, {@spell name|source|display text}: the book prints spell names in italics.</summary>
    private static string EntityName(string tag, string first, string[] parts, TextStyle style)
    {
        string name = parts.Length > 2 && parts[2].Length > 0 ? parts[2] : first;
        return style == TextStyle.Book && tag == "spell" && name.Length > 0 ? "*" + name + "*" : name;
    }

    private static string SignedNumber(string text) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)
            ? (number >= 0 ? "+" : "") + number.ToString(CultureInfo.InvariantCulture)
            : text;

    private static string Recharge(string from)
    {
        if (from.Length == 0)
        {
            return "(Recharge 6)";
        }

        if (!int.TryParse(from, NumberStyles.Integer, CultureInfo.InvariantCulture, out int roll))
        {
            return "(Recharge ?)";
        }

        return roll < 6 ? $"(Recharge {roll}–6)" : $"(Recharge {roll})";
    }

    /// <summary>"mw" → "Melee Weapon Attack:", "mw,rw" → "Melee or Ranged Weapon Attack:".</summary>
    private static string AttackTagToFull(string tagText, bool isRoll)
    {
        List<List<char>> groups = [.. tagText.ToLowerInvariant().Split(',').Select(group => group.Trim()).Where(group => group.Length > 0).Select(group => group.ToList())];

        // A letter repeated in a later group is dropped ("mw,rw" → "m" + "rw" → "Melee or Ranged Weapon").
        var seen = new HashSet<char>(groups.Count > 1 ? groups[^1] : []);
        for (int index = groups.Count - 2; index >= 0; index--)
        {
            groups[index] = [.. groups[index].Where(letter => seen.Add(letter))];
        }

        return string.Join("or ", groups.Select(AttackKind)) + "Attack" + (isRoll ? " Roll" : "") + ":";
    }

    private static string AttackKind(List<char> letters)
    {
        string range = letters.Contains('m') ? "Melee " : letters.Contains('r') ? "Ranged " : letters.Contains('g') ? "Magical " : letters.Contains('a') ? "Area " : "";
        string method = letters.Contains('w') ? "Weapon " : letters.Contains('s') ? "Spell " : letters.Contains('p') ? "Power " : "";
        return range + method;
    }

    [GeneratedRegex(@"\{@(\w+)(?: ([^{}]*))?\}")]
    private static partial Regex InnermostTag();
}
