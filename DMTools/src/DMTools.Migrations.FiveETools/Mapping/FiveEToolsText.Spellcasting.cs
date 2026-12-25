using System.Globalization;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>A spellcasting block of 5e.tools, as its stat block shows it.</summary>
public static partial class FiveEToolsText
{
    private static readonly string[] UsesPerPeriod = ["recharge", "legendary", "charges", "rest", "restLong", "daily", "weekly", "monthly", "yearly"];

    /// <summary>Renders a spellcasting block like the 5e.tools stat block (header, spell lists, footer).</summary>
    public static string RenderSpellcasting(JObject spellcasting, bool includeName = false) => RenderSpellcasting(spellcasting, includeName, TextStyle.Plain);

    internal static string RenderSpellcasting(JObject spellcasting, bool includeName, TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(spellcasting);
        var hidden = new HashSet<string?>(ArrayOf(spellcasting["hidden"]).Select(part => (string?)part));
        var lines = new List<string>();

        string header = Render(spellcasting["headerEntries"], style);
        if (includeName && spellcasting["name"] != null)
        {
            header = StripTags((string?)spellcasting["name"], style) + ". " + header;
        }

        AddIfAny(lines, header);
        AddSpellLine(lines, spellcasting, hidden, "constant", "Constant: ", style);
        AddSpellLine(lines, spellcasting, hidden, "will", "At will: ", style);
        foreach (string period in UsesPerPeriod.Where(period => spellcasting[period] is JObject && !hidden.Contains(period)))
        {
            lines.AddRange(UsesLines((JObject)spellcasting[period]!, period, style));
        }

        AddSpellLine(lines, spellcasting, hidden, "ritual", "Rituals: ", style);
        if (spellcasting["spells"] is JObject spells && !hidden.Contains("spells"))
        {
            lines.AddRange(spells.Properties().OrderBy(level => KeyNumber(level.Name)).Where(level => level.Value is JObject)
                .Select(level => SpellLevelLine(KeyNumber(level.Name), (JObject)level.Value, style)));
        }

        AddIfAny(lines, Render(spellcasting["footerEntries"], style));
        return string.Join("\n", lines);
    }

    private static void AddIfAny(List<string> lines, string line)
    {
        if (line.Length > 0)
        {
            lines.Add(line);
        }
    }

    private static void AddSpellLine(List<string> lines, JObject spellcasting, HashSet<string?> hidden, string part, string label, TextStyle style)
    {
        if (spellcasting[part] != null && !hidden.Contains(part))
        {
            lines.Add(label + SpellList(spellcasting[part], style));
        }
    }

    /// <summary>"3/day each: ..." lines, most uses first.</summary>
    private static IEnumerable<string> UsesLines(JObject uses, string period, TextStyle style) =>
        uses.Properties().OrderByDescending(property => KeyNumber(property.Name)).Select(property =>
            UsesLabel(period, KeyNumber(property.Name), style) + (property.Name.EndsWith('e') ? " each" : "") + ": " + SpellList(property.Value, style));

    private static string UsesLabel(string period, int count, TextStyle style) => period switch
    {
        "recharge" => StripTags("{@recharge " + count.ToString(CultureInfo.InvariantCulture) + "}", style),
        "legendary" => Count(count, "legendary action"),
        "charges" => Count(count, "charge"),
        "rest" => count.ToString(CultureInfo.InvariantCulture) + "/rest",
        "restLong" => count.ToString(CultureInfo.InvariantCulture) + "/long rest",
        "daily" => count.ToString(CultureInfo.InvariantCulture) + "/day",
        "weekly" => count.ToString(CultureInfo.InvariantCulture) + "/week",
        "monthly" => count.ToString(CultureInfo.InvariantCulture) + "/month",
        _ => count.ToString(CultureInfo.InvariantCulture) + "/year",
    };

    private static string Count(int count, string noun) => count.ToString(CultureInfo.InvariantCulture) + " " + noun + (count == 1 ? "" : "s");

    /// <summary>"3rd level (2 slots): ...", "Cantrips (at will): ...".</summary>
    private static string SpellLevelLine(int level, JObject spells, TextStyle style)
    {
        string levelText = level == 0 ? "Cantrips" : Ordinal(level) + " level";
        int? slots = (int?)spells["slots"];
        string slotText = slots == null ? " (at will)" : slots > 0 ? $" ({slots} slot{(slots > 1 ? "s" : "")})" : "";
        int? lower = (int?)spells["lower"];
        if (lower != null && lower != level)
        {
            levelText = Ordinal(lower.Value) + "-" + levelText;
            if (slots != null)
            {
                slotText = slots > 0 ? $" ({slots} {Ordinal(level)}-level slot{(slots > 1 ? "s" : "")})" : "";
            }
        }

        string list = SpellList(spells["spells"], style);
        return levelText + slotText + ": " + (list.Length > 0 ? list : "—");
    }

    private static string SpellList(JToken? list, TextStyle style) =>
        list is not JArray spells
            ? ""
            : string.Join(", ", spells
                .Where(spell => spell is not JObject spellObject || (bool?)spellObject["hidden"] != true)
                .Select(spell => spell is JObject spellObject ? StripTags((string?)spellObject["entry"], style) : StripTags((string?)spell, style)));

    private static int KeyNumber(string key)
    {
        Match number = Digits().Match(key);
        return number.Success ? int.Parse(number.Value, CultureInfo.InvariantCulture) : 0;
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex Digits();
}
