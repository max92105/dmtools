using System.Globalization;
using System.Text.RegularExpressions;

namespace DMTools.Core.Monsters;

/// <summary>What "Generate" writes as an action's description, from its fields: 1.x's wording.</summary>
/// <param name="Name">"Bite", "Multiattack", "Fire Breath"...</param>
/// <param name="Range">"Melee (5 ft.)", "Ranged (80/320 ft.)", "Melee or Ranged (5 ft. or 20/60 ft.)"; empty for none.</param>
/// <param name="DamageType">"slashing".</param>
/// <param name="DamageDice">"2d6"; empty for none.</param>
/// <param name="DamageBonus">Added to the dice.</param>
/// <param name="AttackBonus">The action's attack bonus (its "+n to hit"; its save DC is 8 + it).</param>
/// <param name="Monster">The monster's name; empty for "the creature".</param>
public sealed record ActionFacts(string Name, string Range, string DamageType, string DamageDice, int DamageBonus, int AttackBonus, string Monster);

/// <summary>
/// Writes an action's description from its fields, as DM Tools 1.x's "Generate" does: Multiattack, Frightful Presence, a
/// breath weapon, a weapon attack, or a placeholder. Unlike 1.x, the text does not start with the action's name (the
/// stat block prints the name before it), "The Tarrasque" is not written "The The Tarrasque", and an action without dice
/// is worked out as 1d6 (1.x wrote "0 (1d6)").
/// </summary>
public static partial class ActionDescription
{
    private const string DefaultDice = "1d6";
    private const string TheCreature = "the creature";

    public static string Generate(ActionFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        string name = facts.Name.Trim().ToLowerInvariant();
        string monster = facts.Monster.Trim().Length > 0 ? facts.Monster.Trim() : TheCreature;
        int saveDc = 8 + facts.AttackBonus;
        if (name == "multiattack")
        {
            return $"{Subject(monster)} makes two attacks.";
        }

        if (name.Contains("frightful presence", StringComparison.Ordinal))
        {
            return $"Each creature of {monster}'s choice that is within 120 feet of {monster} and aware of it must succeed on a DC {saveDc} "
                + "Wisdom saving throw or become frightened for 1 minute. A creature can repeat the saving throw at the end of each of "
                + "its turns, ending the effect on itself on a success. If a creature's saving throw is successful or the effect ends "
                + $"for it, the creature is immune to {monster}'s Frightful Presence for the next 24 hours.";
        }

        (string average, string dice) = Damage(facts.DamageDice, facts.DamageBonus);
        string damage = facts.DamageType.Trim().Length == 0 ? "damage" : facts.DamageType.Trim().ToLowerInvariant() + " damage";
        if (name.Contains("breath", StringComparison.Ordinal))
        {
            string save = name.Contains("poison", StringComparison.Ordinal) || name.Contains("acid", StringComparison.Ordinal) ? "Constitution" : "Dexterity";
            return $"{Capitalized(monster)} exhales in a 30-foot cone. Each creature in that area must make a DC {saveDc} {save} saving throw, "
                + $"taking {average} ({dice}) {damage} on a failed save, or half as much damage on a successful one.";
        }

        string range = facts.Range.Trim();
        if (range.Length == 0)
        {
            return "[Description]";
        }

        bool isBoth = range.StartsWith("Melee or", StringComparison.OrdinalIgnoreCase);
        bool isRanged = range.StartsWith("Ranged", StringComparison.OrdinalIgnoreCase);
        string attack = isBoth ? "Melee or Ranged Weapon Attack" : isRanged ? "Ranged Weapon Attack" : "Melee Weapon Attack";
        return $"{attack}: {PartLibrary.WithSign(facts.AttackBonus)} to hit, {ReachOrRange(range, isRanged, isBoth)}, one target. Hit: {average} ({dice}) {damage}.";
    }

    /// <summary>"reach 5 ft.", "range 80/320 ft.", "reach 5 ft. or range 20/60 ft." from the range's parentheses.</summary>
    private static string ReachOrRange(string range, bool isRanged, bool isBoth)
    {
        Match inside = Parentheses().Match(range);
        if (!inside.Success)
        {
            return "reach 5 ft.";
        }

        string distances = inside.Groups[1].Value;
        if (isBoth)
        {
            string[] parts = distances.Split(" or ");
            return parts.Length == 2 ? $"reach {parts[0].Trim()} or range {parts[1].Trim()}" : "reach/range " + distances;
        }

        return (isRanged ? "range " : "reach ") + distances;
    }

    /// <summary>The average damage (rounded down) and the dice as written: "7", "1d8 + 3".</summary>
    private static (string Average, string Dice) Damage(string damageDice, int damageBonus)
    {
        string dice = damageDice.Trim().Length > 0 ? damageDice.Trim() : DefaultDice;
        string written = damageBonus == 0 ? dice : damageBonus > 0 ? $"{dice} + {damageBonus}" : $"{dice} - {-damageBonus}";
        Match parsed = DiceCount().Match(dice);
        if (!parsed.Success)
        {
            return (damageBonus.ToString(CultureInfo.InvariantCulture), written);
        }

        int count = int.Parse(parsed.Groups[1].Value, CultureInfo.InvariantCulture);
        int faces = int.Parse(parsed.Groups[2].Value, CultureInfo.InvariantCulture);
        int average = (count * (faces + 1) / 2) + damageBonus;
        return (average.ToString(CultureInfo.InvariantCulture), written);
    }

    /// <summary>"The Goblin", but "The Tarrasque" as it is.</summary>
    private static string Subject(string monster) =>
        monster.StartsWith("the ", StringComparison.OrdinalIgnoreCase) ? Capitalized(monster) : "The " + monster;

    private static string Capitalized(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    [GeneratedRegex(@"\(([^)]+)\)")]
    private static partial Regex Parentheses();

    [GeneratedRegex(@"^(\d{1,4})d(\d{1,4})$", RegexOptions.IgnoreCase)]
    private static partial Regex DiceCount();
}
