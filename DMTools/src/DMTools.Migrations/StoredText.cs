namespace DMTools.Migrations;

/// <summary>Compares text kept in the database with text a migration brings.</summary>
internal static class StoredText
{
    /// <summary>
    /// True when both say the same, whatever their line endings ("\r\n" from Windows, "\n" from files and other
    /// systems), surrounding spaces, or null standing for empty.
    /// </summary>
    public static bool AreSame(string? stored, string? brought) => Normalize(stored) == Normalize(brought);

    private static string Normalize(string? text) => (text ?? "").ReplaceLineEndings("\n").Trim();
}
