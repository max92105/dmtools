using System.Text.RegularExpressions;

namespace DMTools.Domain.Monsters.Text;

/// <summary>Reads the speeds of an old monster written as text ("30 ft., fly 60 ft. (hover)").</summary>
public static partial class SpeedText
{
    // Checked in this order: "fly" wins over "hover" in a part that names both.
    private static readonly string[] MovementKinds =
        [SpeedTypes.Fly, SpeedTypes.Swim, SpeedTypes.Climb, SpeedTypes.Burrow, SpeedTypes.Hover];

    /// <summary>
    /// One speed per comma-separated part that gives feet; notes in parentheses are ignored, and a part without a known
    /// kind of movement is a walking speed.
    /// </summary>
    public static IReadOnlyList<MonsterSpeed> Parse(Guid monsterId, string text)
    {
        var speeds = new List<MonsterSpeed>();
        foreach (string part in ParenthesisedNote().Replace(text, "").Split(','))
        {
            if (TextNumbers.TryReadFeet(part, out int feet))
            {
                speeds.Add(new MonsterSpeed { MonsterId = monsterId, SpeedType = KindOf(part), Value = feet });
            }
        }

        return speeds;
    }

    private static string KindOf(string part) =>
        MovementKinds.FirstOrDefault(kind => part.Contains(kind, StringComparison.OrdinalIgnoreCase)) ?? SpeedTypes.Walk;

    [GeneratedRegex(@"\([^)]*\)")]
    private static partial Regex ParenthesisedNote();
}
