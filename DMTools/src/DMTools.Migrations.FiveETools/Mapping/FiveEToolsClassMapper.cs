using DMTools.Domain.Classes;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>
/// Converts a 5e.tools class (data/class/class-*.json) and its subclasses to DM Tools
/// <see cref="CharacterClass"/> / <see cref="Subclass"/>.
/// </summary>
public static class FiveEToolsClassMapper
{
    /// <summary>
    /// A text the class does not have is left out of the document (null): the shipped database was built that way,
    /// and a rebuild must give the same content.
    /// </summary>
    private static string Missing => null!;

    /// <summary>The class and its features, with a new id.</summary>
    /// <param name="fiveEToolsClass">The class, as data/class/class-*.json has it.</param>
    /// <param name="bookText">
    /// Keep the layout of the book in the text (headings, sidebars, quotes, *spell names*: see FiveEToolsText.RenderBook).
    /// False gives the plain text of the first import, which Migration_1794788000 compares against.
    /// </param>
    public static CharacterClass MapClass(JObject fiveEToolsClass, bool bookText = true)
    {
        ArgumentNullException.ThrowIfNull(fiveEToolsClass);
        JObject start = fiveEToolsClass["startingProficiencies"] as JObject ?? [];
        return new CharacterClass
        {
            Id = Guid.NewGuid(),
            Name = (string?)fiveEToolsClass["name"] ?? "",
            Source = (string?)fiveEToolsClass["source"] ?? "",
            HitDie = (int?)fiveEToolsClass["hd"]?["faces"] ?? 0,
            SubclassTitle = FiveEToolsText.StripTags((string?)fiveEToolsClass["subclassTitle"]),
            SavingThrows = string.Join(", ", FiveEToolsText.ArrayOf(fiveEToolsClass["proficiency"]).Select(ability => FiveEToolsText.AbilityFull((string?)ability))),
            ArmorProficiencies = JoinStrings(start["armor"]),
            WeaponProficiencies = JoinStrings(start["weapons"]),
            ToolProficiencies = JoinStrings(start["tools"]),
            Skills = MapSkills(start["skills"] as JArray),
            StartingEquipment = MapEquipment(fiveEToolsClass["startingEquipment"] as JObject),
            Multiclassing = MapMulticlassing(fiveEToolsClass["multiclassing"] as JObject),
            SpellcastingAbility = SpellcastingAbility(fiveEToolsClass),
            CasterProgression = MapProgression((string?)fiveEToolsClass["casterProgression"]),
            Description = bookText ? FiveEToolsText.RenderBook(fiveEToolsClass["fluff"], 2) : FiveEToolsText.Render(fiveEToolsClass["fluff"]),
            Columns = MapColumns(fiveEToolsClass["classTableGroups"] as JArray),
            Features = ClassFeatures(fiveEToolsClass, Renderer(bookText)),
        };
    }

    /// <summary>The subclass and its features (see <see cref="SubclassFeatureReader"/>), with a new id.</summary>
    /// <param name="fiveEToolsSubclass">The subclass, as data/class/class-*.json has it.</param>
    /// <param name="characterClass">Its class, mapped: its features give the levels that gain a subclass feature.</param>
    /// <param name="bookText">See <see cref="MapClass"/>.</param>
    public static Subclass MapSubclass(JObject fiveEToolsSubclass, CharacterClass characterClass, bool bookText = true)
    {
        ArgumentNullException.ThrowIfNull(fiveEToolsSubclass);
        ArgumentNullException.ThrowIfNull(characterClass);
        var subclass = new Subclass
        {
            Id = Guid.NewGuid(),
            ClassId = characterClass.Id,
            Name = FiveEToolsText.StripTags((string?)fiveEToolsSubclass["name"]),
            ShortName = FiveEToolsText.StripTags((string?)fiveEToolsSubclass["shortName"]),
            Source = (string?)fiveEToolsSubclass["source"] ?? "",
            SpellcastingAbility = SpellcastingAbility(fiveEToolsSubclass),
            CasterProgression = MapProgression((string?)fiveEToolsSubclass["casterProgression"]),
            Columns = MapColumns(fiveEToolsSubclass["subclassTableGroups"] as JArray),
        };

        var reader = new SubclassFeatureReader(
            Renderer(bookText),
            string.IsNullOrEmpty(subclass.ShortName) ? subclass.Name : subclass.ShortName,
            [.. characterClass.Features.Where(feature => feature.GainsSubclassFeature).Select(feature => feature.Level).Distinct().Order()]);
        reader.Read(FiveEToolsText.ArrayOf(fiveEToolsSubclass["subclassFeatures"]));
        subclass.Description = string.Join("\n", reader.Description);
        subclass.Features = reader.Features;
        return subclass;
    }

