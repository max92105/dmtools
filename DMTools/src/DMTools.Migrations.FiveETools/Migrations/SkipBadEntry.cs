using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Migrations;

/// <summary>
/// Maps one entry of the 5e.tools data. An entry whose data cannot be read is logged and left out, so one bad entry
/// does not stop the build: whatever the mapper throws on it, as the data has no schema the code can trust.
/// </summary>
internal static class SkipBadEntry
{
    /// <summary>The mapped entries, without those whose data cannot be read: each is given to <paramref name="logFailure"/> with the reason.</summary>
    public static List<T> MapAll<T>(IEnumerable<JObject> entries, Func<JObject, T> map, Action<JObject, string> logFailure)
        where T : class =>
        [.. entries.Select(entry => Map(() => map(entry), reason => logFailure(entry, reason))).OfType<T>()];

    /// <summary>The mapped entry, or null after <paramref name="logFailure"/> was given the reason.</summary>
    public static T? Map<T>(Func<T> map, Action<string> logFailure)
        where T : class
    {
        try
        {
            return map();
        }
        catch (Exception exception)
        {
            logFailure(exception.Message);
            return null;
        }
    }
}
