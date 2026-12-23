using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using LiteDB;

namespace DMTools.TestKit;

/// <summary>
/// A text summary of a database: each collection with its number of documents and a SHA-256 of its content (documents
/// ordered by _id, as JSON), then the applied migrations. Two databases with the same snapshot hold the same data.
/// </summary>
public static class DatabaseSnapshot
{
    private const string MigrationsCollection = "_migrations";

    public static string Of(string databasePath)
    {
        using var database = new LiteDatabase($"Filename={databasePath};ReadOnly=true");
        var snapshot = new StringBuilder(
            "# Shipped database snapshot: collections, document counts, SHA-256 of their content (documents ordered by _id)\n");

        foreach (string collection in database.GetCollectionNames()
                     .Where(name => name != MigrationsCollection)
                     .Order(StringComparer.Ordinal))
        {
            List<BsonDocument> documents = database.GetCollection(collection).FindAll()
                .OrderBy(document => document["_id"].ToString(), StringComparer.Ordinal)
                .ToList();
            snapshot.Append(CultureInfo.InvariantCulture, $"{collection}: {documents.Count} documents, sha256 {HashOf(documents)}\n");
        }

        IEnumerable<long> migrations = database.GetCollection(MigrationsCollection).FindAll()
            .Select(record => record["Version"].AsInt64)
            .Order();
        snapshot.Append(CultureInfo.InvariantCulture, $"migrations: {string.Join(", ", migrations)}\n");
        return snapshot.ToString();
    }

    private static string HashOf(IEnumerable<BsonDocument> documents)
    {
        string content = string.Join("\n", documents.Select(document => JsonSerializer.Serialize(document)));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
    }
}
