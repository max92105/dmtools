namespace DMTools.Domain.Rules;

/// <summary>The modifier an ability score gives.</summary>
public static class AbilityModifier
{
    /// <summary>The score of an average creature, which gives a +0 modifier.</summary>
    public const int AverageScore = 10;

    /// <summary>(score - 10) / 2, rounded down: 9 gives -1, 12 gives +1.</summary>
    public static int For(int score) => (int)Math.Floor((score - AverageScore) / 2.0);
}
