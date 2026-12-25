namespace DMTools.Persistence.Documents;

/// <summary>
/// The names of the collections, as DM Tools has always used them: they are recorded in every user's database and
/// never change. <see cref="DatabaseCollections"/> gives each one with its entity type.
/// </summary>
public static class CollectionNames
{
    public const string Monsters = "monsters";
    public const string AbilityScores = "characteristics";
    public const string MonsterSkills = "skills";
    public const string MonsterTraits = "specialAbilities";
    public const string MonsterActions = "actions";
    public const string MonsterSpeeds = "speeds";
    public const string MonsterSenses = "senses";
    public const string DamageModifiers = "damageModifiers";
    public const string ArmorClassEntries = "armorClassEntries";
    public const string AbilityNames = "characteristicTypes";
    public const string SkillNames = "skillTypes";
    public const string MonsterTypes = "monster_types";
    public const string MonsterSubtypes = "monster_subtypes";
    public const string PlayerCharacters = "playerCharacters";
    public const string Encounters = "encounters";
    public const string EncounterEntries = "encounterEntries";
    public const string InitiativeEntries = "activeInitiative";
    public const string Feats = "feats";
    public const string Races = "races";
    public const string RaceTraits = "raceTraits";
    public const string CharacterClasses = "classes";
    public const string Subclasses = "subclasses";
    public const string HouseRules = "houseRules";
    public const string Items = "items";
    public const string LootTables = "lootTables";
    public const string LootTableEntries = "lootTableEntries";
    public const string Spells = "spells";
    public const string TreasureTables = "treasureTables";

    /// <summary>The migrations applied to the database (kept by DMTools.Migrations).</summary>
    public const string AppliedMigrations = "_migrations";

    /// <summary>What the app keeps about itself in the user's database (the newest migration of the app that opened it).</summary>
    public const string AppMarks = "_dmtools";
}
