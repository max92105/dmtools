using DMTools.Core.Persistence;
using DMTools.Persistence.Initialization;
using DMTools.Persistence.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Persistence;

/// <summary>Registers the database and its repositories.</summary>
public static class PersistenceServiceCollectionExtensions
{
    /// <summary>
    /// Adds the database at <paramref name="location"/>, its initializer and the repositories. The initializer also
    /// needs an <see cref="IDatabaseMigrator"/> (DMTools.Migrations adds it).
    /// </summary>
    public static IServiceCollection AddPersistence(this IServiceCollection services, DatabaseLocation location)
    {
        services.AddSingleton(location);
        services.AddSingleton<DatabaseConnection>();
        services.AddSingleton<DatabaseInitializer>();

        services.AddSingleton<IMonsterRepository, MonsterRepository>();
        services.AddSingleton<IMonsterTypeRepository, MonsterTypeRepository>();
        services.AddSingleton<IPlayerCharacterRepository, PlayerCharacterRepository>();
        services.AddSingleton<IEncounterRepository, EncounterRepository>();
        services.AddSingleton<IInitiativeRepository, InitiativeRepository>();
        services.AddSingleton<IFeatRepository, FeatRepository>();
        services.AddSingleton<IRaceRepository, RaceRepository>();
        services.AddSingleton<ICharacterClassRepository, CharacterClassRepository>();
        services.AddSingleton<IHouseRuleRepository, HouseRuleRepository>();
        services.AddSingleton<IItemRepository, ItemRepository>();
        services.AddSingleton<ILootTableRepository, LootTableRepository>();
        services.AddSingleton<ISpellRepository, SpellRepository>();
        services.AddSingleton<ITreasureTableRepository, TreasureTableRepository>();
        return services;
    }
}
