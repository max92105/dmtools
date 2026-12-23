using System.Text.RegularExpressions;

namespace DMTools.Domain.Monsters.Text;

/// <summary>
/// Reads the damage types of an old monster's vulnerabilities, resistances or immunities written as text
/// ("Fire; Bludgeoning, Piercing, and Slashing from Nonmagical Attacks").
/// </summary>
public static partial class DamageTypeText
{
    private const int ShortestCustomDamageType = 3;

    private static readonly IReadOnlyList<string> KnownTypesLongestFirst =
        [.. DamageTypes.All.OrderByDescending(type => type.Length)];

    /// <summary>
    /// The known damage types found in the text, the longest first so that a combined type ("... from Nonmagical
    /// Attacks") is not read as its parts; then each remaining word group as a custom damage type.
    /// </summary>
    public static IReadOnlyList<string> Parse(string text)
    {
        var found = new List<string>();
        string remaining = text;
        foreach (string knownType in KnownTypesLongestFirst)
        {
            if (remaining.Contains(knownType, StringComparison.OrdinalIgnoreCase))
            {
                found.Add(knownType);
                remaining = Regex.Replace(remaining, Regex.Escape(knownType), "", RegexOptions.IgnoreCase);
            }
        }

        found.AddRange(CustomTypesIn(remaining));
        return found;
    }

    private static IEnumerable<string> CustomTypesIn(string remaining) =>
        remaining.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries)
            .Select(part => LeftoverLinkWords().Replace(part.Trim(), "").Trim())
            .Where(part => part.Length >= ShortestCustomDamageType);

    [GeneratedRegex(@"\b(and|from|nonmagical|attacks|weapons)\b", RegexOptions.IgnoreCase)]
    private static partial Regex LeftoverLinkWords();
}
