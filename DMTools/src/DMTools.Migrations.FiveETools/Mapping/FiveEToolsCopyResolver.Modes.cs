using System.Globalization;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>The modification modes of a copy that work on any entity: strings, arrays and properties.</summary>
public sealed partial class FiveEToolsCopyResolver
{
    /// <summary>Applies each modification of one property ("trait", "_" for the whole entity...) to the copy.</summary>
    private void HandleProp(JObject copyTo, JArray modificationInfos, string? property, string who)
    {
        string[]? path = property?.Split('.');
        foreach (JToken info in modificationInfos)
        {
            if (info.Type != JTokenType.String)
            {
                Apply(new Modification(copyTo, path, property, (JObject)info, who));
            }
            else if ((string?)info == "remove" && path != null)
            {
                JsonPath.Remove(copyTo, path);
            }
            else
            {
                Warnings.Add($"{who}: unknown mode \"{FiveEToolsText.ValueText(info)}\".");
            }
        }
    }

    private void Apply(Modification modification)
    {
        string? mode = (string?)modification.Info["mode"];
        switch (mode)
        {
            case "appendStr":
                AppendString(modification);
                break;
            case "replaceName":
                ReplaceText(modification, onlyNames: true);
                break;
            case "replaceTxt":
                ReplaceText(modification, onlyNames: false);
                break;
            case "prependArr":
                AddItems(modification, atStart: true);
                break;
            case "appendArr":
                AddItems(modification, atStart: false);
                break;
            case "appendIfNotExistsArr":
                AddMissingItems(modification);
                break;
            case "replaceArr":
                if (!ReplaceArr(modification))
                {
                    Warnings.Add($"{modification.Who}: replaceArr on \"{modification.Property}\" found nothing to replace ({FiveEToolsText.ValueText(modification.Info["replace"])}).");
                }

                break;
            case "replaceOrAppendArr":
                if (!ReplaceArr(modification))
                {
                    AddItems(modification, atStart: false);
                }

                break;
            case "insertArr":
                InsertItems(modification);
                break;
            case "removeArr":
                RemoveItems(modification);
                break;
            case "renameArr":
                RenameItems(modification);
                break;
            case "calculateProp":
                CalculateProperty(modification);
                break;
            case "scalarAddProp":
            case "scalarMultProp":
                ScaleProperty(modification, add: mode == "scalarAddProp");
                break;
            case "setProp":
                JsonPath.Set(modification.Target, FullPath(modification), modification.Info["value"]!.DeepClone());
                break;
            case "prefixSuffixStringProp":
                PrefixSuffixString(modification);
                break;
            default:
                ApplyBestiaryMode(modification, mode);
                break;
        }
    }

    private static void AppendString(Modification modification)
    {
        string? existing = (string?)JsonPath.Get(modification.Target, modification.Path);
        string? text = (string?)modification.Info["str"];
        JsonPath.Set(modification.Target, modification.Path, existing != null ? existing + ((string?)modification.Info["joiner"] ?? "") + text : text);
    }

    /// <summary>The items before or after those of the array, or the items alone when there is no array.</summary>
    private static void AddItems(Modification modification, bool atStart)
    {
        JArray items = JsonPath.AsArray(modification.Info["items"]);
        JArray value = JsonPath.Get(modification.Target, modification.Path) is not JArray existing ? items
            : atStart ? new JArray(items.Concat(existing))
            : new JArray(existing.Concat(items));
        JsonPath.Set(modification.Target, modification.Path, value);
    }

    private static void AddMissingItems(Modification modification)
    {
        JArray items = JsonPath.AsArray(modification.Info["items"]);
        if (JsonPath.Get(modification.Target, modification.Path) is not JArray existing)
        {
            JsonPath.Set(modification.Target, modification.Path, items);
            return;
        }

        // Checked one by one: an item added counts for the next ones.
        foreach (JToken item in items)
        {
            if (!existing.Any(present => JToken.DeepEquals(present, item)))
            {
                existing.Add(item);
            }
        }
    }

    private static void InsertItems(Modification modification)
    {
        var existing = (JArray)JsonPath.Get(modification.Target, modification.Path)!;
        int index = (int)modification.Info["index"]!;
        if (index < 0 || index > existing.Count)
        {
            index = existing.Count;
        }

        foreach (JToken item in JsonPath.AsArray(modification.Info["items"]).Reverse())
        {
            existing.Insert(index, item);
        }
    }

