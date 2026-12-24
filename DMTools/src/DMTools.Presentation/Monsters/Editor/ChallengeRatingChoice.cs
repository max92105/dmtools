using DMTools.Domain.Rules;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>A challenge rating to pick: shown as the books write it ("1/4"), so no decimal is ever typed.</summary>
public sealed record ChallengeRatingChoice(decimal Value)
{
    public string Text => ChallengeRatings.Fraction(Value);

    /// <summary>The books' ratings, with the current one added when it is not among them (old data).</summary>
    public static IReadOnlyList<ChallengeRatingChoice> With(decimal current)
    {
        List<ChallengeRatingChoice> choices = [.. ChallengeRatings.All.Select(rating => new ChallengeRatingChoice(rating))];
        if (!ChallengeRatings.All.Contains(current))
        {
            choices.Add(new ChallengeRatingChoice(current));
            choices.Sort((first, second) => first.Value.CompareTo(second.Value));
        }

        return choices;
    }

    public override string ToString() => Text;
}
