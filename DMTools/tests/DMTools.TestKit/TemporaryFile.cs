namespace DMTools.TestKit;

/// <summary>A file in the temporary folder, deleted when disposed.</summary>
public sealed class TemporaryFile : IDisposable
{
    private TemporaryFile(string path) => Path = path;

    public string Path { get; }

    /// <summary>A new, not yet existing file path with the given extension.</summary>
    public static TemporaryFile Create(string extension = ".tmp")
        => new(System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"dmtools-test-{Guid.NewGuid():N}{extension}"));

    /// <summary>A temporary copy of <paramref name="source"/>.</summary>
    public static TemporaryFile CopyOf(string source)
    {
        TemporaryFile copy = Create(System.IO.Path.GetExtension(source));
        File.Copy(source, copy.Path);
        return copy;
    }

    public void Dispose()
    {
        // LiteDB may leave a journal next to the database ("name-log.db").
        string journal = System.IO.Path.ChangeExtension(Path, null) + "-log" + System.IO.Path.GetExtension(Path);
        foreach (string file in new[] { Path, journal })
        {
            if (File.Exists(file))
            {
                File.Delete(file);
            }
        }
    }
}
