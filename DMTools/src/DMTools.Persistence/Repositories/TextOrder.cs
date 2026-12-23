namespace DMTools.Persistence.Repositories;

/// <summary>How names are sorted in lists: alphabetically, the same way on every computer whatever its language.</summary>
internal static class TextOrder
{
    public static readonly StringComparer Names = StringComparer.InvariantCulture;
}
