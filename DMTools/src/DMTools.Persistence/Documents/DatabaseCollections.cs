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
/// The collections of the database, each with its entity type (names in <see cref="CollectionNames"/>).
/// </summary>
public static class DatabaseCollections
{
    public static ILiteCollection<Monster> Monsters(this ILiteDatabase database) => database.GetCollection<Monster>(CollectionNames.Monsters);

    public static ILiteCollection<AbilityScore> AbilityScores(this ILiteDatabase database) => database.GetCollection<AbilityScore>(CollectionNames.AbilityScores);

    public static ILiteCollection<MonsterSkill> MonsterSkills(this ILiteDatabase database) => database.GetCollection<MonsterSkill>(CollectionNames.MonsterSkills);

    public static ILiteCollection<MonsterTrait> MonsterTraits(this ILiteDatabase database) => database.GetCollection<MonsterTrait>(CollectionNames.MonsterTraits);

    public static ILiteCollection<MonsterAction> MonsterActions(this ILiteDatabase database) => database.GetCollection<MonsterAction>(CollectionNames.MonsterActions);

    public static ILiteCollection<MonsterSpeed> MonsterSpeeds(this ILiteDatabase database) => database.GetCollection<MonsterSpeed>(CollectionNames.MonsterSpeeds);

    public static ILiteCollection<MonsterSense> MonsterSenses(this ILiteDatabase database) => database.GetCollection<MonsterSense>(CollectionNames.MonsterSenses);

    public static ILiteCollection<DamageModifier> DamageModifiers(this ILiteDatabase database) => database.GetCollection<DamageModifier>(CollectionNames.DamageModifiers);

    public static ILiteCollection<ArmorClassEntry> ArmorClassEntries(this ILiteDatabase database) => database.GetCollection<ArmorClassEntry>(CollectionNames.ArmorClassEntries);

    /// <summary>The names of the six abilities, under their fixed ids (<see cref="Abilities"/>).</summary>
    public static ILiteCollection<LookupEntry> AbilityNames(this ILiteDatabase database) => database.GetCollection<LookupEntry>(CollectionNames.AbilityNames);

    /// <summary>The names of the 18 skills, under their fixed ids (<see cref="Skills"/>).</summary>
    public static ILiteCollection<LookupEntry> SkillNames(this ILiteDatabase database) => database.GetCollection<LookupEntry>(CollectionNames.SkillNames);

    public static ILiteCollection<LookupEntry> MonsterTypes(this ILiteDatabase database) => database.GetCollection<LookupEntry>(CollectionNames.MonsterTypes);

    public static ILiteCollection<LookupEntry> MonsterSubtypes(this ILiteDatabase database) => database.GetCollection<LookupEntry>(CollectionNames.MonsterSubtypes);

    public static ILiteCollection<PlayerCharacter> PlayerCharacters(this ILiteDatabase database) => database.GetCollection<PlayerCharacter>(CollectionNames.PlayerCharacters);

    public static ILiteCollection<Encounter> Encounters(this ILiteDatabase database) => database.GetCollection<Encounter>(CollectionNames.Encounters);

    public static ILiteCollection<EncounterEntry> EncounterEntries(this ILiteDatabase database) => database.GetCollection<EncounterEntry>(CollectionNames.EncounterEntries);

    /// <summary>The fight in progress.</summary>
    public static ILiteCollection<InitiativeEntry> InitiativeEntries(this ILiteDatabase database) => database.GetCollection<InitiativeEntry>(CollectionNames.InitiativeEntries);

    public static ILiteCollection<Feat> Feats(this ILiteDatabase database) => database.GetCollection<Feat>(CollectionNames.Feats);

    public static ILiteCollection<Race> Races(this ILiteDatabase database) => database.GetCollection<Race>(CollectionNames.Races);

    public static ILiteCollection<RaceTrait> RaceTraits(this ILiteDatabase database) => database.GetCollection<RaceTrait>(CollectionNames.RaceTraits);

    public static ILiteCollection<CharacterClass> CharacterClasses(this ILiteDatabase database) => database.GetCollection<CharacterClass>(CollectionNames.CharacterClasses);

    public static ILiteCollection<Subclass> Subclasses(this ILiteDatabase database) => database.GetCollection<Subclass>(CollectionNames.Subclasses);

    public static ILiteCollection<HouseRule> HouseRules(this ILiteDatabase database) => database.GetCollection<HouseRule>(CollectionNames.HouseRules);

    public static ILiteCollection<Item> Items(this ILiteDatabase database) => database.GetCollection<Item>(CollectionNames.Items);

    public static ILiteCollection<LootTable> LootTables(this ILiteDatabase database) => database.GetCollection<LootTable>(CollectionNames.LootTables);

    public static ILiteCollection<LootTableEntry> LootTableEntries(this ILiteDatabase database) => database.GetCollection<LootTableEntry>(CollectionNames.LootTableEntries);

    public static ILiteCollection<Spell> Spells(this ILiteDatabase database) => database.GetCollection<Spell>(CollectionNames.Spells);

    public static ILiteCollection<TreasureTable> TreasureTables(this ILiteDatabase database) => database.GetCollection<TreasureTable>(CollectionNames.TreasureTables);
}
