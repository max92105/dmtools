namespace DMTools.Domain.Rules;

/// <summary>The proficiency bonus of a monster or a character.</summary>
public static class ProficiencyBonus
{
    /// <summary>+2 up to challenge 4, then +1 every 4 challenge ratings (Monster Manual table), up to +9.</summary>
    public static int ForChallengeRating(decimal challengeRating) =>
        challengeRating <= 4 ? 2 : Math.Min(9, 2 + (int)Math.Ceiling((challengeRating - 4) / 4));

    /// <summary>+2 at level 1, then +1 every 4 levels: +6 at level 17.</summary>
    public static int ForLevel(int level) => 2 + ((Math.Max(1, level) - 1) / 4);
}
