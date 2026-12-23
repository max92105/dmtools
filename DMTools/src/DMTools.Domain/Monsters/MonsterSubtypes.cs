namespace DMTools.Domain.Monsters;

/// <summary>Common monster subtypes: the list a new database starts with (users can edit it).</summary>
public static class MonsterSubtypes
{
    public static readonly IReadOnlyList<string> Defaults =
    [
        "Any Race", "Demon", "Devil", "Dragon", "Dwarf", "Elf", "Gnoll", "Gnome", "Goblinoid", "Grimlock", "Human",
        "Kobold", "Lizardfolk", "Merfolk", "Orc", "Sahuagin", "Shapechanger", "Titan",
    ];
}
