using System.Globalization;
using DMTools.Domain.Loot;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>Converts a resolved 5e.tools item (see <see cref="FiveEToolsItemLoader"/>) to a DM Tools <see cref="Item"/>.</summary>
public static class FiveEToolsItemMapper
{
    private static readonly Dictionary<string, string> Categories = new(StringComparer.OrdinalIgnoreCase)
    {
        ["M"] = "Weapon",
        ["R"] = "Weapon",
        ["A"] = "Ammunition",
        ["AF"] = "Ammunition",
        ["LA"] = "Armor",
        ["MA"] = "Armor",
        ["HA"] = "Armor",
        ["S"] = "Shield",
        ["P"] = "Potion",
        ["RG"] = "Ring",
        ["RD"] = "Rod",
        ["SC"] = "Scroll",
        ["WD"] = "Wand",
        ["$"] = "Treasure",
        ["$A"] = "Treasure",
        ["$C"] = "Treasure",
        ["$G"] = "Treasure",
        ["G"] = "Adventuring Gear",
        ["AT"] = "Tools",
        ["T"] = "Tools",
        ["GS"] = "Tools",
        ["INS"] = "Instrument",
        ["SCF"] = "Spellcasting Focus",
        ["TG"] = "Trade Good",
        ["TB"] = "Trade Good",
        ["FD"] = "Food & Drink",
        ["TAH"] = "Mounts & Vehicles",
        ["MNT"] = "Mounts & Vehicles",
        ["VEH"] = "Mounts & Vehicles",
        ["SHP"] = "Mounts & Vehicles",
        ["AIR"] = "Mounts & Vehicles",
        ["SPC"] = "Mounts & Vehicles",
        ["EXP"] = "Explosive",
        ["OTH"] = "Other",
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

    private static readonly Dictionary<string, string> WeaponProperties = new(StringComparer.Ordinal)
    {
        ["A"] = "ammunition",
        ["AF"] = "ammunition",
        ["BF"] = "burst fire",
        ["F"] = "finesse",
        ["H"] = "heavy",
        ["L"] = "light",
        ["LD"] = "loading",
        ["R"] = "reach",
        ["RLD"] = "reload",
        ["S"] = "special",
        ["T"] = "thrown",
        ["2H"] = "two-handed",
        ["V"] = "versatile",
    };

    /// <summary>The item, with a new id.</summary>
    public static Item Map(JObject item)
    {
        ArgumentNullException.ThrowIfNull(item);
        string rarity = (string?)item["rarity"] ?? "None";
        JToken? attunement = item["reqAttune"];
        return new Item
        {
            Id = Guid.NewGuid(),
            Name = (string?)item["name"] ?? "",
            Source = (string?)item["source"] ?? "",
            Category = MapCategory(item),
            Rarity = MapRarity(rarity),
            IsMagic = !string.Equals(rarity, "None", StringComparison.OrdinalIgnoreCase),
            Properties = MapProperties(item),
            RequiresAttunement = RequiresAttunement(attunement),
            AttunementNote = attunement?.Type == JTokenType.String ? FiveEToolsText.StripTags((string?)attunement).TrimEnd('.') : "",
            ValueGp = Number(item["value"]) / 100m,
            Weight = Number(item["weight"]),
            Description = Description(item),
        };
    }

    /// <summary>Category of a resolved item: Weapon, Armor, Wondrous Item, Potion...</summary>
    public static string CategoryOf(JObject item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return MapCategory(item);
    }

    /// <summary>Attunement is true, or a restriction such as "by a wizard".</summary>
    private static bool RequiresAttunement(JToken? attunement) =>
        attunement != null && attunement.Type != JTokenType.Null && !(attunement.Type == JTokenType.Boolean && !(bool)attunement);

    private static decimal? Number(JToken? value) =>
        value != null && decimal.TryParse((string?)value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal number) ? number : null;

    private static string Description(JObject item)
    {
        IEnumerable<string?> parts =
        [
            FiveEToolsText.Render(item["entries"]),
            FiveEToolsText.Render(item["additionalEntries"]),

            // Item groups ("Ioun Stone", "Figurine of Wondrous Power"...): list the members.
            item["items"] is JArray { Count: > 0 } members ? "Includes: " + string.Join(", ", members.Select(MemberName)) + "." : null,

            // Generic magic variants ("+1 Weapon", "Antimagic Armor"...): list the base items they apply to.
            item["_baseItemNames"] is JArray { Count: > 0 } baseNames ? "Base items: " + string.Join(", ", baseNames.Select(name => (string?)name)) + "." : null,
        ];
        return string.Join("\n", parts.Where(part => !string.IsNullOrEmpty(part)));
    }

    private static string? MemberName(JToken member) =>
        member is JObject memberObject ? (string?)memberObject["name"] : BeforeBar((string?)member);

    private static string MapCategory(JObject item)
    {
        // Set by the loader on generic magic variants: the category shared by the items they apply to.
        if (item["_category"] != null)
        {
            return (string?)item["_category"] ?? "";
        }

        if ((bool?)item["staff"] == true)
        {
            return "Staff";
        }

        string type = TypeCode(item);
        return type.Length > 0 && Categories.TryGetValue(type, out string? category) ? category
            : (bool?)item["wondrous"] == true ? "Wondrous Item"
            : (bool?)item["weapon"] == true ? "Weapon"
            : (bool?)item["armor"] == true ? "Armor"
            : "Other";
    }

    /// <summary>"M" for "M|XPHB": the item type without its source.</summary>
    private static string TypeCode(JObject item) => BeforeBar((string?)item["type"]);

    private static string BeforeBar(string? text) => (text ?? "").Split('|')[0];

    private static string MapRarity(string rarity) => rarity.ToLowerInvariant() switch
    {
        "none" => "Mundane",
        "common" => "Common",
        "uncommon" => "Uncommon",
        "rare" => "Rare",
        "very rare" => "Very Rare",
        "legendary" => "Legendary",
        "artifact" => "Artifact",
        "varies" => "Varies",
        _ => FiveEToolsText.TitleCase(rarity), // "Unknown", "Unknown (Magic)"
    };

    /// <summary>"1d8 slashing, versatile (1d10)", "AC 15 + Dex (max 2), stealth disadvantage", "7 charges"...</summary>
    private static string MapProperties(JObject item)
    {
        IEnumerable<string?> parts =
        [
            item["dmg1"] != null ? DamageText(item) : null,
            .. FiveEToolsText.ArrayOf(item["property"]).Select(property => WeaponPropertyText(item, BeforeBar(FiveEToolsItemLoader.PropertyUid(property)))),
            item["ac"] != null ? ArmorClassText(item) : null,
            item["strength"] != null ? "Str " + FiveEToolsText.ValueText(item["strength"]) + " required" : null,
            (bool?)item["stealth"] == true ? "stealth disadvantage" : null,
            item["charges"] != null ? FiveEToolsText.ValueText(item["charges"]) + " charges" : null,
        ];
        return string.Join(", ", parts.OfType<string>());
    }

    /// <summary>"1d8 slashing".</summary>
    private static string DamageText(JObject item)
    {
        string damageType = DamageTypes.TryGetValue((string?)item["dmgType"] ?? "", out string? type) ? " " + type : "";
        return FiveEToolsText.StripTags((string?)item["dmg1"]) + damageType;
    }

    /// <summary>"versatile (1d10)", "thrown (range 20/60 ft.)", "finesse"; null for a property that is not listed.</summary>
    private static string? WeaponPropertyText(JObject item, string code)
    {
        if (!WeaponProperties.TryGetValue(code, out string? name))
        {
            return null;
        }

        if (code == "V" && item["dmg2"] != null)
        {
            return name + " (" + FiveEToolsText.StripTags((string?)item["dmg2"]) + ")";
        }

        return code is "T" or "A" or "AF" && item["range"] != null ? name + " (range " + FiveEToolsText.ValueText(item["range"]) + " ft.)" : name;
    }

    /// <summary>"AC +2" for a shield, "AC 11 + Dex", "AC 14 + Dex (max 2)", "AC 18".</summary>
    private static string ArmorClassText(JObject item)
    {
        string type = TypeCode(item);
        string armorClass = FiveEToolsText.ValueText(item["ac"]);
        return type switch
        {
            "S" => "AC +" + armorClass,
            "LA" => "AC " + armorClass + " + Dex",
            "MA" => "AC " + armorClass + " + Dex (max 2)",
            _ => "AC " + armorClass,
        };
    }
}
