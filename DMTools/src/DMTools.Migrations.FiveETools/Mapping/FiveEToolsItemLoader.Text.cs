using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>
/// The text of the items: values written into a variant's text ("{=bonusWeapon}"), expressions ("[[baseItem.value]] + 50000"),
/// and the shared descriptions ("{#itemEntry Name|Source}", "{{item.resist}}").
/// </summary>
public static partial class FiveEToolsItemLoader
{
    /// <summary>The shared descriptions of items-base.json, by name and source.</summary>
    private static Dictionary<string, JArray> SharedDescriptions(JObject baseFile)
    {
        var descriptions = new Dictionary<string, JArray>(StringComparer.OrdinalIgnoreCase);
        foreach (JObject description in Objects(baseFile["itemEntry"]))
        {
            if (description["entriesTemplate"] is JArray template)
            {
                descriptions[FiveEToolsCopyResolver.Key((string?)description["name"], (string?)description["source"])] = template;
            }
        }

        return descriptions;
    }

    /// <summary>The entries of each item that says it has references, with the references replaced.</summary>
    private static void ExpandItemEntryRefs(List<JObject> items, Dictionary<string, JArray> descriptions, List<string> warnings)
    {
        foreach (JObject item in items.Where(item => (bool?)item["hasRefs"] == true))
        {
            if (item["entries"] is JArray entries)
            {
                item["entries"] = ExpandItemEntryRefs(entries, item, descriptions, warnings);
            }
        }
    }

    /// <summary>Replaces each "{#itemEntry Name|Source}" line with the shared description it points to.</summary>
    private static JArray ExpandItemEntryRefs(JArray entries, JObject item, Dictionary<string, JArray> descriptions, List<string> warnings)
    {
        JArray result = [];
        foreach (JToken entry in entries)
        {
            switch (entry)
            {
                case { Type: JTokenType.String }:
                    AddExpandedLine(result, entry, item, descriptions, warnings);
                    break;
                case JArray nested:
                    result.Add(ExpandItemEntryRefs(nested, item, descriptions, warnings));
                    break;
                case JObject value:
                    JObject copy = [];
                    foreach (JProperty property in value.Properties())
                    {
                        copy[property.Name] = property.Value is JArray list ? ExpandItemEntryRefs(list, item, descriptions, warnings) : property.Value.DeepClone();
                    }

                    result.Add(copy);
                    break;
                default:
                    result.Add(entry.DeepClone());
                    break;
            }
        }

        return result;
    }

    /// <summary>The shared description the line points to (Dungeon Master's Guide when it names no source), or the line itself.</summary>
    private static void AddExpandedLine(JArray result, JToken line, JObject item, Dictionary<string, JArray> descriptions, List<string> warnings)
    {
        Match reference = ItemEntryRef().Match((string)line!);
        if (reference.Success)
        {
            string[] parts = reference.Groups[1].Value.Split('|');
            string key = FiveEToolsCopyResolver.Key(parts[0], parts.Length > 1 && parts[1].Trim().Length > 0 ? parts[1] : "DMG");
            if (descriptions.TryGetValue(key, out JArray? description))
            {
                foreach (JToken part in description)
                {
                    result.Add(MapStrings(part, text => ApplyTemplate(text, item)));
                }

                return;
            }

            warnings.Add($"{FiveEToolsText.Label(item)}: shared description \"{reference.Groups[1].Value}\" not found.");
        }

        result.Add(line.DeepClone());
    }

    /// <summary>"{{item.detail1}}", "{{getFullImmRes item.resist}}" (Renderer.utils.applyTemplate).</summary>
    private static string ApplyTemplate(string text, JObject item)
    {
        if (!text.Contains("{{", StringComparison.Ordinal))
        {
            return text;
        }

        return TemplateInjector().Replace(text, match =>
        {
            string[] arguments = match.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string[] path = arguments[^1].Split('.');
            if (path[0] != "item")
            {
                return "";
            }

            return ValueAt(item, path.Skip(1)) switch
            {
                JArray list => FiveEToolsText.JoinConjunct([.. list.Select(value => value.Type == JTokenType.String ? (string)value! : FiveEToolsText.RenderInline(value))]),
                JValue { Type: not JTokenType.Null } value => InvariantText(value),
                _ => "",
            };
        });
    }

