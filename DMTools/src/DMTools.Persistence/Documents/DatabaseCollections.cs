using DMTools.Domain;
using DMTools.Domain.Characters;
using DMTools.Domain.Classes;
using DMTools.Domain.Combat;
using DMTools.Domain.Encounters;
using DMTools.Domain.Feats;
using DMTools.Domain.HouseRules;
using DMTools.Domain.Loot;
using DMTools.Domain.Monsters;
using DMTools.Domain.Races;
using DMTools.Domain.Spells;
using LiteDB;

namespace DMTools.Persistence.Documents;

/// <summary>
/// The collections of the database, each with its entity type. The names are those DM Tools has always used; they are
/// recorded in every user's database and never change.
/// </summary>
public static class DatabaseCollections
{
    public static ILiteCollection<Monster> Monsters(this ILiteDatabase database) => database.GetCollection<Monster>("monsters");

    public static ILiteCollection<AbilityScore> AbilityScores(this ILiteDatabase database) => database.GetCollection<AbilityScore>("characteristics");

    public static ILiteCollection<MonsterSkill> MonsterSkills(this ILiteDatabase database) => database.GetCollection<MonsterSkill>("skills");

    public static ILiteCollection<MonsterTrait> MonsterTraits(this ILiteDatabase database) => database.GetCollection<MonsterTrait>("specialAbilities");

    public static ILiteCollection<MonsterAction> MonsterActions(this ILiteDatabase database) => database.GetCollection<MonsterAction>("actions");

    public static ILiteCollection<MonsterSpeed> MonsterSpeeds(this ILiteDatabase database) => database.GetCollection<MonsterSpeed>("speeds");

    public static ILiteCollection<MonsterSense> MonsterSenses(this ILiteDatabase database) => database.GetCollection<MonsterSense>("senses");

    public static ILiteCollection<DamageModifier> DamageModifiers(this ILiteDatabase database) => database.GetCollection<DamageModifier>("damageModifiers");

    public static ILiteCollection<ArmorClassEntry> ArmorClassEntries(this ILiteDatabase database) => database.GetCollection<ArmorClassEntry>("armorClassEntries");

    /// <summary>The names of the six abilities, under their fixed ids (<see cref="Abilities"/>).</summary>
    public static ILiteCollection<LookupEntry> AbilityNames(this ILiteDatabase database) => database.GetCollection<LookupEntry>("characteristicTypes");

    /// <summary>The names of the 18 skills, under their fixed ids (<see cref="Skills"/>).</summary>
    public static ILiteCollection<LookupEntry> SkillNames(this ILiteDatabase database) => database.GetCollection<LookupEntry>("skillTypes");

    public static ILiteCollection<LookupEntry> MonsterTypes(this ILiteDatabase database) => database.GetCollection<LookupEntry>("monster_types");

    public static ILiteCollection<LookupEntry> MonsterSubtypes(this ILiteDatabase database) => database.GetCollection<LookupEntry>("monster_subtypes");

    public static ILiteCollection<PlayerCharacter> PlayerCharacters(this ILiteDatabase database) => database.GetCollection<PlayerCharacter>("playerCharacters");

    public static ILiteCollection<Encounter> Encounters(this ILiteDatabase database) => database.GetCollection<Encounter>("encounters");

    public static ILiteCollection<EncounterEntry> EncounterEntries(this ILiteDatabase database) => database.GetCollection<EncounterEntry>("encounterEntries");

    /// <summary>The fight in progress.</summary>
    public static ILiteCollection<InitiativeEntry> InitiativeEntries(this ILiteDatabase database) => database.GetCollection<InitiativeEntry>("activeInitiative");

    public static ILiteCollection<Feat> Feats(this ILiteDatabase database) => database.GetCollection<Feat>("feats");

    public static ILiteCollection<Race> Races(this ILiteDatabase database) => database.GetCollection<Race>("races");

    public static ILiteCollection<RaceTrait> RaceTraits(this ILiteDatabase database) => database.GetCollection<RaceTrait>("raceTraits");

    public static ILiteCollection<CharacterClass> CharacterClasses(this ILiteDatabase database) => database.GetCollection<CharacterClass>("classes");

    public static ILiteCollection<Subclass> Subclasses(this ILiteDatabase database) => database.GetCollection<Subclass>("subclasses");

    public static ILiteCollection<HouseRule> HouseRules(this ILiteDatabase database) => database.GetCollection<HouseRule>("houseRules");

    public static ILiteCollection<Item> Items(this ILiteDatabase database) => database.GetCollection<Item>("items");

    public static ILiteCollection<LootTable> LootTables(this ILiteDatabase database) => database.GetCollection<LootTable>("lootTables");

    public static ILiteCollection<LootTableEntry> LootTableEntries(this ILiteDatabase database) => database.GetCollection<LootTableEntry>("lootTableEntries");

    public static ILiteCollection<Spell> Spells(this ILiteDatabase database) => database.GetCollection<Spell>("spells");

    public static ILiteCollection<TreasureTable> TreasureTables(this ILiteDatabase database) => database.GetCollection<TreasureTable>("treasureTables");
}
