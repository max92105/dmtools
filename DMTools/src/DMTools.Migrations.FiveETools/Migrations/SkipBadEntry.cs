namespace DMTools.Migrations.FiveETools.Migrations;

/// <summary>
/// Maps one entry of the 5e.tools data. An entry whose data cannot be read is logged and left out, so one bad entry
/// does not stop the build: whatever the mapper throws on it, as the data has no schema the code can trust.
/// </summary>
internal static class SkipBadEntry
{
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
