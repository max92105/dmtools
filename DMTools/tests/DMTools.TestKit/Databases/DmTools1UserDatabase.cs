using LiteDB;

namespace DMTools.TestKit.Databases;

/// <summary>
/// A user database as the WPF app (DM Tools 1.x's data code, in friends' phase 3 installs) leaves it: the shipped
/// database, then a user's work as that code wrote it: every way it wrote documents, recorded before it was deleted
/// (phase 7, in <c>DmTools1UserDocuments.json</c>, LiteDB's JSON: each value keeps its type) and written back as it is,
/// with the ids the user deleted. Real documents for the mapping and the migrations: change-tracking fields, empty text
/// stored as null, skills saved with their screen type (<c>_type</c>), a copied monster, a saved fight...
/// </summary>
public sealed class DmTools1UserDatabase : IDisposable
{
    public const string GoblinName = "Legacy Goblin";
    public const string GoblinBossName = "Legacy Goblin Boss";
    public const int GoblinStealthBonus = 6;
    public const string PlayerCharacterName = "Aria";
    public const string EncounterName = "Ambush";
    public const string HomebrewFeatName = "Homebrew Feat";
    public const string CustomMonsterType = "Clockwork";

    /// <summary>The recorded file's key for the ids the user deleted, by collection.</summary>
    public const string RemovedKey = "$removed";

    private const string DocumentsFile = "Databases/DmTools1UserDocuments.json";

    private readonly TemporaryFile _file = ShippedDatabase.CreateCopy();

    public DmTools1UserDatabase()
    {
        BsonDocument recorded = Recorded();
        using var database = new LiteDatabase(new ConnectionString { Filename = _file.Path, Connection = ConnectionType.Direct });
        foreach ((string collection, BsonValue documents) in recorded.Where(pair => pair.Key != RemovedKey))
        {
            database.GetCollection(collection).Upsert(documents.AsArray.Select(document => document.AsDocument));
        }

        foreach ((string collection, BsonValue ids) in recorded[RemovedKey].AsDocument)
        {
            foreach (BsonValue id in ids.AsArray)
            {
                database.GetCollection(collection).Delete(id);
            }
        }

        GoblinId = MonsterIdNamed(database, GoblinName);
        GoblinBossId = MonsterIdNamed(database, GoblinBossName);
    }

    public Guid GoblinId { get; }

    public Guid GoblinBossId { get; }

    /// <summary>A copy for one test: tests run in parallel and LiteDB locks the file it opens.</summary>
    public TemporaryFile CreateCopy() => TemporaryFile.CopyOf(_file.Path);

    /// <summary>The ids of the documents the user wrote, by collection.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<BsonValue>> WrittenIds()
    {
        BsonDocument recorded = Recorded();
        return recorded.Where(pair => pair.Key != RemovedKey)
            .ToDictionary(pair => pair.Key, pair => (IReadOnlyList<BsonValue>)[.. pair.Value.AsArray.Select(document => document["_id"])]);
    }

    public void Dispose() => _file.Dispose();

    private static BsonDocument Recorded() =>
        JsonSerializer.Deserialize(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, DocumentsFile))).AsDocument;

    private static Guid MonsterIdNamed(LiteDatabase database, string name) =>
        database.GetCollection("monsters").FindOne(Query.EQ("Name", name))["_id"].AsGuid;
}
