using System.Globalization;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>The magic variants: each generic variant completed from what it gives, then applied to its matching base items.</summary>
public static partial class FiveEToolsItemLoader
{
    /// <summary>Properties a specific variant never takes from its base item.</summary>
    private static readonly string[] NotInheritedFromBase =
    [
        "value", "srd", "srd52", "basicRules", "basicRules2024", "page", "reprintedAs", "referenceSources",
        "hasFluff", "hasFluffImages",
    ];

    /// <summary>"inherits" properties that are not copied as they are on the generic variant itself.</summary>
    private static readonly HashSet<string> GenericBlocklist = new(StringComparer.Ordinal)
    {
        "entries", "propertyAdd", "namePrefix", "nameSuffix", "propertyRemove",
    };

    private static readonly Dictionary<string, string> DamageTypes = new(StringComparer.Ordinal)
    {
        ["A"] = "acid",
        ["B"] = "bludgeoning",
        ["C"] = "cold",
        ["F"] = "fire",
        ["O"] = "force",
        ["L"] = "lightning",
        ["N"] = "necrotic",
        ["P"] = "piercing",
        ["I"] = "poison",
        ["Y"] = "psychic",
        ["R"] = "radiant",
        ["S"] = "slashing",
        ["T"] = "thunder",
    };

    private static readonly string[] InjectedBonuses =
    [
        "bonusAc", "bonusWeapon", "bonusWeaponAttack", "bonusWeaponDamage", "bonusWeaponCritDamage",
        "bonusSpellAttack", "bonusSpellSaveDc", "bonusSavingThrow",
    ];

    /// <summary>Port of Renderer.item._genericVariants_addInheritedPropertiesToSelf.</summary>
    private static void AddInheritedPropertiesToSelf(JObject generic, List<string> warnings)
    {
        if (generic["inherits"] is not JObject inherits)
        {
            return;
        }

        foreach (JProperty property in inherits.Properties().Where(property => !GenericBlocklist.Contains(property.Name)))
        {
            if (property.Value.Type == JTokenType.Null)
            {
                generic.Remove(property.Name);
            }
            else
            {
                generic[property.Name] = generic[property.Name] is JArray own && property.Value is JArray inherited
                    ? new JArray(own.Concat(inherited))
                    : property.Value.DeepClone();
            }
        }

        if (generic["entries"] == null && inherits["entries"] != null)
        {
            Dictionary<string, string> values = new(StringComparer.Ordinal);
            foreach (JProperty property in inherits.Properties().Where(property => property.Value is JValue { Type: not JTokenType.Null }))
            {
                values[property.Name] = InvariantText((JValue)property.Value);
            }

            generic["entries"] = MapStrings(inherits["entries"]!, text => ApplyProperties(text, values, FiveEToolsText.Label(generic), warnings));
        }

        if (inherits["propertyAdd"] is JArray added)
        {
            generic["property"] = new JArray(FiveEToolsText.ArrayOf(generic["property"]).Concat(added));
        }
    }

    /// <summary>Port of Renderer.item._createSpecificVariants: every generic variant applied to its matching base items.</summary>
    private static List<JObject> CreateSpecificVariants(List<JObject> baseItems, List<JObject> generics, List<string> warnings)
    {
        List<JObject> result = [];
        Dictionary<JObject, HashSet<string>> categories = generics.ToDictionary(generic => generic, _ => new HashSet<string>(StringComparer.Ordinal));
        Dictionary<JObject, List<string>> baseNames = generics.ToDictionary(generic => generic, _ => new List<string>());

        // A pack ("Arrows (20)") takes no variant.
        foreach (JObject baseItem in baseItems.Where(baseItem => baseItem["packContents"] == null))
        {
            foreach (JObject generic in generics.Where(generic => Applies(generic, baseItem)))
            {
                string who = $"{FiveEToolsText.ValueText(generic["name"])} applied to {FiveEToolsText.Label(baseItem)}";
                try
                {
                    JObject specific = CreateSpecificVariant(new Variant(baseItem, generic, (JObject)generic["inherits"]!, who, warnings));
                    result.Add(specific);
                    categories[generic].Add(FiveEToolsItemMapper.CategoryOf(specific));
                    baseNames[generic].Add((string?)baseItem["name"] ?? "");
                }
                catch (Exception exception)
                {
                    // The data has no schema the code can trust: a variant that cannot be made is noted and left out.
                    warnings.Add($"{who} not created: {exception.Message}");
                }
            }
        }

        // The generic variant is listed with the kind of item it applies to, and the base items it covers.
        foreach (JObject generic in generics)
        {
            if (categories[generic].Count == 1)
            {
                generic["_category"] = categories[generic].First();
            }

            List<string> names = [.. baseNames[generic].Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];
            if (names.Count > 0)
            {
                generic["_baseItemNames"] = new JArray(names);
            }
        }

        return result;
    }

