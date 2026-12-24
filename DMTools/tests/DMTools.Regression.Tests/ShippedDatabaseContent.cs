using DMTools.Core.Persistence;
using DMTools.Domain.Classes;
using DMTools.Domain.Feats;
using DMTools.Domain.Races;
using DMTools.Persistence;
using DMTools.TestKit;
using LiteDB;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Regression.Tests;

/// <summary>A copy of the shipped database read through DM Tools' repositories, loaded once for the regression tests.</summary>
public sealed class ShippedDatabaseContent : IDisposable
{
    private readonly TemporaryFile _database = ShippedDatabase.CreateCopy();
    private readonly ServiceProvider _services;

    public ShippedDatabaseContent()
    {
        _services = new ServiceCollection()
            .AddPersistence(new DatabaseLocation(_database.Path, ShippedDatabase.Path))
            .BuildServiceProvider();

        Feats = Repository<IFeatRepository>().GetAll();
        IRaceRepository races = Repository<IRaceRepository>();
        Races = races.GetRaces();
        RaceTraits = races.GetTraits();
        ICharacterClassRepository classes = Repository<ICharacterClassRepository>();
        Classes = classes.GetClasses();
        Subclasses = classes.GetSubclasses();
    }

    public IReadOnlyList<Feat> Feats { get; }

    /// <summary>In list order.</summary>
    public IReadOnlyList<Race> Races { get; }

    public IReadOnlyList<RaceTrait> RaceTraits { get; }

    public IReadOnlyList<CharacterClass> Classes { get; }

    public IReadOnlyList<Subclass> Subclasses { get; }

    public IMonsterRepository Monsters => Repository<IMonsterRepository>();

    /// <summary>The id of the first monster with this name in the database (several books may share a name).</summary>
    public Guid FirstMonsterNamed(string name)
    {
        using var database = new LiteDatabase($"Filename={_database.Path};ReadOnly=true");
        return database.GetCollection("monsters").FindOne(Query.EQ("Name", name))["_id"].AsGuid;
    }

    public void Dispose()
    {
        _services.Dispose();
        _database.Dispose();
    }

    private TRepository Repository<TRepository>()
        where TRepository : notnull => _services.GetRequiredService<TRepository>();
}
