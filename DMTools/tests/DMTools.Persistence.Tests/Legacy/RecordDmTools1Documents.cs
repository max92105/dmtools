using DMTools.TestKit;
using DMTools.TestKit.Databases;
using LiteDB;

namespace DMTools.Persistence.Tests.Legacy;

/// <summary>
/// Records what DM Tools 1.x's data code writes (<see cref="DmTools1UserDatabaseWriter"/>) as the documents it added or
/// changed, and the ids it removed, compared with the shipped database: <c>DmTools1UserDocuments.json</c>. Run on demand
/// (DMTOOLS_RECORD_TO, the file to write), once, before that code was deleted.
/// </summary>
public sealed class RecordDmTools1Documents
{
    [Fact]
    public void Record()
    {
        string output = Environment.GetEnvironmentVariable("DMTOOLS_RECORD_TO") ?? "";
        Assert.SkipWhen(output.Length == 0, "Recording only on demand.");
        using var writer = new DmTools1UserDatabaseWriter();
        using TemporaryFile shipped = ShippedDatabase.CreateCopy();
        using LiteDatabase user = Open(writer.Path);
        using LiteDatabase original = Open(shipped.Path);
        var recorded = new BsonDocument();
        var removed = new BsonDocument();
        foreach (string name in user.GetCollectionNames().Order(StringComparer.Ordinal))
        {
            Dictionary<string, string> before = original.CollectionExists(name)
                ? original.GetCollection(name).FindAll().ToDictionary(document => document["_id"].ToString(), document => JsonSerializer.Serialize(document))
                : [];
            List<BsonDocument> after = [.. user.GetCollection(name).FindAll()];
            BsonValue[] written = [.. after.Where(document => before.GetValueOrDefault(document["_id"].ToString()) != JsonSerializer.Serialize(document))];
            HashSet<string> kept = [.. after.Select(document => document["_id"].ToString())];
            BsonValue[] gone = [.. original.CollectionExists(name) ? original.GetCollection(name).FindAll().Where(document => !kept.Contains(document["_id"].ToString())).Select(document => document["_id"]) : []];
            if (written.Length > 0)
            {
                recorded[name] = new BsonArray(written);
            }

            if (gone.Length > 0)
            {
                removed[name] = new BsonArray(gone);
            }
        }

        recorded[DmTools1UserDatabase.RemovedKey] = removed;
        File.WriteAllText(output, JsonSerializer.Serialize(recorded, indent: true));
    }

    private static LiteDatabase Open(string path) =>
        new(new ConnectionString { Filename = path, Connection = ConnectionType.Direct, ReadOnly = true });
}