    /// <summary>The generic variant applies to the base item: same edition, a "requires" matched, no "excludes" matched.</summary>
    private static bool Applies(JObject generic, JObject baseItem) =>
        generic["inherits"] is JObject
        && generic["requires"] is JArray requires
        && IsEditionMatch((string?)baseItem["edition"], (string?)generic["edition"])
        && requires.OfType<JObject>().Any(requirement => IsRequiresExcludesMatch(baseItem, requirement, isEvery: true))
        && !IsRequiresExcludesMatch(baseItem, generic["excludes"] as JObject, isEvery: false);

    /// <summary>
    /// 2014 ("classic") base items only take 2014 variants and 2024 ("one") base items only take 2024 or
    /// edition-less variants, so that "+1 Longsword" is not listed four times.
    /// </summary>
    private static bool IsEditionMatch(string? baseEdition, string? genericEdition) =>
        baseEdition == genericEdition || (baseEdition != "classic" && (baseEdition == null || genericEdition != "classic"));

    /// <summary>Every requirement matches (requires), or at least one does (excludes).</summary>
    private static bool IsRequiresExcludesMatch(JToken? candidate, JObject? requirements, bool isEvery)
    {
        if (candidate is not JObject item || requirements == null)
        {
            return false;
        }

        foreach (JProperty requirement in requirements.Properties())
        {
            bool isMatch = IsMatching(item[requirement.Name], requirement.Value, isEvery);
            if (isMatch != isEvery)
            {
                return isMatch;
            }
        }

        return isEvery;
    }

    private static bool IsMatching(JToken? candidate, JToken requirement, bool isEvery) => requirement switch
    {
        JArray anyOf => candidate is JArray values
            ? values.Any(value => anyOf.Any(wanted => IsSameValue(wanted, value)))
            : anyOf.Any(wanted => IsSameValue(wanted, candidate)),

        // e.g. "customProperties": { ... }
        JObject nested => IsRequiresExcludesMatch(candidate, nested, isEvery),
        _ => candidate is JArray list ? list.Any(value => IsSameValue(requirement, value)) : IsSameValue(requirement, candidate),
    };

    private static bool IsSameValue(JToken? first, JToken? second) =>
        first != null && second != null && first.Type != JTokenType.Null && second.Type != JTokenType.Null && JToken.DeepEquals(first, second);

    /// <summary>Port of Renderer.item._createSpecificVariants_createSpecificVariant.</summary>
    private static JObject CreateSpecificVariant(Variant variant)
    {
        var specific = (JObject)variant.BaseItem.DeepClone();
        foreach (string property in NotInheritedFromBase)
        {
            specific.Remove(property);
        }

        // "Remove" properties first, so that {"nameRemove": "Reagent", "nameSuffix": "Poisonous Reagent"} works.
        foreach (JProperty inherited in variant.Inherits.Properties().OrderBy(property => property.Name.Contains("Remove", StringComparison.Ordinal) ? 0 : 1).ToList())
        {
            Inherit(specific, inherited, variant);
        }

        specific["_genericVariantName"] = variant.Generic["name"];
        return specific;
    }