    private static Func<JToken?, string> Renderer(bool bookText) =>
        bookText ? token => FiveEToolsText.RenderBook(token, 0) : FiveEToolsText.Render;

    /// <summary>The features of each level: the class's "classFeatures" holds one array per level, from level 1.</summary>
    private static List<ClassFeature> ClassFeatures(JObject fiveEToolsClass, Func<JToken?, string> render) =>
        [.. FiveEToolsText.ArrayOf(fiveEToolsClass["classFeatures"]).SelectMany((features, index) =>
            FiveEToolsText.ArrayOf(features).OfType<JObject>().Select(feature => new ClassFeature
            {
                Level = index + 1,
                Name = FiveEToolsText.StripTags((string?)feature["name"]),
                Description = render(feature["entries"]),
                GainsSubclassFeature = (bool?)feature["gainSubclassFeature"] == true,
            }))];

    private static string SpellcastingAbility(JObject classOrSubclass) =>
        classOrSubclass["spellcastingAbility"] != null ? FiveEToolsText.AbilityFull((string?)classOrSubclass["spellcastingAbility"]) : Missing;

    private static List<ClassTableColumn> MapColumns(JArray? groups) =>
        [.. (groups ?? []).OfType<JObject>().SelectMany(GroupColumns)];

    /// <summary>The columns of one group of the class table, a value for each of the 20 levels.</summary>
    private static IEnumerable<ClassTableColumn> GroupColumns(JObject group)
    {
        string title = FiveEToolsText.StripTags((string?)group["title"]);
        bool slots = title.Contains("spell slot", StringComparison.OrdinalIgnoreCase);
        JArray rows = FiveEToolsText.ArrayOf(group["rows"]);
        return FiveEToolsText.ArrayOf(group["colLabels"]).Select((label, column) => new ClassTableColumn
        {
            Name = FiveEToolsText.StripTags((string?)label),
            Group = slots ? ClassTableColumn.SpellSlotsGroup : (title.Length > 0 ? title : Missing),
            Values = [.. Enumerable.Range(0, ClassTableColumn.Levels).Select(level => ColumnValue(rows, level, column, slots))],
        });
    }

    private static string ColumnValue(JArray rows, int level, int column, bool slots)
    {
        JToken? cell = level < rows.Count && rows[level] is JArray row && column < row.Count ? row[column] : null;
        string text = CellText(cell);
        return slots && text is "0" or "" ? "—" : text;
    }

    /// <summary>"2", "+2" (bonus), "+10 ft." (speed), "1d6" (dice), "Unlimited"...</summary>
    private static string CellText(JToken? cell)
    {
        if (cell == null || cell.Type == JTokenType.Null)
        {
            return "";
        }

        if (cell.Type == JTokenType.String)
        {
            return FiveEToolsText.StripTags((string?)cell);
        }

        if (cell is not JObject special)
        {
            return FiveEToolsText.ValueText(cell);
        }

        return (string?)special["type"] switch
        {
            "bonus" => "+" + FiveEToolsText.ValueText(special["value"]),
            "bonusSpeed" => (int?)special["value"] == 0 ? "—" : "+" + FiveEToolsText.ValueText(special["value"]) + " ft.",
            "dice" => string.Join(" + ", FiveEToolsText.ArrayOf(special["toRoll"]).Select(dice => $"{(int?)dice["number"] ?? 1}d{(int?)dice["faces"] ?? 6}")),
            _ => FiveEToolsText.RenderInline(special),
        };
    }

