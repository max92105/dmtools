using System.Globalization;
using DMTools.Domain.Rules;

namespace DMTools.Presentation.Filtering;

/// <summary>
/// A filter's from–to typed as text (a manager's "CR 1/4 to 2", "level 3 to 5"): a limit left empty or that is not a
/// number is not applied, and the second is pointed out.
/// </summary>
public static class TypedRange
{
    /// <summary>Reads what is typed in a limit.</summary>
    public delegate bool Parser(string typed, out decimal value);

    /// <summary>A whole number, "-2" or "15".</summary>
    public static readonly Parser Whole = TryParseWhole;

    /// <summary>A challenge rating, "1/4", "0.5", "0,5" or "2".</summary>
    public static readonly Parser ChallengeRating = ChallengeRatings.TryParse;

    /// <summary>Whether the value is within the limits typed (a limit empty or not a number is not applied).</summary>
    public static bool Contains(decimal value, string from, string to, Parser parse)
    {
        ArgumentNullException.ThrowIfNull(parse);
        return (IsEmpty(from) || !parse(from, out decimal low) || value >= low)
            && (IsEmpty(to) || !parse(to, out decimal high) || value <= high);
    }

    /// <summary>"“abc” is not a number: that limit is not applied." for the first limit that is not; empty when all are.</summary>
    public static string Problem(IEnumerable<(string Typed, Parser Parse)> limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        foreach ((string typed, Parser parse) in limits)
        {
            if (!IsEmpty(typed) && !parse(typed, out _))
            {
                return $"\u201C{typed.Trim()}\u201D is not a number: that limit is not applied.";
            }
        }

        return "";
    }

    private static bool IsEmpty(string typed) => typed.Trim().Length == 0;

    private static bool TryParseWhole(string typed, out decimal value)
    {
        bool isNumber = int.TryParse(typed.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int whole);
        value = whole;
        return isNumber;
    }
}
