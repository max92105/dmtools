using System.Text.RegularExpressions;
using DMTools.Domain.Monsters;
using DMTools.Domain.Rules;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>Damage vulnerabilities, resistances and immunities, and condition immunities, of a monster.</summary>
public static partial class FiveEToolsMonsterMapper
{
    private static readonly (string Property, string ModifierType)[] DamageModifierKinds =
    [
        ("vulnerable", "Vulnerability"),
        ("resist", "Resistance"),
        ("immune", "Immunity"),
    ];

    private static readonly HashSet<string> LowerWords = new(StringComparer.Ordinal)
    {
        "from", "that", "aren't", "and", "or", "with", "by", "in", "not", "made", "of", "while", "the",
    };

    /// <summary>A damage modifier per damage type; resistances and vulnerabilities roll the default dice for the challenge rating.</summary>
    private static void MapDamage(JObject monster, MappedMonster result)
    {
        Dice dice = DamageModifierDice.DefaultFor(result.Monster.ChallengeRating);
        foreach ((string property, string modifierType) in DamageModifierKinds)
        {
            if (monster[property] is not JArray list)
            {
                continue;
            }

            var damageTypes = new List<string>();
            CollectDamage(list, property, damageTypes);
            bool immune = modifierType == "Immunity";
            foreach (string damageType in damageTypes.Distinct())
            {
                string? canonical = CanonicalDamageType(damageType);
                if (canonical == null)
                {
                    result.Warnings.Add("Damage type not in the list: " + damageType);
                }

                result.DamageModifiers.Add(new DamageModifier
                {
                    Id = Guid.NewGuid(),
                    MonsterId = result.Monster.Id,
                    DamageType = canonical ?? damageType,
                    ModifierType = modifierType,
                    DiceCount = immune ? 0 : dice.Count,
                    DiceSize = immune ? 0 : dice.Size,
                    SortOrder = result.DamageModifiers.Count,
                });
            }
        }
    }

    /// <summary>
    /// Turns a resist / immune / vulnerable list into damage type names. Qualified entries become their own
    /// damage type, named like the existing one: "Bludgeoning, Piercing, and Slashing from Nonmagical Attacks
    /// that aren't Silvered", "Bludgeoning, Piercing, and Slashing while in Dim Light or Darkness"...
    /// </summary>
    private static void CollectDamage(JArray list, string property, List<string> damageTypes)
    {
        foreach (JToken item in list)
        {
            if (item.Type == JTokenType.String)
            {
                damageTypes.Add(DamageTypeName((string?)item));
            }
            else if (item is JObject special && special["special"] != null)
            {
                damageTypes.Add(FiveEToolsText.CapitalizeFirst(StyleDamageText(FiveEToolsText.StripTags((string?)special["special"]))));
            }
            else if (item is JObject qualified)
            {
                CollectQualifiedDamage(qualified, property, damageTypes);
            }
        }
    }

    /// <summary>A group of damage types with a note ("from nonmagical attacks") or a pre-note ("one of the following").</summary>
    private static void CollectQualifiedDamage(JObject qualified, string property, List<string> damageTypes)
    {
        JArray inner = FiveEToolsText.ArrayOf(qualified[property]);
        string note = FiveEToolsText.StripTags((string?)qualified["note"]).Trim().ToLowerInvariant();
        string preNote = FiveEToolsText.StripTags((string?)qualified["preNote"]).Trim().ToLowerInvariant();

        // Item-granted ("While wearing the Ring of Winter:", "(granted by the blast scepter...)", "(from stoneskin)"):
        // the NPC has the item, so these are plain entries.
        note = Parenthesized().Replace(note, "").Trim();
        if (preNote.StartsWith("while wearing", StringComparison.Ordinal))
        {
            preNote = "";
        }

        if (preNote == "nonmagical")
        {
            preNote = "";
            note = "from nonmagical attacks";
        }

        if (note == "from")
        {
            note = "from nonmagical attacks"; // truncated in the data
        }

        List<string> names = [.. inner.Where(name => name.Type == JTokenType.String).Select(name => DamageTypeName((string?)name))];
        if (preNote.StartsWith("one of the following", StringComparison.Ordinal))
        {
            damageTypes.Add("One of: " + FiveEToolsText.JoinConjunct(names, "or"));
        }
        else if (note.Length == 0 && preNote.Length == 0)
        {
            CollectDamage(inner, property, damageTypes); // plain grouping
        }
        else
        {
            damageTypes.Add(FiveEToolsText.JoinConjunct(names) + " " + StyleDamageText(EquivalentWording(note)));
            CollectDamage([.. inner.OfType<JObject>()], property, damageTypes); // nested qualified entries
        }
    }

    /// <summary>Equivalent wordings of a note become one name.</summary>
    private static string EquivalentWording(string note)
    {
        string wording = note
            .Replace("damage from", "from", StringComparison.Ordinal)
            .Replace("from nonmagical weapons", "from nonmagical attacks", StringComparison.Ordinal)
            .Replace("not made with silvered weapons", "that aren't silvered", StringComparison.Ordinal)
            .Replace("not made with adamantine weapons", "that aren't adamantine", StringComparison.Ordinal);
        return wording.StartsWith("that ", StringComparison.Ordinal) || wording.StartsWith("not made with", StringComparison.Ordinal)
            ? "from nonmagical attacks " + wording
            : wording;
    }

    private static string DamageTypeName(string? text) => CanonicalDamageType(text) ?? FiveEToolsText.TitleCase(text) ?? "";

    /// <summary>"from nonmagical attacks that aren't silvered" → "from Nonmagical Attacks that aren't Silvered".</summary>
    private static string StyleDamageText(string text) =>
        string.Join(" ", text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(word => LowerWords.Contains(word.ToLowerInvariant()) ? word.ToLowerInvariant() : FiveEToolsText.CapitalizeFirst(word)));

    private static string? CanonicalDamageType(string? text) =>
        DamageTypes.All.FirstOrDefault(known => string.Equals(known, (text ?? "").Trim(), StringComparison.OrdinalIgnoreCase));

    private static string MapConditions(JToken? token) =>
        token is JArray list ? string.Join(", ", ConditionNames(list).Distinct()) : "";

    /// <summary>The condition names of the list, and of the lists it holds.</summary>
    private static IEnumerable<string> ConditionNames(JArray list)
    {
        foreach (JToken item in list)
        {
            if (item.Type == JTokenType.String)
            {
                yield return FiveEToolsText.TitleCase(FiveEToolsText.StripTags((string?)item));
            }
            else if (item is JObject group && group["conditionImmune"] is JArray inner)
            {
                foreach (string name in ConditionNames(inner))
                {
                    yield return name;
                }
            }
        }
    }

    [GeneratedRegex(@"\([^)]*\)")]
    private static partial Regex Parenthesized();
}
