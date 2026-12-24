using DMTools.Domain.Monsters;

namespace DMTools.Core.Monsters.Archive;

/// <summary>
/// Skill names as DM Tools 1.x stores them ("SleightOfHand", "AnimalHandling"): its import finds a skill by that name,
/// ignoring case only.
/// </summary>
internal static class ArchiveSkillNames
{
    public static string Of(Guid skillId) => Skills.All.FirstOrDefault(skill => skill.Id == skillId) is { } skill ? StoredName(skill) : "";

    /// <summary>The skill with this name, written either way ("Sleight of Hand", "SleightOfHand"), ignoring case.</summary>
    public static Skill? Find(string name)
    {
        string wanted = name.Replace(" ", "", StringComparison.Ordinal);
        return Skills.All.FirstOrDefault(skill => string.Equals(StoredName(skill), wanted, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>"Sleight of Hand" → "SleightOfHand": each word capitalised, without spaces.</summary>
    private static string StoredName(Skill skill) =>
        string.Concat(skill.Name.Split(' ').Select(word => char.ToUpperInvariant(word[0]) + word[1..]));
}
