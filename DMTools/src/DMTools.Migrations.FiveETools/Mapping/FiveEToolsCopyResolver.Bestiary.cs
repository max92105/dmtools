using System.Globalization;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>The modification modes of a copy that only monsters have: senses, proficiencies, spells, size, attack numbers.</summary>
public sealed partial class FiveEToolsCopyResolver
{
    private static readonly string[] SizeOrder = ["F", "D", "T", "S", "M", "L", "H", "G", "C", "V"];

    private static readonly string[] AbilityKeys = ["str", "dex", "con", "int", "wis", "cha"];

    private static readonly string[] SpellListProps = ["constant", "will", "ritual"];

    private static readonly string[] SpellUseProps = ["recharge", "legendary", "charges", "rest", "restLong", "daily", "weekly", "monthly", "yearly"];

    /// <summary>The ability of each skill, in the order "addAllSkills" adds them.</summary>
    private static readonly Dictionary<string, string> SkillToAbility = new(StringComparer.Ordinal)
    {
        ["athletics"] = "str",
        ["acrobatics"] = "dex",
        ["sleight of hand"] = "dex",
        ["stealth"] = "dex",
        ["arcana"] = "int",
        ["history"] = "int",
        ["investigation"] = "int",
        ["nature"] = "int",
        ["religion"] = "int",
        ["animal handling"] = "wis",
        ["insight"] = "wis",
        ["medicine"] = "wis",
        ["perception"] = "wis",
        ["survival"] = "wis",
        ["deception"] = "cha",
        ["intimidation"] = "cha",
        ["performance"] = "cha",
        ["persuasion"] = "cha",
    };

    private void ApplyBestiaryMode(Modification modification, string? mode)
    {
        JObject copyTo = modification.Target;
        JObject info = modification.Info;
        switch (mode)
        {
            case "addSenses":
                AddSenses(modification, JsonPath.AsArray(info["senses"]));
                break;
            case "addSaves":
                AddProficiencies(copyTo, "save", (JObject)info["saves"]!, ability => ability);
                break;
            case "addAllSaves":
                AddProficiencies(copyTo, "save", new JObject(AbilityKeys.Select(ability => new JProperty(ability, info["saves"]))), ability => ability);
                break;
            case "addSkills":
                AddProficiencies(copyTo, "skill", (JObject)info["skills"]!, skill => SkillToAbility.GetValueOrDefault(skill, "int"));
                break;
            case "addAllSkills":
                AddProficiencies(copyTo, "skill", new JObject(SkillToAbility.Keys.Select(skill => new JProperty(skill, info["skills"]))), skill => SkillToAbility[skill]);
                break;
            case "addSpells":
                AddSpells(copyTo, info);
                break;
            case "replaceSpells":
                ReplaceSpells(copyTo, info, modification.Who);
                break;
            case "removeSpells":
                RemoveSpells(copyTo, info);
                break;
            case "maxSize":
                LimitSize(copyTo, (string?)info["max"]);
                break;
            case "scalarMultXp":
                break; // XP is not stored in DM Tools
            case "scalarAddHit":
                WalkStrings(modification, text => HitTag().Replace(text, match => "{@hit " + Number(FiveEToolsText.ParseInteger(match.Groups[1].Value) + (int)info["scalar"]!) + "}"));
                break;
            case "scalarAddDc":
                WalkStrings(modification, text => DcTag().Replace(text, match => "{@dc " + Number(FiveEToolsText.ParseInteger(match.Groups[1].Value) + (int)info["scalar"]!) + "}"));
                break;
            default:
                Warnings.Add($"{modification.Who}: unsupported mode \"{mode}\" on \"{modification.Property}\".");
                break;
        }
    }

