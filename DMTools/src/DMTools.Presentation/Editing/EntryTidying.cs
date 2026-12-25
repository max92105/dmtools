namespace DMTools.Presentation.Editing;

/// <summary>
/// The tidying of an exportable entry on save, field by field: only a field the user changed is tidied. Migrations keep
/// a record the user changed (they compare its text): tidying an untouched imported text would mark it changed and stop
/// later corrections.
/// </summary>
public static class EntryTidying
{
    /// <summary>The text tidied when it differs from the one loaded; the loaded text as it was otherwise.</summary>
    public static string IfChanged(string typed, string loaded, Func<string, string> tidy)
    {
        ArgumentNullException.ThrowIfNull(tidy);
        return typed == loaded ? loaded : tidy(typed);
    }
}
