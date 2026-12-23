using Data.Constants;
using Data.Objects;
using DMTools.Helpers;
using DMTools.TestKit;
using LiteDB;

namespace DMTools.Regression.Tests.Legacy;

/// <summary>
/// A copy of the shipped database, used by the WPF code through DatabaseInfo.DatabasePath, and its content loaded once
/// for the export tests.
/// </summary>
public sealed class LegacyDatabaseFixture : IDisposable
{
    private readonly TemporaryFile _database = ShippedDatabase.CreateCopy();

    public LegacyDatabaseFixture()
    {
        DatabaseInfo.DatabasePath = _database.Path;
        StatBlockHelper.Initialize();

        using LiteDatabase database = OpenReadOnly();
        Feats = database.GetCollection<Feat>("feats").FindAll().ToList();
        Races = database.GetCollection<Race>("races").FindAll().OrderBy(race => race.SortOrder).ToList();
        RaceTraits = database.GetCollection<RaceTrait>("raceTraits").FindAll().ToList();
        Classes = database.GetCollection<CharacterClass>("classes").FindAll().ToList();
        Subclasses = database.GetCollection<Subclass>("subclasses").FindAll().ToList();
    }

    public IReadOnlyList<Feat> Feats { get; }

    public IReadOnlyList<Race> Races { get; }

    public IReadOnlyList<RaceTrait> RaceTraits { get; }

    public IReadOnlyList<CharacterClass> Classes { get; }

    public IReadOnlyList<Subclass> Subclasses { get; }

    /// <summary>The first monster with this name (several books may share a name).</summary>
    public Guid MonsterId(string name)
    {
        using LiteDatabase database = OpenReadOnly();
        return database.GetCollection("monsters").FindOne(Query.EQ("Name", name))["_id"].AsGuid;
    }

    public void Dispose() => _database.Dispose();

    private LiteDatabase OpenReadOnly() => new($"Filename={_database.Path};ReadOnly=true");
}
