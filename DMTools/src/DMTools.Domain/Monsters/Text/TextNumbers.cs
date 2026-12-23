using System.Globalization;
using System.Text.RegularExpressions;

namespace DMTools.Domain.Monsters.Text;

/// <summary>Numbers read out of stat block text.</summary>
internal static partial class TextNumbers
{
    /// <summary>The number before "ft" ("fly 60 ft." gives 60).</summary>
    public static bool TryReadFeet(string text, out int feet) => TryRead(Feet().Match(text), out feet);

    /// <summary>The first number in the text.</summary>
    public static bool TryReadFirstNumber(string text, out int number) => TryRead(Number().Match(text), out number);

    // Read as a 16-bit number, as DM Tools 1.x did: the old text fields never hold anything larger.
    private static bool TryRead(Match match, out int number)
    {
        number = 0;
        if (!match.Success || !short.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out short value))
        {
            return false;
        }

        number = value;
        return true;
    }

    [GeneratedRegex(@"(\d+)\s*ft", RegexOptions.IgnoreCase)]
    private static partial Regex Feet();

    [GeneratedRegex(@"(\d+)")]
    private static partial Regex Number();
}
