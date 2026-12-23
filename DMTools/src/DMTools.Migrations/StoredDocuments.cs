using LiteDB;

namespace DMTools.Migrations;

/// <summary>
/// Changes fields of stored documents and leaves every other field as it is: a migration writes only what it changes
/// (README.md).
/// </summary>
internal static class StoredDocuments
{
    /// <exception cref="InvalidOperationException">The document is not there.</exception>
    public static void SetFields(ILiteDatabase database, string collection, Guid id, IReadOnlyDictionary<string, BsonValue> fields)
    {
        ILiteCollection<BsonDocument> documents = database.GetCollection(collection);
        BsonDocument document = documents.FindById(id)
            ?? throw new InvalidOperationException($"No document {id} in {collection}.");
        foreach ((string field, BsonValue value) in fields)
        {
            document[field] = value;
        }

        documents.Update(document);
    }
}
