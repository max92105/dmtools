using System.Text.Json;

namespace DMTools.Presentation.Editing;

/// <summary>
/// Deep copies of stored objects. An editor changes a copy of what it loaded, field by field: every field it does not
/// show (old text fields, values added by a later version) is copied as it was, so saving never loses one.
/// </summary>
public static class Copies
{
    public static T Of<T>(T value)
        where T : class =>
        JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value))
        ?? throw new InvalidOperationException($"A {typeof(T).Name} could not be copied.");

    /// <summary>The same content, written out: two objects with the same text have the same content.</summary>
    public static string TextOf<T>(T value) => JsonSerializer.Serialize(value);
}
