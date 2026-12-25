using System.Globalization;

namespace DMTools.Domain.Rules;

/// <summary>The challenge ratings of the books: 0, 1/8, 1/4, 1/2, then 1 to 30.</summary>
public static class ChallengeRatings
{
    private const int Highest = 30;

    public static IReadOnlyList<decimal> All { get; } =
        [0m, 0.125m, 0.25m, 0.5m, .. Enumerable.Range(1, Highest).Select(rating => (decimal)rating)];

    /// <summary>A challenge rating as typed: "1/4", "0.25" or "0,25", "17"; in every language.</summary>
    /// <returns>Whether the text is a number or a fraction of 0 or more.</returns>
    public static bool TryParse(string typed, out decimal challengeRating)
    {
        ArgumentNullException.ThrowIfNull(typed);
        challengeRating = 0;
        string text = typed.Trim().Replace(',', '.');
        string[] fraction = text.Split('/');
        if (fraction.Length == 2)
        {
            if (!decimal.TryParse(fraction[0], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal numerator)
                || !decimal.TryParse(fraction[1], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal denominator)
                || denominator == 0)
            {
                return false;
            }

            challengeRating = numerator / denominator;
            return true;
        }

        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out challengeRating);
    }

    /// <summary>A challenge rating as the books write it: "1/8", "1/4", "1/2", "17"; any other value as a number.</summary>
    public static string Fraction(decimal challengeRating) => challengeRating switch
    {
        0.125m => "1/8",
        0.25m => "1/4",
        0.5m => "1/2",
        _ => challengeRating.ToString("0.###", CultureInfo.InvariantCulture),
    };
}
