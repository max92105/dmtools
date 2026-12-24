using System.Text.RegularExpressions;

namespace DMTools.Core.Books;

/// <summary>
/// Wording that reads differently from the books ("30 ft.", "HP", "Dex", "1/LR"...), reported in plain words by the
/// editors so every feat and trait is written the same way.
/// </summary>
public static partial class StyleHints
{
    private static readonly (Regex Pattern, string Hint)[] Rules =
    [
        (Feet(), "Write distances in full: \"30 feet\", not \"30 ft.\"."),
        (HitPointsAbbreviation(), "Write \"hit points\" instead of \"HP\"."),
        (AbilityAbbreviation(), "Write ability names in full: \"Dexterity\", not \"Dex\"."),
        (LowerCaseAbility(), "Capitalize ability names: Strength, Dexterity, Constitution, Intelligence, Wisdom, Charisma."),
        (RestAbbreviation(), "Write \"once per long rest\" instead of \"1/LR\"."),
        (OnceEvery(), "Write \"once per short rest\" rather than \"once every short rest\"."),
    ];

    public static IReadOnlyList<string> Check(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        List<string> hints = [.. Rules.Where(rule => rule.Pattern.IsMatch(text)).Select(rule => rule.Hint)];
        if (text.Count(character => character == '*') % 2 == 1 && !AsteriskBullet().IsMatch(text))
        {
            hints.Add("An asterisk is alone: spell names go between two asterisks, e.g. *misty step*.");
        }

        return hints;
    }

    [GeneratedRegex(@"\b\d+\s*ft\b\.?")]
    private static partial Regex Feet();

    [GeneratedRegex(@"\bHP\b")]
    private static partial Regex HitPointsAbbreviation();

    [GeneratedRegex(@"\b(?:Str|Dex|Con|Int|Wis|Cha)\b(?!\.\w)")]
    private static partial Regex AbilityAbbreviation();

    [GeneratedRegex(@"\b(?:strength|dexterity|constitution|intelligence|wisdom|charisma)\b")]
    private static partial Regex LowerCaseAbility();

    [GeneratedRegex(@"\b\d+\s*/\s*(?:LR|SR)\b|\b(?:LR|SR)\b")]
    private static partial Regex RestAbbreviation();

    [GeneratedRegex(@"\b(?:once|twice) every\b", RegexOptions.IgnoreCase)]
    private static partial Regex OnceEvery();

    /// <summary>A "* " bullet at the start of a line explains an odd number of asterisks.</summary>
    [GeneratedRegex(@"(^|\n)\*\s")]
    private static partial Regex AsteriskBullet();
}