    private static string JoinStrings(JToken? list) =>
        list is JArray { Count: > 0 } items
            ? string.Join(", ", items.Select(item => item.Type == JTokenType.String ? FiveEToolsText.StripTags((string?)item) : FiveEToolsText.RenderInline(item)))
            : Missing;

    /// <summary>"Choose 2 from Acrobatics, Athletics, and Stealth", "Choose any 3", "Perception".</summary>
    private static string MapSkills(JArray? skills) =>
        skills is { Count: > 0 } ? string.Join("; ", skills.Select(SkillText).OfType<string>()) : Missing;

    private static string? SkillText(JToken skill)
    {
        if (skill is JObject choice && choice["choose"] is JObject choose)
        {
            List<string> from = [.. FiveEToolsText.ArrayOf(choose["from"]).Select(name => FiveEToolsText.TitleCase((string?)name) ?? "")];
            return $"Choose {(int?)choose["count"] ?? 1} from {FiveEToolsText.JoinConjunct(from, "and")}";
        }

        if (skill is JObject any && any["any"] != null)
        {
            return $"Choose any {FiveEToolsText.ValueText(any["any"])}";
        }

        return skill.Type == JTokenType.String ? FiveEToolsText.TitleCase((string?)skill) : null;
    }

    private static string MapEquipment(JObject? equipment)
    {
        if (equipment == null)
        {
            return Missing;
        }

        IEnumerable<string?> lines =
        [
            (bool?)equipment["additionalFromBackground"] == true
                ? "You start with the following equipment, in addition to the equipment granted by your background:"
                : null,
            .. FiveEToolsText.ArrayOf(equipment["default"]).Select(line => "• " + FiveEToolsText.StripTags((string?)line)),
            equipment["goldAlternative"] != null
                ? "Alternatively, you may start with " + FiveEToolsText.StripTags((string?)equipment["goldAlternative"]) + " gp to buy your own equipment."
                : null,
        ];
        return string.Join("\n", lines.OfType<string>());
    }

    private static string MapMulticlassing(JObject? multiclassing)
    {
        if (multiclassing == null || !multiclassing.HasValues)
        {
            return Missing;
        }

        IEnumerable<string?> lines =
        [
            multiclassing["requirements"] is JObject requirements ? RequirementsText(requirements) : null,
            multiclassing["proficienciesGained"] is JObject gained ? ProficienciesGainedText(gained) : null,
            FiveEToolsText.Render(multiclassing["entries"]),
        ];
        return string.Join("\n", lines.Where(line => !string.IsNullOrEmpty(line)));
    }

    /// <summary>"Requirements: Strength 13, Charisma 13", or "Requirements: Strength 13 or Dexterity 13".</summary>
    private static string RequirementsText(JObject requirements) =>
        "Requirements: " + (requirements["or"] is JArray alternatives
            ? string.Join(" or ", alternatives.OfType<JObject>().SelectMany(Scores))
            : string.Join(", ", Scores(requirements)));

    /// <summary>"Proficiencies gained: armor: light armor; skills: Choose 1 from ..."; null when none.</summary>
    private static string? ProficienciesGainedText(JObject gained)
    {
        List<string> parts = [.. gained.Properties()
            .Select(kind => (kind.Name, Value: kind.Name == "skills" ? MapSkills(kind.Value as JArray) : JoinStrings(kind.Value)))
            .Where(kind => !string.IsNullOrEmpty(kind.Value))
            .Select(kind => $"{kind.Name}: {kind.Value}")];
        return parts.Count > 0 ? "Proficiencies gained: " + string.Join("; ", parts) : null;
    }

    private static IEnumerable<string> Scores(JObject scores) =>
        scores.Properties().Where(score => score.Name != "or").Select(score => $"{FiveEToolsText.AbilityFull(score.Name)} {FiveEToolsText.ValueText(score.Value)}");

    private static string MapProgression(string? progression) => (progression ?? "").ToLowerInvariant() switch
    {
        "" => Missing,
        "full" => "Full",
        "pact" => "Pact",
        _ => progression!,
    };
}
