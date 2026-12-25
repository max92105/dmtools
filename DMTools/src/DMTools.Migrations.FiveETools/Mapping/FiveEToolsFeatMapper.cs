using DMTools.Domain.Feats;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>Converts a 5e.tools feat (data/feats.json) to a DM Tools <see cref="Feat"/>.</summary>
public static class FiveEToolsFeatMapper
{
    private static readonly string[] AllAbilities = ["str", "dex", "con", "int", "wis", "cha"];

    /// <summary>The feat, with a new id. A feat with no prerequisite or no ability increase leaves it out (null):
    /// the shipped database was built that way, and a rebuild must give the same content.</summary>
    public static Feat Map(JObject feat)
    {
        ArgumentNullException.ThrowIfNull(feat);
        return new Feat
        {
            Id = Guid.NewGuid(),
            Name = (string?)feat["name"] ?? "",
            Source = (string?)feat["source"] ?? "",
            Prerequisite = MapPrerequisites(feat["prerequisite"] as JArray)!,
            AbilityIncrease = MapAbility(feat["ability"] as JArray)!,
            Description = FiveEToolsText.Render(feat["entries"]),
        };
    }

    /// <summary>Each object of the array is an alternative ("A or B"); the parts of one object all apply.</summary>
    private static string? MapPrerequisites(JArray? prerequisites)
    {
        List<string> alternatives = prerequisites?.OfType<JObject>().Select(MapPrerequisite).Where(text => text.Length > 0).ToList() ?? [];
        return alternatives.Count == 0 ? null : string.Join("; or ", alternatives);
    }

    private static string MapPrerequisite(JObject prerequisite)
    {
        IEnumerable<string?> parts =
        [
            prerequisite["race"] is JArray races ? RacesText(races) : null,
            prerequisite["ability"] is JArray abilities ? AbilityScoresText(abilities) : null,
            (bool?)prerequisite["spellcasting"] == true ? "The ability to cast at least one spell" : null,
            .. ProficienciesText(prerequisite["proficiency"] as JArray),
            prerequisite["level"] is JToken level ? LevelText(level) : null,
            prerequisite["other"] != null ? FiveEToolsText.StripTags((string?)prerequisite["other"]) : null,
        ];
        return string.Join(", ", parts.Where(part => !string.IsNullOrEmpty(part)));
    }

    /// <summary>"Elf or Half-Elf (Drow)".</summary>
    private static string RacesText(JArray races) =>
        FiveEToolsText.JoinConjunct([.. races.OfType<JObject>().Select(RaceText)], "or");

    private static string RaceText(JObject race)
    {
        string name = FiveEToolsText.TitleCase((string?)race["name"]) ?? "";
        return race["subrace"] != null ? $"{name} ({FiveEToolsText.ValueText(race["subrace"])})" : name;
    }

    /// <summary>"Strength 13 or higher or Dexterity 13 or higher".</summary>
    private static string AbilityScoresText(JArray abilities) =>
        FiveEToolsText.JoinConjunct(
            [.. abilities.OfType<JObject>().SelectMany(scores => scores.Properties())
                .Select(score => $"{FiveEToolsText.AbilityFull(score.Name)} {FiveEToolsText.ValueText(score.Value)} or higher")],
            "or");

    /// <summary>"Proficiency with medium armor", one per proficiency.</summary>
    private static IEnumerable<string> ProficienciesText(JArray? proficiencies) =>
        proficiencies?.OfType<JObject>().SelectMany(proficiency => proficiency.Properties())
            .Select(kind => $"Proficiency with {FiveEToolsText.ValueText(kind.Value)} {kind.Name}") ?? [];

    /// <summary>"4th level" or "4th level Fighter".</summary>
    private static string LevelText(JToken level)
    {
        bool detailed = level.Type == JTokenType.Object;
        int number = (detailed ? (int?)level["level"] : (int?)level) ?? 1;
        string? className = detailed ? (string?)level["class"]?["name"] : null;
        return $"{FiveEToolsText.Ordinal(number)} level" + (className != null ? " " + className : "");
    }

    /// <summary>"+1 Constitution", "+1 to Strength or Dexterity", "+1 to one ability score of your choice".</summary>
    private static string? MapAbility(JArray? ability)
    {
        List<string> parts = ability?.OfType<JObject>().SelectMany(AbilityParts).ToList() ?? [];
        return parts.Count == 0 ? null : string.Join("; ", parts);
    }

    private static IEnumerable<string> AbilityParts(JObject increase)
    {
        if (increase["choose"] is JObject choose)
        {
            yield return ChoiceText(choose);
        }

        foreach (JProperty fixedIncrease in increase.Properties().Where(property => property.Name != "choose"))
        {
            yield return $"+{FiveEToolsText.ValueText(fixedIncrease.Value)} {FiveEToolsText.AbilityFull(fixedIncrease.Name)}";
        }
    }

    private static string ChoiceText(JObject choose)
    {
        List<string?> from = [.. FiveEToolsText.ArrayOf(choose["from"]).Select(ability => (string?)ability)];
        int amount = (int?)choose["amount"] ?? 1;
        int count = (int?)choose["count"] ?? 1;
        string which = AllAbilities.All(from.Contains)
            ? (count > 1 ? $"{count} ability scores" : "one ability score") + " of your choice"
            : FiveEToolsText.JoinConjunct([.. from.Select(FiveEToolsText.AbilityFull)], "or");
        return $"+{amount} to {which}";
    }
}
