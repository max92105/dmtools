namespace DMTools.Core.Monsters.Archive;

/// <summary>
/// The files of a monster archive (.dmtm, a zip file), named and ordered as DM Tools 1.x writes them. 1.x reads the
/// entries in order and needs the monsters first; "Characteritics" is spelled as 1.x spells it.
/// </summary>
internal static class ArchiveFiles
{
    public const string Monsters = "Monsters.json";
    public const string Traits = "SpecialAbilities.json";
    public const string Skills = "Skills.json";
    public const string AbilityScores = "Characteritics.json";
    public const string Actions = "Actions.json";
    public const string ArmorClasses = "ArmorClassEntries.json";
    public const string Speeds = "Speeds.json";
    public const string Senses = "Senses.json";
    public const string DamageModifiers = "DamageModifiers.json";
}