    /// <summary>Each sense, or a longer range for a sense the monster has ("darkvision 120 ft."); a sense with no type is a warning.</summary>
    private void AddSenses(Modification modification, JArray added)
    {
        JObject copyTo = modification.Target;
        if (copyTo["senses"] is not JArray senses)
        {
            copyTo["senses"] = senses = [];
        }

        foreach (JToken sense in added)
        {
            string? type = (string?)sense["type"];
            if (string.IsNullOrEmpty(type))
            {
                Warnings.Add($"{modification.Who}: addSenses has a sense without a type.");
                continue;
            }

            int range = (int)sense["range"]!;
            var withRange = new Regex(Regex.Escape(type) + @" (\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            int index = senses.ToList().FindIndex(present => withRange.IsMatch((string?)present ?? ""));
            if (index < 0)
            {
                senses.Add($"{type} {Number(range)} ft.");
                continue;
            }

            Match present = withRange.Match((string?)senses[index] ?? "");
            if (FiveEToolsText.ParseInteger(present.Groups[1].Value) < range)
            {
                senses[index] = $"{type} {Number(range)} ft.";
            }
        }
    }

    /// <summary>Saving throw or skill bonuses for the proficiency (1, or 2 for expertise); a higher bonus already there is kept.</summary>
    private static void AddProficiencies(JObject copyTo, string property, JObject added, Func<string, string> abilityOf)
    {
        if (copyTo[property] is not JObject target)
        {
            copyTo[property] = target = [];
        }

        int proficiencyBonus = CrToPb(copyTo["cr"]);
        foreach (JProperty proficiency in added.Properties())
        {
            int total = ((int)proficiency.Value * proficiencyBonus) + AbilityMod(copyTo, abilityOf(proficiency.Name));
            bool higherPresent = target[proficiency.Name] != null
                && int.TryParse(((string?)target[proficiency.Name] ?? "").Replace("+", "", StringComparison.Ordinal), NumberStyles.Integer, CultureInfo.InvariantCulture, out int current)
                && current >= total;
            if (!higherPresent)
            {
                target[proficiency.Name] = FiveEToolsText.Signed(total);
            }
        }
    }

    /// <summary>Adds spells to the named spellcasting block (the first one when none is named).</summary>
    private static void AddSpells(JObject copyTo, JObject info)
    {
        JObject spellcasting = SpellcastingToChange(copyTo, (string?)info["name"]);
        if (info["spells"] is JObject levels)
        {
            AddSpellLevels(spellcasting, levels);
        }

        foreach (string property in SpellListProps.Where(property => info[property] is JArray))
        {
            if (spellcasting[property] is not JArray list)
            {
                spellcasting[property] = list = [];
            }

            foreach (JToken spell in (JArray)info[property]!)
            {
                list.Add(spell.DeepClone());
            }
        }

        foreach (string property in SpellUseProps.Where(property => info[property] is JObject))
        {
            if (spellcasting[property] is not JObject uses)
            {
                spellcasting[property] = uses = [];
            }

            foreach (JProperty count in ((JObject)info[property]!).Properties())
            {
                if (uses[count.Name] is not JArray list)
                {
                    uses[count.Name] = list = [];
                }

                foreach (JToken spell in (JArray)count.Value)
                {
                    list.Add(spell.DeepClone());
                }
            }
        }
    }

    private static JObject SpellcastingToChange(JObject copyTo, string? name)
    {
        if (copyTo["spellcasting"] is not JArray blocks || blocks.Count == 0)
        {
            throw new InvalidOperationException("no spellcasting to add spells to");
        }

        JObject? spellcasting = name != null ? blocks.OfType<JObject>().FirstOrDefault(block => (string?)block["name"] == name) : (JObject)blocks[0];
        return spellcasting ?? throw new InvalidOperationException("spellcasting \"" + name + "\" not found");
    }

    /// <summary>A new level is copied; on a level the block has, a list gets the new spells (sorted), anything else is replaced.</summary>
    private static void AddSpellLevels(JObject spellcasting, JObject levels)
    {
        if (spellcasting["spells"] is not JObject spells)
        {
            spellcasting["spells"] = spells = [];
        }

        foreach (JProperty level in levels.Properties())
        {
            if (spells[level.Name] is not JObject present)
            {
                spells[level.Name] = level.Value.DeepClone();
                continue;
            }

            foreach (JProperty part in ((JObject)level.Value).Properties())
            {
                present[part.Name] = present[part.Name] is JArray oldSpells && part.Value is JArray newSpells
                    ? new JArray(oldSpells.Concat(newSpells).OrderBy(spell => (string?)spell, StringComparer.OrdinalIgnoreCase))
                    : part.Value.DeepClone();
            }
        }
    }

    /// <summary>Replaces spells of the first spellcasting block, by level ("spells") and by uses per day ("daily").</summary>
    private void ReplaceSpells(JObject copyTo, JObject info, string who)
    {
        if (copyTo["spellcasting"] is not JArray blocks || blocks.Count == 0)
        {
            throw new InvalidOperationException("no spellcasting to replace spells in");
        }

        var spellcasting = (JObject)blocks[0];
        if (info["spells"] is JObject levels)
        {
            foreach (JProperty level in levels.Properties())
            {
                if (spellcasting["spells"]?[level.Name] is JObject levelSpells)
                {
                    foreach (JObject replacement in JsonPath.AsArray(level.Value).OfType<JObject>())
                    {
                        ReplaceSpell(levelSpells, "spells", replacement, who);
                    }
                }
            }
        }

        if (info["daily"] is JObject daily)
        {
            foreach (JProperty uses in daily.Properties())
            {
                foreach (JObject replacement in JsonPath.AsArray(uses.Value).OfType<JObject>())
                {
                    ReplaceSpell(spellcasting["daily"] as JObject, uses.Name, replacement, who);
                }
            }
        }
    }

    /// <summary>Replaces one spell of a list with others, the list then sorted; a spell not found is a warning.</summary>
    private void ReplaceSpell(JObject? container, string key, JObject replacement, string who)
    {
        if (container?[key] is not JArray list)
        {
            return;
        }

        string? replaced = (string?)replacement["replace"];
        int index = list.ToList().FindIndex(spell => (string?)spell == replaced);
        if (index < 0)
        {
            Warnings.Add($"{who}: spell \"{replaced}\" not found to replace.");
            return;
        }

        list.RemoveAt(index);
        foreach (JToken spell in JsonPath.AsArray(replacement["with"]).Reverse())
        {
            list.Insert(index, spell);
        }

        container[key] = new JArray(list.OrderBy(spell => (string?)spell, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>Removes spells from the first spellcasting block: by level, from the lists, and from the uses per period.</summary>
    private static void RemoveSpells(JObject copyTo, JObject info)
    {
        if (copyTo["spellcasting"] is not JArray blocks || blocks.Count == 0)
        {
            return;
        }

        var spellcasting = (JObject)blocks[0];
        if (info["spells"] is JObject levels)
        {
            foreach (JProperty level in levels.Properties())
            {
                if (spellcasting["spells"]?[level.Name]?["spells"] is JArray list)
                {
                    spellcasting["spells"]![level.Name]!["spells"] = Without(list, JsonPath.AsArray(level.Value));
                }
            }
        }

        foreach (string property in SpellListProps)
        {
            if (info[property] is JArray removed && spellcasting[property] is JArray list)
            {
                spellcasting[property] = Without(list, removed);
            }
        }

        foreach (string property in SpellUseProps)
        {
            if (info[property] is JObject removed && spellcasting[property] is JObject uses)
            {
                foreach (JProperty count in removed.Properties())
                {
                    if (uses[count.Name] is JArray list)
                    {
                        uses[count.Name] = Without(list, JsonPath.AsArray(count.Value));
                    }
                }
            }
        }
    }

    private static JArray Without(JArray list, JArray removed) =>
        new(list.Where(spell => !removed.Any(remove => JToken.DeepEquals(remove, spell))));

    /// <summary>Keeps the sizes up to the largest allowed, or that size when none is left.</summary>
    private static void LimitSize(JObject copyTo, string? largest)
    {
        int max = Array.IndexOf(SizeOrder, largest);
        List<string?> kept = [.. JsonPath.AsArray(copyTo["size"]).Select(size => (string?)size).Where(size => Array.IndexOf(SizeOrder, size) <= max)];
        if (kept.Count == 0)
        {
            kept.Add(largest);
        }

        copyTo["size"] = new JArray(kept);
    }

    private static void WalkStrings(Modification modification, Func<string, string> change)
    {
        JToken? existing = JsonPath.Get(modification.Target, modification.Path);
        if (existing != null)
        {
            JsonPath.Set(modification.Target, modification.Path, JsonPath.Walk(existing, change));
        }
    }

    [GeneratedRegex(@"\{@hit ([-+]?\d+)\}")]
    private static partial Regex HitTag();

    [GeneratedRegex(@"\{@dc (\d+)(?:\|[^}]+)?\}")]
    private static partial Regex DcTag();
}