    /// <summary>Removes items by name ("names") or by value ("items"); a name not found is a warning unless "force".</summary>
    private void RemoveItems(Modification modification)
    {
        if (JsonPath.Get(modification.Target, modification.Path) is not JArray existing)
        {
            return;
        }

        if (modification.Info["names"] == null)
        {
            foreach (JToken item in JsonPath.AsArray(modification.Info["items"]))
            {
                existing.FirstOrDefault(present => JToken.DeepEquals(present, item))?.Remove();
            }

            return;
        }

        foreach (JToken name in JsonPath.AsArray(modification.Info["names"]))
        {
            JToken? found = existing.FirstOrDefault(present => present is JObject entry && (string?)entry["name"] == (string?)name);
            if (found != null)
            {
                found.Remove();
            }
            else if ((bool?)modification.Info["force"] != true)
            {
                Warnings.Add($"{modification.Who}: removeArr could not find \"{FiveEToolsText.ValueText(name)}\" in \"{modification.Property}\".");
            }
        }
    }

    private static void RenameItems(Modification modification)
    {
        if (JsonPath.Get(modification.Target, modification.Path) is not JArray existing)
        {
            return;
        }

        foreach (JToken rename in JsonPath.AsArray(modification.Info["renames"]))
        {
            JObject? entry = existing.OfType<JObject>().FirstOrDefault(found => (string?)found["name"] == (string?)rename["rename"]);
            entry?["name"] = rename["with"];
        }
    }

    /// <summary>A property computed from a formula with the proficiency bonus and Dexterity modifier ("&lt;$prof_bonus$&gt; + 10").</summary>
    private static void CalculateProperty(Modification modification)
    {
        string formula = Variable().Replace((string)modification.Info["formula"]!, match => match.Groups[1].Value switch
        {
            "prof_bonus" => CrToPb(modification.Target["cr"]).ToString(CultureInfo.InvariantCulture),
            "dex_mod" => AbilityMod(modification.Target, "dex").ToString(CultureInfo.InvariantCulture),
            _ => "0",
        });
        JObject target = JsonPath.GetOrCreateObject(modification.Target, modification.Path);
        target[(string)modification.Info["prop"]!] = (int)Math.Floor(Evaluate(formula));
    }

    /// <summary>Adds to or multiplies a number ("+3" stays a signed string); "*" for every property of the object.</summary>
    private static void ScaleProperty(Modification modification, bool add)
    {
        if (JsonPath.Get(modification.Target, modification.Path) is not JObject target)
        {
            return;
        }

        double scalar = (double)modification.Info["scalar"]!;
        bool floor = (bool?)modification.Info["floor"] == true || add;
        string? property = (string?)modification.Info["prop"];
        List<string> names = property == "*" ? [.. target.Properties().Select(found => found.Name)] : [property ?? throw new InvalidOperationException("no \"prop\" to scale")];
        foreach (string name in names)
        {
            JToken? value = target[name];
            if (value == null || !double.TryParse((string?)value, NumberStyles.Any, CultureInfo.InvariantCulture, out double number))
            {
                continue;
            }

            double scaled = add ? number + scalar : number * scalar;
            if (floor)
            {
                scaled = Math.Floor(scaled);
            }

            target[name] = value.Type == JTokenType.String ? (JToken)((scaled >= 0 ? "+" : "") + scaled.ToString(CultureInfo.InvariantCulture)) : (JToken)scaled;
        }
    }

    private static void PrefixSuffixString(Modification modification)
    {
        string[] path = FullPath(modification);
        if (JsonPath.Get(modification.Target, path) is JValue { Type: JTokenType.String } text)
        {
            JsonPath.Set(modification.Target, path, ((string?)modification.Info["prefix"] ?? "") + (string?)text + ((string?)modification.Info["suffix"] ?? ""));
        }
    }

    /// <summary>The modification's path ("*" is none) followed by its "prop" path.</summary>
    private static string[] FullPath(Modification modification)
    {
        List<string> path = [];
        if (modification.Path != null && !(modification.Path.Length == 1 && modification.Path[0] == "*"))
        {
            path.AddRange(modification.Path);
        }

        if (modification.Info["prop"] != null)
        {
            path.AddRange(((string?)modification.Info["prop"] ?? "").Split('.'));
        }

        return [.. path];
    }