    /// <summary>"{=bonusWeapon}", "{=baseName/l}"... (Renderer.applyProperties).</summary>
    private static string ApplyProperties(string text, Dictionary<string, string> values, string who, List<string> warnings)
    {
        if (!text.Contains("{=", StringComparison.Ordinal))
        {
            return text;
        }

        return PropertyInjector().Replace(text, match =>
        {
            if (!values.TryGetValue(match.Groups[1].Value, out string? value))
            {
                warnings.Add($"{who}: no value for \"{match.Value}\".");
                return "";
            }

            foreach (char modifier in match.Groups[2].Value)
            {
                value = modifier switch
                {
                    'a' => value.Length > 0 && "aeiou".Contains(char.ToLowerInvariant(value[0]), StringComparison.Ordinal) ? "an" : "a",
                    'l' => value.ToLowerInvariant(),
                    't' => FiveEToolsText.TitleCase(value),
                    'u' => value.ToUpperInvariant(),
                    _ => Unsupported(value, modifier, match.Value, who, warnings),
                };
            }

            return value;
        });
    }

    /// <summary>Notes a modifier the import does not know; the value stays as it is.</summary>
    private static string Unsupported(string value, char modifier, string tag, string who, List<string> warnings)
    {
        warnings.Add($"{who}: unsupported modifier \"{modifier}\" in \"{tag}\".");
        return value;
    }

    /// <summary>"[[baseItem.value]] + 50000" → 51500. Null when a variable has no value or the expression cannot be computed.</summary>
    private static decimal? EvaluateExpression(string? expression, JObject baseItem, JObject specific)
    {
        bool missing = false;
        string resolved = ExpressionVariable().Replace(expression ?? "", match =>
        {
            string[] path = match.Groups[1].Value.Split('.');
            JToken? value = path[0] switch
            {
                "baseItem" => ValueAt(baseItem, path.Skip(1)),
                "item" => ValueAt(specific, path.Skip(1)),
                _ => ValueAt(specific, path),
            };
            if (value is not JValue { Type: not JTokenType.Null } number)
            {
                missing = true;
                return "0";
            }

            return InvariantText(number);
        });
        if (missing || resolved.Trim().Length == 0)
        {
            return null;
        }

        try
        {
            using var table = new DataTable { Locale = CultureInfo.InvariantCulture };
            return Convert.ToDecimal(table.Compute(resolved, null), CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            // The expression comes from the data: whatever the computation throws, the variant has no such value.
            return null;
        }
    }

    /// <summary>The token at the path of property names; null when the path leaves the objects.</summary>
    private static JToken? ValueAt(JToken? root, IEnumerable<string> path)
    {
        foreach (string key in path)
        {
            if (root is not JObject value)
            {
                return null;
            }

            root = value[key];
        }

        return root;
    }

    /// <summary>The values of both lists, each once.</summary>
    private static JArray Union(JArray? first, JArray? second)
    {
        JArray result = [];
        foreach (JToken value in (first ?? []).Concat(second ?? []))
        {
            if (!result.Any(present => JToken.DeepEquals(present, value)))
            {
                result.Add(value.DeepClone());
            }
        }

        return result;
    }

    /// <summary>Copy of the token with every string value transformed.</summary>
    private static JToken MapStrings(JToken token, Func<string, string> transform)
    {
        switch (token)
        {
            case { Type: JTokenType.String }:
                return transform((string)token!);
            case JArray array:
                return new JArray(array.Select(item => MapStrings(item, transform)));
            case JObject value:
                JObject copy = [];
                foreach (JProperty property in value.Properties())
                {
                    copy[property.Name] = MapStrings(property.Value, transform);
                }

                return copy;
            default:
                return token.DeepClone();
        }
    }

    [GeneratedRegex(@"\{=([^}/]+)(?:/([^}]*))?\}")]
    private static partial Regex PropertyInjector();

    [GeneratedRegex(@"\{\{([^}]+)\}\}")]
    private static partial Regex TemplateInjector();

    [GeneratedRegex(@"^\{#itemEntry ([^}]+)\}$")]
    private static partial Regex ItemEntryRef();

    [GeneratedRegex(@"\[\[([^\]]+)\]\]")]
    private static partial Regex ExpressionVariable();
}
