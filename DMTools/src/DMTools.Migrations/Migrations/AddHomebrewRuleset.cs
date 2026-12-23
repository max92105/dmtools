using DMTools.Domain.Feats;
using DMTools.Domain.HouseRules;
using DMTools.Domain.Loot;
using DMTools.Domain.Races;
using DMTools.Migrations.Homebrew;
using DMTools.Persistence.Documents;
using LiteDB;
using Microsoft.Extensions.Logging;

namespace DMTools.Migrations.Migrations;

/// <summary>
/// Adds the homebrew ruleset: homebrew feats, the healing potion formulas, the house rules and the Race Points races
/// and traits. Only what is missing is added, so a database that has this content (or edits of it) keeps it.
/// </summary>
public sealed partial class AddHomebrewRuleset : Migration
{
    internal const string HomebrewSource = "Homebrew";

    // A potion already given a hit-dice formula is not changed again. Its text is replaced otherwise, even if a user
    // edited it: an exception to the data contract (README.md), harmless because this migration ran on every database
    // before DM Tools was given to anyone.
    private const string HitDiceFormulaMark = "Class Hit Dice";

    public override long Version => 1794787700;

    public override string Description => "Add the homebrew ruleset: feats, healing potions, house rules, Race Points traits";

    public override void Up(ILiteDatabase database, ILogger logger)
    {
        AddFeats(database, logger);
        GivePotionsTheirFormula(database, logger);
        AddHouseRules(database, logger);
        AddRaces(database, logger);
    }

    private static void AddFeats(ILiteDatabase database, ILogger logger)
    {
        HashSet<string> present = new(
            database.Feats().Find(feat => feat.Source == HomebrewSource).Select(feat => feat.Name), StringComparer.OrdinalIgnoreCase);
        List<Feat> added = [.. HomebrewData.Feats()
            .Where(feat => !present.Contains(feat.Name))
            .Select(feat => new Feat
            {
                Name = feat.Name,
                Source = HomebrewSource,
                Prerequisite = feat.Prerequisite ?? "",
                AbilityIncrease = feat.AbilityIncrease ?? "",
                Description = feat.Description,
            })];

        database.Feats().InsertBulk(added);
        LogFeats(logger, added.Count, present.Count);
    }

    private static void GivePotionsTheirFormula(ILiteDatabase database, ILogger logger)
    {
        int updated = 0;
        foreach (HomebrewPotion potion in HomebrewData.Potions())
        {
            List<Item> withoutFormula = [.. database.Items()
                .Find(item => item.Name == potion.Name)
                .Where(item => !item.Description.Contains(HitDiceFormulaMark, StringComparison.OrdinalIgnoreCase))];
            withoutFormula.ForEach(item => StoredDocuments.SetFields(database, CollectionNames.Items, item.Id, new Dictionary<string, BsonValue>
            {
                [nameof(Item.Description)] = potion.Description,
                [nameof(Item.Properties)] = potion.Properties,
            }));
            updated += withoutFormula.Count;
        }

        LogPotions(logger, updated);
    }

    private static void AddHouseRules(ILiteDatabase database, ILogger logger)
    {
        List<HouseRule> rules = [.. database.HouseRules().FindAll()];
        HashSet<string> present = new(rules.Select(rule => rule.Title), StringComparer.OrdinalIgnoreCase);
        int nextPosition = rules.Count == 0 ? 0 : rules.Max(rule => rule.SortOrder) + 1;

        List<HouseRule> added = [.. HomebrewData.HouseRules()
            .Where(rule => !present.Contains(rule.Title))
            .Select(rule => new HouseRule { Title = rule.Title, Content = rule.Content, SortOrder = nextPosition++ })];

        database.HouseRules().InsertBulk(added);
        LogHouseRules(logger, added.Count, present.Count);
    }

    // A race already there keeps its traits as they are (they may have been edited); the common traits are added only
    // when there are none.
    private static void AddRaces(ILiteDatabase database, ILogger logger)
    {
        List<Race> races = [.. database.Races().FindAll()];
        bool hasCommonTraits = database.RaceTraits().Exists(trait => trait.RaceId == Guid.Empty);
        int nextPosition = races.Count == 0 ? 0 : races.Max(race => race.SortOrder) + 1;
        int racesAdded = 0, traitsAdded = 0;

        foreach (HomebrewRace homebrewRace in HomebrewData.Races())
        {
            if (homebrewRace.IsCommonTraits)
            {
                traitsAdded += hasCommonTraits ? 0 : AddTraits(database, Guid.Empty, homebrewRace.Traits);
                continue;
            }

            if (races.Exists(race => string.Equals(race.Name, homebrewRace.Name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var race = new Race { Name = homebrewRace.Name!, SortOrder = nextPosition++ };
            database.Races().Insert(race);
            racesAdded++;
            traitsAdded += AddTraits(database, race.Id, homebrewRace.Traits);
        }

        LogRaces(logger, racesAdded, traitsAdded);
    }

    private static int AddTraits(ILiteDatabase database, Guid raceId, IReadOnlyList<HomebrewRaceTrait> traits)
    {
        int position = 0;
        return database.RaceTraits().InsertBulk(traits.Select(trait => new RaceTrait
        {
            RaceId = raceId,
            Name = trait.Name,
            Cost = trait.Cost,
            Description = trait.Description,
            SortOrder = position++,
        }));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Homebrew feats: {Added} added, {Present} already there")]
    private static partial void LogFeats(ILogger logger, int added, int present);

    [LoggerMessage(Level = LogLevel.Information, Message = "Healing potions: {Updated} given their formula")]
    private static partial void LogPotions(ILogger logger, int updated);

    [LoggerMessage(Level = LogLevel.Information, Message = "House rules: {Added} added, {Present} already there")]
    private static partial void LogHouseRules(ILogger logger, int added, int present);

    [LoggerMessage(Level = LogLevel.Information, Message = "Race Points: {Races} races and {Traits} traits added")]
    private static partial void LogRaces(ILogger logger, int races, int traits);
}
