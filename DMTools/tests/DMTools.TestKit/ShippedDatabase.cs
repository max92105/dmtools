namespace DMTools.TestKit;

/// <summary>The database shipped with DM Tools (database/DmToolDatabase.db), copied next to the tests.</summary>
public static class ShippedDatabase
{
    /// <summary>A real database weighs tens of megabytes; a Git LFS pointer left in its place, about a hundred bytes.</summary>
    public const long MinimumSizeInBytes = 1024 * 1024;

    public static string Path { get; } = System.IO.Path.Combine(AppContext.BaseDirectory, "Database", "DmToolDatabase.db");

    /// <summary>A copy that a test may change freely; deleted when disposed.</summary>
    public static TemporaryFile CreateCopy() => TemporaryFile.CopyOf(Path);
}
