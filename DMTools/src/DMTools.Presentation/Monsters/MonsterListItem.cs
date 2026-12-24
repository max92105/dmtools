using System.Globalization;
using DMTools.Domain.Monsters;
using DMTools.Domain.Rules;

namespace DMTools.Presentation.Monsters;

/// <summary>A monster in the list: its name and a one-line summary ("Large Giant · CR 8 · MM").</summary>
public sealed record MonsterListItem(Guid Id, string Name, string Summary)
{
    private const string Separator = " · ";

    public static MonsterListItem From(Monster monster)
    {
        ArgumentNullException.ThrowIfNull(monster);
        string[] parts =
        [
            (monster.Size + " " + monster.Type).Trim(),
            "CR " + ChallengeRatings.Fraction(monster.ChallengeRating),
            "HP " + monster.HitPoints.ToString(CultureInfo.InvariantCulture),
            monster.Source,
        ];
        return new MonsterListItem(monster.Id, monster.Name, string.Join(Separator, parts.Where(part => part.Length > 0)));
    }
}
