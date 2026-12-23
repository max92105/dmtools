using System.Reflection;
using DMTools.Persistence.Documents;
using LiteDB;

namespace DMTools.Persistence.Tests.Documents;

/// <summary>
/// Reads every document of every collection into its entity, writes it back and lists what changed. Text that is
/// missing, null or empty counts as the same (LiteDB stores empty text as null; the domain reads it as empty). An
/// ignored field is named alone (ignored in every collection) or as "collection.field".
/// </summary>
internal static class DocumentRoundTrip
{
    /// <summary>The collections of <see cref="DatabaseCollections"/>: name and entity type.</summary>
    public static IReadOnlyList<(string Name, Type EntityType)> MappedCollections(ILiteDatabase database) =>
        [.. typeof(DatabaseCollections).GetMethods(BindingFlags.Public | BindingFlags.Static).Select(method => CollectionOf(method, database))];

    /// <summary>A line per difference: collection, document id, field, stored value and written value.</summary>
    public static IReadOnlyList<string> Differences(ILiteDatabase database, IReadOnlySet<string> ignoredFields)
    {
        var differences = new List<string>();
        foreach ((string name, Type entityType) in MappedCollections(database))
        {
            HashSet<string> ignoredHere = [.. ignoredFields.Select(field => field.StartsWith(name + ".", StringComparison.Ordinal) ? field[(name.Length + 1)..] : field)];
            foreach (BsonDocument stored in database.GetCollection(name).FindAll())
            {
                object entity = database.Mapper.ToObject(entityType, stored);
                BsonDocument written = database.Mapper.ToDocument(entityType, entity);
                CompareDocuments(stored, written, $"{name}/{stored["_id"]}", ignoredHere, differences);
            }
        }

        return differences;
    }

    private static (string Name, Type EntityType) CollectionOf(MethodInfo collectionMethod, ILiteDatabase database)
    {
        object collection = collectionMethod.Invoke(null, [database])!;
        string name = (string)collectionMethod.ReturnType.GetProperty(nameof(ILiteCollection<object>.Name))!.GetValue(collection)!;
        return (name, collectionMethod.ReturnType.GetGenericArguments()[0]);
    }

    private static void CompareDocuments(BsonDocument stored, BsonDocument written, string where, IReadOnlySet<string> ignoredFields, List<string> differences)
    {
        foreach (string field in stored.Keys.Union(written.Keys).Where(field => !ignoredFields.Contains(field)))
        {
            BsonValue before = stored.TryGetValue(field, out BsonValue? storedValue) ? storedValue : BsonValue.Null;
            BsonValue after = written.TryGetValue(field, out BsonValue? writtenValue) ? writtenValue : BsonValue.Null;
            CompareValues(before, after, $"{where} {field}", ignoredFields, differences);
        }
    }

    private static void CompareValues(BsonValue before, BsonValue after, string where, IReadOnlySet<string> ignoredFields, List<string> differences)
    {
        if (before.IsDocument && after.IsDocument)
        {
            CompareDocuments(before.AsDocument, after.AsDocument, where, ignoredFields, differences);
        }
        else if (before.IsArray && after.IsArray && before.AsArray.Count == after.AsArray.Count)
        {
            for (int index = 0; index < before.AsArray.Count; index++)
            {
                CompareValues(before.AsArray[index], after.AsArray[index], $"{where}[{index}]", ignoredFields, differences);
            }
        }
        else if (!(IsEmptyText(before) && IsEmptyText(after)) && before != after)
        {
            differences.Add($"{where}: {before} -> {after}");
        }
    }

    private static bool IsEmptyText(BsonValue value) => value.IsNull || (value.IsString && value.AsString.Length == 0);
}
