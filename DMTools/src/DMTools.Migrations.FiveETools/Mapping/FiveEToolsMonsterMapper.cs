using System.Globalization;
using System.Text.RegularExpressions;
using DMTools.Domain.Monsters;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>Converts a resolved 5e.tools monster (JSON) to DM Tools documents.</summary>
public static partial class FiveEToolsMonsterMapper
{
    private static readonly Dictionary<string, string> Sizes = new(StringComparer.Ordinal)
    {
        ["T"] = "Tiny",
        ["S"] = "Small",
        ["M"] = "Medium",
        ["L"] = "Large",
        ["H"] = "Huge",
        ["G"] = "Gargantuan",
    };

    /// <summary>The monster, its parts and its warnings, with new ids.</summary>
    /// <param name="monster">Resolved monster (no "_copy").</param>
    /// <param name="legendaryGroup">Matching entry of meta.json (lair actions / regional effects), or null.</param>
    public static MappedMonster Map(JObject monster, JObject? legendaryGroup)
    {
        ArgumentNullException.ThrowIfNull(monster);
        var result = new MappedMonster { Monster = MapHeader(monster) };

        // Extra information that has no field of its own: shown as traits, after the spellcasting ones.
        var notes = new List<NamedText>();
        AddChallengeNote(monster["cr"], notes);
        MapHitPoints(monster["hp"], result.Monster, notes);
        MapArmorClass(monster["ac"], result, notes);
        MapSpeeds(monster["speed"], result, notes);
        MapSenses(monster, result);
        MapAbilityScores(monster, result);
        MapSkills(monster["skill"], result);
        MapDamage(monster, result);
        result.Monster.ConditionImmunities = MapConditions(monster["conditionImmune"]);
        MapActions(monster, legendaryGroup, result);

        // Regional effects: their own text on the monster.
        if (legendaryGroup?["regionalEffects"] != null)
        {
            result.Monster.RegionalEffects = FiveEToolsText.Render(legendaryGroup["regionalEffects"]);
        }

        AddTraits(Traits(monster, notes), result);
        return result;
    }

    private static Monster MapHeader(JObject monster)
    {
        var mapped = new Monster
        {
            Id = Guid.NewGuid(),
            Name = (string?)monster["name"] ?? "",
            Source = (string?)monster["source"] ?? "",
            Size = MapSize(monster["size"]),
            Alignment = MapAlignment(monster["alignment"]),
            Languages = monster["languages"] is JArray languages
                ? string.Join(", ", languages.Select(language => FiveEToolsText.StripTags((string?)language)))
                : FiveEToolsText.StripTags((string?)monster["languages"]),
            ChallengeRating = (decimal)FiveEToolsCopyResolver.CrToNumber(monster["cr"]),
        };
        MapType(monster["type"], mapped);
        return mapped;
    }

    private static string MapSize(JToken? size)
    {
        string? code = size is JArray sizes ? (string?)sizes.FirstOrDefault() : (string?)size;
        return code != null && Sizes.TryGetValue(code, out string? full) ? full : "Medium";
    }

    /// <summary>"Humanoid", "Fiend or Celestial"; its tags ("Goblinoid", "Swarm, Beast") are the subtype.</summary>
    private static void MapType(JToken? type, Monster monster)
    {
        if (type == null)
        {
            monster.Type = "Humanoid";
            return;
        }

        if (type.Type == JTokenType.String)
        {
            monster.Type = FiveEToolsText.TitleCase((string?)type) ?? "";
            return;
        }

        var detailed = (JObject)type;
        monster.Type = detailed["type"] is JObject inner && inner["choose"] is JArray options
            ? FiveEToolsText.TitleCase(string.Join(" or ", options.Select(option => (string?)option)))
            : FiveEToolsText.TitleCase((string?)detailed["type"] ?? "Humanoid");

        List<string> tags = [.. FiveEToolsText.ArrayOf(detailed["tags"]).Select(TagText).OfType<string>().Where(tag => !string.IsNullOrWhiteSpace(tag)).Select(tag => FiveEToolsText.TitleCase(tag))];
        if (detailed["swarmSize"] != null)
        {
            tags.Insert(0, "Swarm");
        }

        if (tags.Count > 0)
        {
            monster.Subtype = string.Join(", ", tags);
        }
    }

