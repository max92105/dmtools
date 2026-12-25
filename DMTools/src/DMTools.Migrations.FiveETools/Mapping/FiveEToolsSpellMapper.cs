using DMTools.Domain.Spells;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>Converts a 5e.tools spell (data/spells/spells-*.json) to a DM Tools <see cref="Spell"/>.</summary>
public static class FiveEToolsSpellMapper
{
    private static readonly Dictionary<string, string> Schools = new(StringComparer.OrdinalIgnoreCase)
    {
        ["A"] = "Abjuration",
        ["C"] = "Conjuration",
        ["D"] = "Divination",
        ["E"] = "Enchantment",
        ["V"] = "Evocation",
        ["I"] = "Illusion",
        ["N"] = "Necromancy",
        ["T"] = "Transmutation",
        ["P"] = "Psionic",
    };

    /// <summary>The spell, with a new id.</summary>
    public static Spell Map(JObject spell)
    {
        ArgumentNullException.ThrowIfNull(spell);
        List<JObject> durations = [.. FiveEToolsText.ArrayOf(spell["duration"]).OfType<JObject>()];
        return new Spell
        {
            Id = Guid.NewGuid(),
            Name = (string?)spell["name"] ?? "",
            Source = (string?)spell["source"] ?? "",
            Level = (int?)spell["level"] ?? 0,
            School = SchoolName((string?)spell["school"]),
            Ritual = (bool?)spell["meta"]?["ritual"] == true,
            Concentration = durations.Any(duration => (bool?)duration["concentration"] == true),
            CastingTime = MapTime(spell["time"] as JArray),
            Range = MapRange(spell["range"] as JObject),
            Components = MapComponents(spell["components"] as JObject),
            Duration = string.Join(" or ", durations.Select(MapDuration)),
            Classes = ClassNames(spell),
            Description = Description(spell),
        };
    }

    /// <summary>The school's name, or the code itself when it is not one of the known schools
    /// (null when the spell has none: the shipped database was built that way).</summary>
    private static string SchoolName(string? code) =>
        Schools.TryGetValue(code ?? "", out string? school) ? school : code!;

    /// <summary>"Bard, Sorcerer, Wizard": the classes whose list has the spell, sorted.</summary>
    private static string ClassNames(JObject spell) =>
        string.Join(", ", FiveEToolsText.ArrayOf(spell["classes"]?["fromClassList"])
            .Select(spellClass => (string?)spellClass["name"])
            .Where(name => !string.IsNullOrEmpty(name))
            .Distinct()
            .Order(StringComparer.Ordinal));

    /// <summary>The spell's text, then its "At Higher Levels" text, one per line.</summary>
    private static string Description(JObject spell) =>
        string.Join("\n", new[] { FiveEToolsText.Render(spell["entries"]), FiveEToolsText.Render(spell["entriesHigherLevel"]) }
            .Where(text => text.Length > 0));

    /// <summary>"1 action", "1 reaction, which you take when..."</summary>
    private static string MapTime(JArray? times) =>
        times == null ? "" : string.Join(" or ", times.OfType<JObject>().Select(TimeText));

    private static string TimeText(JObject time)
    {
        int number = (int?)time["number"] ?? 1;
        string unit = (string?)time["unit"] ?? "";
        string text = Plural(number, unit == "bonus" ? "bonus action" : unit);
        return time["condition"] != null ? text + ", " + FiveEToolsText.StripTags((string?)time["condition"]) : text;
    }

    /// <summary>"150 feet", "Touch", "Self (15-foot cone)", "Sight"...</summary>
    private static string MapRange(JObject? range)
    {
        if (range == null)
        {
            return "";
        }

        string type = (string?)range["type"] ?? "";
        JObject? distance = range["distance"] as JObject;
        string distanceType = (string?)distance?["type"] ?? "";
        int? amount = (int?)distance?["amount"];
        return type switch
        {
            "special" => "Special",
            "point" => PointRange(distanceType, amount),

            // An area centered on the caster: radius, sphere, cone, line, cube, hemisphere.
            _ => $"Self ({amount}-{(distanceType == "miles" ? "mile" : "foot")} {type})",
        };
    }

    private static string PointRange(string distanceType, int? amount) => distanceType switch
    {
        "self" => "Self",
        "touch" => "Touch",
        "sight" => "Sight",
        "unlimited" => "Unlimited",
        _ => amount.HasValue ? Distance(amount.Value, distanceType) : FiveEToolsText.TitleCase(distanceType),
    };

    private static string Distance(int amount, string unit) => unit switch
    {
        "feet" => amount + (amount == 1 ? " foot" : " feet"),
        "miles" => amount + (amount == 1 ? " mile" : " miles"),
        _ => amount + " " + unit,
    };

    /// <summary>"V, S, M (a tiny ball of bat guano and sulfur)"</summary>
    private static string MapComponents(JObject? components)
    {
        if (components == null)
        {
            return "";
        }

        IEnumerable<string?> parts =
        [
            (bool?)components["v"] == true ? "V" : null,
            (bool?)components["s"] == true ? "S" : null,
            components["m"] != null ? MaterialText(components["m"]!) : null,
            (bool?)components["r"] == true ? "R" : null,
        ];
        return string.Join(", ", parts.OfType<string>());
    }

    private static string MaterialText(JToken material)
    {
        string? text = material.Type switch
        {
            JTokenType.Object => (string?)material["text"],
            JTokenType.String => (string?)material,
            _ => null,
        };
        return string.IsNullOrEmpty(text) ? "M" : "M (" + FiveEToolsText.StripTags(text) + ")";
    }

    /// <summary>"Instantaneous", "Concentration, up to 1 minute", "Until dispelled"...</summary>
    private static string MapDuration(JObject duration) => (string?)duration["type"] switch
    {
        "instant" => "Instantaneous",
        "special" => "Special",
        "permanent" => PermanentText(duration),
        "timed" => TimedText(duration),
        string other => FiveEToolsText.TitleCase(other),
        null => "",
    };

    /// <summary>"Permanent", "Until dispelled or triggered".</summary>
    private static string PermanentText(JObject duration)
    {
        List<string> ends = [.. FiveEToolsText.ArrayOf(duration["ends"]).Select(end => EndText((string?)end))];
        return ends.Count == 0 ? "Permanent" : "Until " + FiveEToolsText.JoinConjunct(ends, "or");
    }

    private static string EndText(string? end) => end switch
    {
        "dispel" => "dispelled",
        "trigger" => "triggered",
        "discharge" => "discharged",
        _ => end!,
    };

    /// <summary>"1 hour", "Concentration, up to 1 minute".</summary>
    private static string TimedText(JObject duration)
    {
        JObject? length = duration["duration"] as JObject;
        bool concentration = (bool?)duration["concentration"] == true;
        string text = Plural((int?)length?["amount"] ?? 1, (string?)length?["type"] ?? "");
        if ((bool?)length?["upTo"] == true || concentration)
        {
            text = "up to " + text;
        }

        return concentration ? "Concentration, " + text : FiveEToolsText.CapitalizeFirst(text);
    }

    /// <summary>"1 action", "2 actions".</summary>
    private static string Plural(int number, string unit) => number + " " + unit + (number > 1 ? "s" : "");
}
