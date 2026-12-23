namespace DMTools.Domain.Monsters.Text;

/// <summary>Reads the senses of an old monster written as text ("darkvision 60 ft., passive Perception 10").</summary>
public static class SenseText
{
    private static readonly string[] KnownSenses =
        [SenseTypes.Blindsight, SenseTypes.Darkvision, SenseTypes.Tremorsense, SenseTypes.Truesight];

    /// <summary>
    /// One sense per comma-separated part: passive Perception with its score, other senses with their range in feet
    /// (a sense the list doesn't know is named after the part's first word).
    /// </summary>
    public static IReadOnlyList<MonsterSense> Parse(Guid monsterId, string text)
    {
        var senses = new List<MonsterSense>();
        foreach (string part in text.Split(',').Select(part => part.Trim()))
        {
            if (TryRead(part, out string senseType, out int value))
            {
                senses.Add(new MonsterSense { MonsterId = monsterId, SenseType = senseType, Value = value });
            }
        }

        return senses;
    }

    private static bool TryRead(string part, out string senseType, out int value)
    {
        if (part.Contains("passive", StringComparison.OrdinalIgnoreCase))
        {
            senseType = SenseTypes.PassivePerception;
            return TextNumbers.TryReadFirstNumber(part, out value);
        }

        senseType = KindOf(part);
        return TextNumbers.TryReadFeet(part, out value);
    }

    private static string KindOf(string part) =>
        KnownSenses.FirstOrDefault(sense => part.Contains(sense, StringComparison.OrdinalIgnoreCase)) ?? part.Split(' ')[0];
}