    private static string? TagText(JToken tag) =>
        tag.Type == JTokenType.String ? (string?)tag : ((string?)tag["prefix"] + " " + (string?)tag["tag"]).Trim();

    /// <summary>"Challenge 10 (11 when encountered in its lair)."</summary>
    private static void AddChallengeNote(JToken? challenge, List<NamedText> notes)
    {
        if (challenge is not JObject rating)
        {
            return;
        }

        List<string> extra = [];
        if (rating["lair"] != null)
        {
            extra.Add($"{FiveEToolsText.ValueText(rating["lair"])} when encountered in its lair");
        }

        if (rating["coven"] != null)
        {
            extra.Add($"{FiveEToolsText.ValueText(rating["coven"])} when part of a coven");
        }

        if (extra.Count > 0)
        {
            notes.Add(new NamedText("Challenge", $"{FiveEToolsText.ValueText(rating["cr"])} ({string.Join("; ", extra)})."));
        }
    }

    /// <summary>The average and formula; a special text ("equal to half its creator's...") becomes a note.</summary>
    private static void MapHitPoints(JToken? hitPoints, Monster monster, List<NamedText> notes)
    {
        if (hitPoints is not JObject points)
        {
            return;
        }

        if (points["average"] != null)
        {
            monster.HitPoints = (int)points["average"]!;
            monster.HitDice = FiveEToolsText.AsInData((string?)points["formula"]);
        }
        else if (points["special"] != null)
        {
            string special = FiveEToolsText.StripTags((string?)points["special"]);
            Match lead = LeadingNumber().Match(special);
            if (lead.Success)
            {
                monster.HitPoints = int.Parse(lead.Groups[1].Value, CultureInfo.InvariantCulture);
            }

            notes.Add(new NamedText("Hit Points", FiveEToolsText.CapitalizeFirst(special)));
        }
    }

    private static IEnumerable<NamedText> Traits(JObject monster, List<NamedText> notes) =>
    [
        .. Entries(monster["trait"]).Select(trait => new NamedText(Name(trait), FiveEToolsText.Render(trait["entries"]))),
        .. Entries(monster["spellcasting"]).Where(spellcasting => ((string?)spellcasting["displayAs"] ?? "trait") == "trait")
            .Select(spellcasting => new NamedText(Name(spellcasting, "Spellcasting"), FiveEToolsText.RenderSpellcasting(spellcasting))),
        .. notes,
        .. Entries(monster["variant"]).Select(variant => new NamedText("Variant: " + Name(variant, "Variant"), FiveEToolsText.Render(variant["entries"]))),
    ];

    private static void AddTraits(IEnumerable<NamedText> traits, MappedMonster result) =>
        result.SpecialAbilities.AddRange(traits
            .Where(trait => !string.IsNullOrWhiteSpace(trait.Text) || !string.IsNullOrWhiteSpace(trait.Name))
            .Select((trait, index) => new MonsterTrait
            {
                Id = Guid.NewGuid(),
                MonsterId = result.Monster.Id,
                Name = trait.Name,
                Description = trait.Text,
                SortOrder = index,
            }));

    private static IEnumerable<JObject> Entries(JToken? token) => FiveEToolsText.ArrayOf(token).OfType<JObject>();

    private static string Name(JObject entry, string fallback = "")
    {
        string name = FiveEToolsText.StripTags((string?)entry["name"]).Trim();
        return name.Length > 0 ? name : fallback;
    }

    private static int ParseInvariant(string number) => int.Parse(number, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^\s*(\d+)")]
    private static partial Regex LeadingNumber();

    [GeneratedRegex(@"[+-]?\d+")]
    private static partial Regex SignedNumber();

    [GeneratedRegex(@"\d+")]
    private static partial Regex Number();

    /// <summary>A trait or note: its name and its text.</summary>
    private readonly record struct NamedText(string Name, string Text);
}