    /// <summary>Replaces text in the names, or in the strings and entries, of the entries of an array (a regex, with flags).</summary>
    private static void ReplaceText(Modification modification, bool onlyNames)
    {
        if (JsonPath.Get(modification.Target, modification.Path) is not JArray entries)
        {
            return;
        }

        JObject info = modification.Info;
        var pattern = new Regex((string)info["replace"]!, ((string?)info["flags"] ?? "").Contains('i', StringComparison.Ordinal) ? RegexOptions.IgnoreCase : RegexOptions.None);
        string with = (string?)info["with"] ?? "";
        bool tagInsensitive = (bool?)info["tagInsensitive"] == true;
        string Replace(string text) => tagInsensitive ? pattern.Replace(text, with) : ReplaceOutsideTags(text, pattern, with);

        if (onlyNames)
        {
            foreach (JObject entry in entries.OfType<JObject>().Where(entry => entry["name"] != null))
            {
                entry["name"] = JsonPath.Walk(entry["name"]!, Replace);
            }

            return;
        }

        List<string?> properties = info["props"] is JArray named
            ? [.. named.Select(name => name.Type == JTokenType.Null ? null : (string?)name)]
            : [null, "entries", "headerEntries", "footerEntries"];
        if (properties.Contains(null))
        {
            for (int index = 0; index < entries.Count; index++)
            {
                if (entries[index].Type == JTokenType.String)
                {
                    entries[index] = Replace((string)entries[index]!);
                }
            }
        }

        foreach (JObject entry in entries.OfType<JObject>())
        {
            foreach (string property in properties.OfType<string>().Where(property => entry[property] != null))
            {
                entry[property] = JsonPath.Walk(entry[property]!, Replace);
            }
        }
    }

    /// <summary>The replacement applied outside the {@tag ...} of the text.</summary>
    private static string ReplaceOutsideTags(string text, Regex pattern, string with) =>
        string.Concat(Tag().Split(text).Select(part => part.StartsWith("{@", StringComparison.Ordinal) ? part : pattern.Replace(part, with)));

    /// <summary>Replaces the item found by regex on its name, by index, or by name, with the items; false when none is found.</summary>
    private static bool ReplaceArr(Modification modification)
    {
        if (JsonPath.Get(modification.Target, modification.Path) is not JArray existing)
        {
            return false;
        }

        int index = ReplacedIndex(existing, modification.Info["replace"]);
        if (index < 0 || index >= existing.Count)
        {
            return false;
        }

        existing.RemoveAt(index);
        foreach (JToken item in JsonPath.AsArray(modification.Info["items"]).Reverse())
        {
            existing.Insert(index, item);
        }

        return true;
    }

    private static int ReplacedIndex(JArray existing, JToken? replace)
    {
        if (replace is JObject byRegex && byRegex["regex"] != null)
        {
            var pattern = new Regex((string)byRegex["regex"]!, ((string?)byRegex["flags"] ?? "").Contains('i', StringComparison.Ordinal) ? RegexOptions.IgnoreCase : RegexOptions.None);
            return existing.ToList().FindIndex(item => NameOf(item) is { } name && pattern.IsMatch(name));
        }

        if (replace is JObject byIndex && byIndex["index"] != null)
        {
            return (int)byIndex["index"]!;
        }

        string? replaced = (string?)replace;
        return existing.ToList().FindIndex(item => NameOf(item) is { } name && name == replaced);
    }

    /// <summary>An entry's name, or a string item itself; null for anything else.</summary>
    private static string? NameOf(JToken item) =>
        item is JObject entry && entry["name"] != null ? (string)entry["name"]!
        : item.Type == JTokenType.String ? (string)item!
        : null;

    [GeneratedRegex(@"(\{@[^{}]*\})")]
    private static partial Regex Tag();

    /// <summary>One modification: the copy it changes, the path and property it targets, its JSON, and the copy's label for warnings.</summary>
    private sealed record Modification(JObject Target, string[]? Path, string? Property, JObject Info, string Who);
}
