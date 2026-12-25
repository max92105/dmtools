using System.Security.Cryptography;
using System.Text;
using LiteDB;

namespace DMTools.DatabaseBuilder.Comparison;

/// <summary>
/// What a database holds, read so that two builds of it compare by content: every id (a Guid or an ObjectId) is replaced
/// by a hash of the document it names (so a reference to the wrong document still shows, though ids are new at each
/// build), dates by a placeholder (migrations record when they ran); each collection is a list of documents in no order,
/// and the indexes are one more ("$indexes").
/// </summary>
internal sealed class DatabaseContent
{
    public const string IndexesCollection = "$indexes";

    private const string IdField = "_id";

    private DatabaseContent(IReadOnlyDictionary<string, IReadOnlyList<string>> collections) => Collections = collections;

    /// <summary>Each collection's documents as text, sorted.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Collections { get; }

    /// <summary>Reads the database without changing it.</summary>
    public static DatabaseContent Read(string path)
    {
        using var database = new LiteDatabase(new ConnectionString { Filename = path, Connection = ConnectionType.Direct, ReadOnly = true });
        Dictionary<string, List<BsonDocument>> documents = database.GetCollectionNames()
            .ToDictionary(name => name, name => database.GetCollection(name).FindAll().ToList(), StringComparer.Ordinal);
        Dictionary<string, string> namedDocuments = NamedDocuments(documents.Values.SelectMany(list => list));
        var collections = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach ((string name, List<BsonDocument> list) in documents)
        {
            collections[name] = [.. list.Select(document => Text(document, namedDocuments)).Order(StringComparer.Ordinal)];
        }

        collections[IndexesCollection] = Indexes(database);
        return new DatabaseContent(collections);
    }

    /// <summary>Each id's document, as text without its ids.</summary>
    private static Dictionary<string, string> NamedDocuments(IEnumerable<BsonDocument> documents)
    {
        var named = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (BsonDocument document in documents)
        {
            if (document.TryGetValue(IdField, out BsonValue id) && IsId(id))
            {
                named[id.ToString()] = Text(document, namedDocuments: null);
            }
        }

        return named;
    }

    private static List<string> Indexes(LiteDatabase database)
    {
        using IBsonDataReader reader = database.Execute("SELECT collection, name, expression, unique FROM $indexes");
        var indexes = new List<string>();
        while (reader.Read())
        {
            indexes.Add(JsonSerializer.Serialize(reader.Current));
        }

        return [.. indexes.Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// A document as text, fields in order, without its own id; an id inside it is the hash of the document it names
    /// (<paramref name="namedDocuments"/>), or "id" while those are being read.
    /// </summary>
    private static string Text(BsonValue value, Dictionary<string, string>? namedDocuments) => value switch
    {
        { IsDocument: true } => "{" + string.Join(",", value.AsDocument.Where(field => field.Key != IdField).OrderBy(field => field.Key, StringComparer.Ordinal)
            .Select(field => field.Key + ":" + Text(field.Value, namedDocuments))) + "}",
        { IsArray: true } => "[" + string.Join(",", value.AsArray.Select(item => Text(item, namedDocuments))) + "]",
        _ when IsId(value) => Reference(value, namedDocuments),
        { IsDateTime: true } => "date",
        _ => JsonSerializer.Serialize(value),
    };

    private static string Reference(BsonValue id, Dictionary<string, string>? namedDocuments)
    {
        if (namedDocuments is null)
        {
            return "id";
        }

        // An id that names no document (a fixed id of the rules: abilities, skills...) is compared as it is.
        return namedDocuments.TryGetValue(id.ToString(), out string? named) ? "ref:" + Hash(named) : "id:" + id;
    }

    private static bool IsId(BsonValue value) => value.IsGuid || value.IsObjectId;

    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
}
