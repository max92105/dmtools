using System.Globalization;
using System.Text.RegularExpressions;

namespace DMTools.Core.Loot;

/// <summary>Quantities written as a number or dice: "3", "1d4", "2d6+1", "4d6*100", "2d6 × 10".</summary>
public static partial class DiceExpression
{
    /// <summary>A quantity inside a longer pattern (the multiplier is optional): used to read "3d6*10 gp".</summary>
    public const string Pattern = @"(?:\d{1,9}|\d{0,3}d\d{1,4}(?:[+-]\d{1,6})?)(?:\s*[*x×]\s*\d{1,6})?";

    /// <summary>More dice than this in one roll are not rolled (no one means 5,000d6).</summary>
    private const int MaxDice = 1000;

    /// <summary>Rolls the quantity. Invalid or empty text counts as 1; the result is never negative.</summary>
    public static int Roll(string expression, IDiceRoller dice)
    {
        string text = Normalize(expression);
        if (text.Length == 0)
        {
            return 1;
        }

        var match = Quantity().Match(text);
        if (!match.Success)
        {
            return 1;
        }

        long total = match.Groups["number"].Success ? long.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture) : RollDice(match, dice);
        if (match.Groups["multiplier"].Success)
        {
            total *= long.Parse(match.Groups["multiplier"].Value, CultureInfo.InvariantCulture);
        }

        return (int)Math.Clamp(total, 0, int.MaxValue);
    }

    /// <summary>True for "2", "1d4", "2d6+1", "3d6*10".</summary>
    public static bool IsValid(string expression)
    {
        string text = Normalize(expression);
        return text.Length > 0 && Quantity().IsMatch(text);
    }

    private static long RollDice(Match match, IDiceRoller dice)
    {
        int count = match.Groups["count"].Value.Length > 0 ? int.Parse(match.Groups["count"].Value, CultureInfo.InvariantCulture) : 1;
        int faces = Math.Max(1, int.Parse(match.Groups["faces"].Value, CultureInfo.InvariantCulture));
        long total = match.Groups["bonus"].Success ? int.Parse(match.Groups["bonus"].Value, CultureInfo.InvariantCulture) : 0;
        for (int rolled = 0; rolled < Math.Min(count, MaxDice); rolled++)
        {
            total += dice.Roll(faces);
        }

        return total;
    }

    private static string Normalize(string expression) => expression.Replace(" ", "", StringComparison.Ordinal).ToLowerInvariant();

    // Bounded digit counts: no overflow when parsing.
    [GeneratedRegex(@"^(?:(?<number>\d{1,9})|(?<count>\d{0,3})d(?<faces>\d{1,4})(?<bonus>[+-]\d{1,6})?)(?:[*x×](?<multiplier>\d{1,6}))?$")]
    private static partial Regex Quantity();
}
