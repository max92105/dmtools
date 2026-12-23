namespace DMTools.Domain.Monsters;

/// <summary>The monster types of the books: the list a new database starts with (users can edit it).</summary>
public static class MonsterTypes
{
    public static readonly IReadOnlyList<string> Defaults =
    [
        "Aberration", "Beast", "Celestial", "Construct", "Dragon", "Elemental", "Fey", "Fiend", "Giant", "Humanoid",
        "Monstrosity", "Ooze", "Plant", "Undead",
    ];
}
