using System.Text.RegularExpressions;
using DMTools.Domain.Monsters;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>Armor class, speeds, senses, ability scores and skills of a monster.</summary>
public static partial class FiveEToolsMonsterMapper
{
    private static readonly string[] SpeedOrder = ["walk", "burrow", "climb", "fly", "swim"];

    private static readonly (string Key, Ability Ability)[] AbilityKeys =
    [
        ("str", Abilities.Strength),
        ("dex", Abilities.Dexterity),
        ("con", Abilities.Constitution),
        ("int", Abilities.Intelligence),
        ("wis", Abilities.Wisdom),
        ("cha", Abilities.Charisma),
    ];

    private static readonly Dictionary<string, Guid> SkillIds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["acrobatics"] = Skills.Acrobatics.Id,
        ["animal handling"] = Skills.AnimalHandling.Id,
        ["arcana"] = Skills.Arcana.Id,
        ["athletics"] = Skills.Athletics.Id,
        ["deception"] = Skills.Deception.Id,
        ["history"] = Skills.History.Id,
        ["insight"] = Skills.Insight.Id,
        ["intimidation"] = Skills.Intimidation.Id,
        ["investigation"] = Skills.Investigation.Id,
        ["medicine"] = Skills.Medicine.Id,
        ["nature"] = Skills.Nature.Id,
        ["perception"] = Skills.Perception.Id,
        ["performance"] = Skills.Performance.Id,
        ["persuasion"] = Skills.Persuasion.Id,
        ["religion"] = Skills.Religion.Id,
        ["sleight of hand"] = Skills.SleightOfHand.Id,
        ["stealth"] = Skills.Stealth.Id,
        ["survival"] = Skills.Survival.Id,
    };

    /// <summary>Each armor class, the first one the monster's; a special armor class becomes a note.</summary>
    private static void MapArmorClass(JToken? armorClass, MappedMonster result, List<NamedText> notes)
    {
        foreach (JToken entry in FiveEToolsText.ArrayOf(armorClass))
        {
            string defaultLabel = result.ArmorClassEntries.Count == 0 ? "Default" : "Alternate";
            if (entry.Type == JTokenType.Integer)
            {
                AddArmorClass(result, (int)entry, defaultLabel);
            }
            else if (entry is JObject withValue && withValue["ac"] != null)
            {
                AddArmorClass(result, (int)withValue["ac"]!, ArmorClassLabel(withValue) ?? defaultLabel);
            }
            else if (entry is JObject special && special["special"] != null)
            {
                notes.Add(new NamedText("Armor Class", FiveEToolsText.CapitalizeFirst(FiveEToolsText.StripTags((string?)special["special"]))));
            }
        }
    }

    /// <summary>"Natural armor", "Leather armor, shield", "With mage armor"; null when the entry says nothing.</summary>
    private static string? ArmorClassLabel(JObject entry)
    {
        List<string> parts = [];
        if (entry["from"] is JArray from)
        {
            parts.Add(string.Join(", ", from.Select(source => FiveEToolsText.StripTags((string?)source))));
        }

        if (entry["condition"] != null)
        {
            parts.Add(FiveEToolsText.StripTags((string?)entry["condition"]));
        }

        return parts.Count > 0 ? FiveEToolsText.CapitalizeFirst(string.Join(" ", parts)) : null;
    }

    private static void AddArmorClass(MappedMonster result, int value, string label)
    {
        int order = result.ArmorClassEntries.Count;
        if (order == 0)
        {
            result.Monster.ArmorClass = value;
        }

        result.ArmorClassEntries.Add(new ArmorClassEntry { Id = Guid.NewGuid(), MonsterId = result.Monster.Id, Label = label, Value = value, SortOrder = order });
    }

    /// <summary>Each speed (a fly speed that hovers adds "Hover"); a speed with a condition or alternatives also becomes a note.</summary>
    private static void MapSpeeds(JToken? speedToken, MappedMonster result, List<NamedText> notes)
    {
        if (speedToken is not JObject speed)
        {
            return;
        }

        bool hasNuance = speed["alternate"] != null || speed["choose"] != null;
        bool canHover = (bool?)speed["canHover"] == true;
        int? walk = SpeedValue(speed["walk"], null).Value;
        List<string> textParts = [];
        foreach (string key in SpeedOrder.Where(key => speed[key] != null))
        {
            (int? value, string? condition) = SpeedValue(speed[key], walk);
            if (value == null)
            {
                continue;
            }

            hasNuance |= condition != null;
            bool hovers = key == "fly" && canHover;
            AddSpeed(result, FiveEToolsText.TitleCase(key), value.Value);
            if (hovers)
            {
                AddSpeed(result, "Hover", value.Value);
            }

            textParts.Add(SpeedText(key, value.Value, condition) + (hovers ? " (hover)" : ""));
        }

        if (speed["alternate"] is JObject alternate)
        {
            textParts.AddRange(AlternateSpeedTexts(alternate, walk));
        }

        if (speed["choose"] is JObject choose)
        {
            textParts.Add(ChosenSpeedText(choose));
        }

        if (hasNuance)
        {
            notes.Add(new NamedText("Speed", string.Join(", ", textParts)));
        }
    }

    private static IEnumerable<string> AlternateSpeedTexts(JObject alternate, int? walk) =>
        from kind in alternate.Properties()
        from token in kind.Value as JArray ?? (IEnumerable<JToken>)[kind.Value]
        let speed = SpeedValue(token, walk)
        where speed.Value.HasValue
        select SpeedText(kind.Name, speed.Value.GetValueOrDefault(), speed.Condition);

    /// <summary>"climb or swim 30 ft. (one of them)".</summary>
    private static string ChosenSpeedText(JObject choose)
    {
        string kinds = string.Join(" or ", FiveEToolsText.ArrayOf(choose["from"]).Select(kind => (string?)kind));
        return FiveEToolsText.StripTags($"{kinds} {FiveEToolsText.ValueText(choose["amount"])} ft. {FiveEToolsText.ValueText(choose["note"])}").Trim();
    }

    /// <summary>"30 ft.", "fly 60 ft. (hover)", "swim 40 ft. in water".</summary>
    private static string SpeedText(string kind, int value, string? condition) =>
        (kind == "walk" ? "" : kind + " ") + value + " ft." + (condition != null ? " " + condition : "");

    private static void AddSpeed(MappedMonster result, string speedType, int value) =>
        result.Speeds.Add(new MonsterSpeed { Id = Guid.NewGuid(), MonsterId = result.Monster.Id, SpeedType = speedType, Value = value, SortOrder = result.Speeds.Count });

    /// <summary>A number, true for the walking speed, or {"number": 30, "condition": "..."}.</summary>
    private static (int? Value, string? Condition) SpeedValue(JToken? token, int? walk) => token switch
    {
        null => (null, null),
        { Type: JTokenType.Integer } => ((int)token, null),
        { Type: JTokenType.Boolean } => ((bool)token ? walk : null, null),
        JObject withNumber when withNumber["number"] != null => (
            (int)withNumber["number"]!,
            withNumber["condition"] != null ? FiveEToolsText.StripTags((string?)withNumber["condition"]) : null),
        _ => (null, null),
    };

    /// <summary>The senses with a range, then the passive Perception; a sense of another kind is a warning.</summary>
    private static void MapSenses(JObject monster, MappedMonster result)
    {
        IEnumerable<string?> senses = monster["senses"] switch
        {
            JArray list => list.Select(sense => (string?)sense),
            null => [],
            JToken one => [(string?)one],
        };
        foreach (string sense in senses.Select(sense => FiveEToolsText.StripTags(sense)))
        {
            Match ranged = RangedSense().Match(sense);
            if (ranged.Success)
            {
                AddSense(result, FiveEToolsText.TitleCase(ranged.Groups[1].Value), FiveEToolsText.ParseInteger(ranged.Groups[2].Value));
            }
            else
            {
                result.Warnings.Add("Sense not mapped: " + sense);
            }
        }

        Match passive = Number().Match((string?)monster["passive"] ?? "");
        if (passive.Success)
        {
            AddSense(result, "Passive Perception", FiveEToolsText.ParseInteger(passive.Value));
        }
    }

    private static void AddSense(MappedMonster result, string senseType, int value) =>
        result.Senses.Add(new MonsterSense { Id = Guid.NewGuid(), MonsterId = result.Monster.Id, SenseType = senseType, Value = value, SortOrder = result.Senses.Count });

    /// <summary>The six scores (10 when the data has none) and their saving throw bonuses.</summary>
    private static void MapAbilityScores(JObject monster, MappedMonster result)
    {
        JObject? saves = monster["save"] as JObject;
        result.Characteristics.AddRange(AbilityKeys.Select(ability =>
        {
            JToken? score = monster[ability.Key];
            Match save = SignedNumber().Match((string?)saves?[ability.Key] ?? "");
            return new AbilityScore
            {
                Id = Guid.NewGuid(),
                MonsterId = result.Monster.Id,
                AbilityId = ability.Ability.Id,
                Score = score != null && score.Type == JTokenType.Integer ? (int)score : 10,
                SavingThrowBonus = save.Success ? FiveEToolsText.ParseInteger(save.Value) : 0,
            };
        }));
    }

    /// <summary>The skills of the list ("other" and "special" are not skills), each with its bonus.</summary>
    private static void MapSkills(JToken? skillToken, MappedMonster result)
    {
        if (skillToken is not JObject skills)
        {
            return;
        }

        foreach (JProperty skill in skills.Properties())
        {
            if (!SkillIds.TryGetValue(skill.Name, out Guid skillId))
            {
                continue;
            }

            Match bonus = SignedNumber().Match((string?)skill.Value ?? "");
            if (bonus.Success)
            {
                result.Skills.Add(new MonsterSkill { Id = Guid.NewGuid(), MonsterId = result.Monster.Id, SkillId = skillId, Bonus = FiveEToolsText.ParseInteger(bonus.Value) });
            }
        }
    }

    [GeneratedRegex(@"^(blindsight|darkvision|tremorsense|truesight)\s*(\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RangedSense();
}
