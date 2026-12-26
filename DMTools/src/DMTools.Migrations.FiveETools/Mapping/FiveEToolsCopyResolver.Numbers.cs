using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>The variables of a copy's modifications (&lt;$name$&gt;, &lt;$to_hit__str$&gt;...) and the numbers they come from.</summary>
public sealed partial class FiveEToolsCopyResolver
{
    /// <summary>5e.tools Renderer.monster.getShortName: "the aarakocra", "The adult red dragon" → "the dragon"...</summary>
    public static string ShortName(JObject monster, bool titleCase)
    {
        ArgumentNullException.ThrowIfNull(monster);
        bool named = (bool?)monster["isNamedCreature"] == true;
        string prefix = named ? "" : titleCase ? "The " : "the ";
        string name = (string?)monster["name"] ?? "";
        JToken? shortName = monster["shortName"];
        if (shortName != null && shortName.Type == JTokenType.Boolean && (bool)shortName)
        {
            return prefix + name;
        }

        if (shortName != null && shortName.Type == JTokenType.String)
        {
            string text = (string)shortName!;
            return prefix + (prefix.Length == 0 && titleCase ? FiveEToolsText.TitleCase(text) : text.ToLowerInvariant());
        }

        string firstPart = DragonAge().Replace(name.Split(',')[0], "$1");
        return prefix + (named ? firstPart.Split(' ')[0] : firstPart.ToLowerInvariant());
    }

    /// <summary>The challenge rating as a number: "1/4" → 0.25; 0 when there is none.</summary>
    public static double CrToNumber(JToken? challengeRating)
    {
        if (challengeRating == null)
        {
            return 0;
        }

        string text = (string?)(challengeRating is JObject detailed ? detailed["cr"] : challengeRating) ?? "";
        Match fraction = Fraction().Match(text);
        if (fraction.Success)
        {
            return double.Parse(fraction.Groups[1].Value, CultureInfo.InvariantCulture) / double.Parse(fraction.Groups[2].Value, CultureInfo.InvariantCulture);
        }

        return double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out double number) ? number : 0;
    }

    /// <summary>The proficiency bonus of the challenge rating.</summary>
    public static int CrToPb(JToken? challengeRating)
    {
        double number = CrToNumber(challengeRating);
        return number < 5 ? 2 : (int)Math.Ceiling(number / 4) + 1;
    }

    /// <summary>The modifier of the entity's score ("str", "dex"...), 10 when it has none.</summary>
    public static int AbilityMod(JObject entity, string? ability)
    {
        ArgumentNullException.ThrowIfNull(entity);
        JToken? value = entity[(ability ?? "").ToLowerInvariant()];
        int score = value != null && value.Type == JTokenType.Integer ? (int)value : 10;
        return (int)Math.Floor((score - 10) / 2.0);
    }

    private static JToken ResolveVariables(JToken token, JObject entity) =>
        JsonPath.Walk(token.DeepClone(), text => Variable().Replace(text, match => ResolveVariable(match.Groups[1].Value, entity)));

    private static string ResolveVariable(string variable, JObject entity)
    {
        string[] parts = variable.Split("__", 2);
        string detail = parts.Length > 1 ? parts[1] : "";
        return parts[0] switch
        {
            "name" => (string?)entity["name"] ?? "",
            "short_name" => ShortName(entity, false),
            "title_short_name" => ShortName(entity, true),
            "title_name" => FiveEToolsText.TitleCase((string?)entity["name"]) ?? "", // old data: "Sylvira Savikas can innately cast..."
            "dc" or "spell_dc" => Number(8 + AbilityMod(entity, detail) + CrToPb(entity["cr"])),
            "to_hit" => Signed(CrToPb(entity["cr"]) + AbilityMod(entity, detail)),
            "damage_mod" => DamageModifierText(AbilityMod(entity, detail)),
            "damage_avg" => Number((int)Math.Floor(Evaluate(WithNumbers(detail, entity)))),
            "size_mult" => detail.Length == 0 ? Number(SizeMult(entity)) : Number((int)Math.Floor(SizeMult(entity) * Evaluate(detail))),
            _ => "<$" + variable + "$>",
        };
    }

    /// <summary>"", " + 3", " - 1".</summary>
    private static string DamageModifierText(int modifier) =>
        modifier == 0 ? "" : modifier > 0 ? " + " + Number(modifier) : " - " + Number(Math.Abs(modifier));

    /// <summary>The expression with the ability modifiers and the size multiplier written as numbers.</summary>
    private static string WithNumbers(string expression, JObject entity)
    {
        string withModifiers = AbilityName().Replace(expression, match => Number(AbilityMod(entity, match.Value)));
        return SizeMultiplier().Replace(withModifiers, Number(SizeMult(entity)));
    }

    private static int SizeMult(JObject entity) => ((string?)JsonPath.AsArray(entity["size"]).FirstOrDefault() ?? "M") switch
    {
        "L" => 2,
        "H" => 3,
        "G" => 4,
        _ => 1,
    };

    private static double Evaluate(string expression)
    {
        using var table = new DataTable { Locale = CultureInfo.InvariantCulture };
        return Convert.ToDouble(table.Compute(expression, ""), CultureInfo.InvariantCulture);
    }

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);

    /// <summary>"+3", "-1".</summary>
    private static string Signed(int number) => number >= 0 ? "+" + Number(number) : Number(number);

    private static int ParseInvariant(string number) => int.Parse(number, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"<\$([^$]+)\$>")]
    private static partial Regex Variable();

    [GeneratedRegex(@"(?:adult|ancient|young) \w+ (dragon|dracolich)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DragonAge();

    [GeneratedRegex(@"^\s*(\d+)\s*/\s*(\d+)")]
    private static partial Regex Fraction();

    [GeneratedRegex(@"\b(str|dex|con|int|wis|cha)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AbilityName();

    [GeneratedRegex(@"\bsize_mult\b")]
    private static partial Regex SizeMultiplier();
}
