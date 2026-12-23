namespace DMTools.Domain.Rules;

/// <summary>The dice pool a new damage vulnerability or resistance gets, by the monster's challenge rating.</summary>
public static class DamageModifierDice
{
    private const int DieSize = 6;

    /// <summary>1d6 up to challenge 4, then one more d6 every 4 challenge ratings, up to 6d6.</summary>
    public static Dice DefaultFor(decimal challengeRating) => new(CountFor(challengeRating), DieSize);

    private static int CountFor(decimal challengeRating) =>
        challengeRating <= 4 ? 1 : Math.Min(6, 1 + (int)Math.Ceiling((challengeRating - 4) / 4));
}