    private static void Inherit(JObject specific, JProperty inherited, Variant variant)
    {
        switch (inherited.Name)
        {
            case "namePrefix":
                specific["name"] = (string?)inherited.Value + (string?)specific["name"];
                break;
            case "nameSuffix":
                specific["name"] = (string?)specific["name"] + (string?)inherited.Value;
                break;
            case "nameRemove":
                specific["name"] = ((string)specific["name"]!).Replace((string)inherited.Value!, "", StringComparison.Ordinal);
                break;
            case "entries":
                InheritEntries(specific, inherited.Value, variant);
                break;
            case "vulnerable":
            case "resist":
            case "immune":
            case "conditionImmune":
                specific[inherited.Name] = Union(specific[inherited.Name] as JArray, inherited.Value as JArray);
                break;
            case "weightExpression":
            case "valueExpression":
                decimal? value = EvaluateExpression((string?)inherited.Value, variant.BaseItem, specific);
                if (value != null)
                {
                    specific[inherited.Name == "weightExpression" ? "weight" : "value"] = value.Value;
                }

                break;
            case "barding":
                specific["bardingType"] = variant.BaseItem["type"]?.DeepClone();
                break;
            case "propertyAdd":
                AddProperties(specific, inherited.Value);
                break;
            case "propertyRemove":
                RemoveProperties(specific, inherited.Value);
                break;
            default:
                if (inherited.Value.Type == JTokenType.Null)
                {
                    specific.Remove(inherited.Name);
                }
                else
                {
                    specific[inherited.Name] = inherited.Value.DeepClone();
                }

                break;
        }
    }

    /// <summary>The variant's text comes first, followed by the base item's own text.</summary>
    private static void InheritEntries(JObject specific, JToken entries, Variant variant)
    {
        Dictionary<string, string> values = InjectableProps(variant.BaseItem, variant.Inherits, (string?)variant.Generic["edition"]);
        JArray merged = [];
        foreach (JToken entry in JsonPath.AsArray(MapStrings(entries, text => ApplyProperties(text, values, variant.Who, variant.Warnings))))
        {
            merged.Add(entry);
        }

        foreach (JToken entry in FiveEToolsText.ArrayOf(specific["entries"]))
        {
            merged.Add(entry);
        }

        specific["entries"] = merged;
    }

    private static void AddProperties(JObject specific, JToken added)
    {
        JArray properties = specific["property"] as JArray ?? [];
        var present = new HashSet<string>(properties.Select(PropertyUid), StringComparer.Ordinal);
        foreach (JToken property in JsonPath.AsArray(added))
        {
            if (present.Add(PropertyUid(property)))
            {
                properties.Add(property.DeepClone());
            }
        }

        specific["property"] = properties;
    }

    private static void RemoveProperties(JObject specific, JToken removed)
    {
        if (specific["property"] is not JArray properties)
        {
            return;
        }

        var removedUids = new HashSet<string>(JsonPath.AsArray(removed).Select(PropertyUid), StringComparer.Ordinal);
        JArray kept = [.. properties.Where(property => !removedUids.Contains(PropertyUid(property)))];
        if (kept.Count > 0)
        {
            specific["property"] = kept;
        }
        else
        {
            specific.Remove("property");
        }
    }

    /// <summary>The values a variant's text can name: "{=baseName}", "{=dmgType}", "{=bonusWeapon}"...</summary>
    private static Dictionary<string, string> InjectableProps(JObject baseItem, JObject inherits, string? genericEdition)
    {
        Dictionary<string, string> values = new(StringComparer.Ordinal) { ["baseName"] = (string?)baseItem["name"] ?? "" };
        if (DamageTypes.TryGetValue((string?)baseItem["dmgType"] ?? "", out string? damageType))
        {
            values["dmgType"] = genericEdition == "classic" ? damageType : FiveEToolsText.TitleCase(damageType); // 2024 capitalises
        }

        foreach (string bonus in InjectedBonuses.Where(bonus => inherits[bonus] is JValue { Type: not JTokenType.Null }))
        {
            values[bonus] = InvariantText((JValue)inherits[bonus]!);
        }

        return values;
    }

    private static string InvariantText(JValue value) => Convert.ToString(value.Value, CultureInfo.InvariantCulture) ?? "";

    /// <summary>A generic variant applied to a base item: the two, what the variant gives, its label for warnings, and the warnings.</summary>
    private sealed record Variant(JObject BaseItem, JObject Generic, JObject Inherits, string Who, List<string> Warnings);
}
