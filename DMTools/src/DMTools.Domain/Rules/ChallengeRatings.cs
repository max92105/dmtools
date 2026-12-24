using System.Globalization;

namespace DMTools.Domain.Rules;

/// <summary>The challenge ratings of the books: 0, 1/8, 1/4, 1/2, then 1 to 30.</summary>
public static class ChallengeRatings
{
    private const int Highest = 30;

    public static IReadOnlyList<decimal> All { get; } =
        [0m, 0.125m, 0.25m, 0.5m, .. Enumerable.Range(1, Highest).Select(rating => (decimal)rating)];

    /// <summary>A challenge rating as the books write it: "1/8", "1/4", "1/2", "17"; any other value as a number.</summary>
    public static string Fraction(decimal challengeRating) => challengeRating switch
    {
        0.125m => "1/8",
        0.25m => "1/4",
        0.5m => "1/2",
        _ => challengeRating.ToString("0.###", CultureInfo.InvariantCulture),
    };
}
