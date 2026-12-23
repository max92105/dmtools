using DMTools.TestKit;

namespace DMTools.Persistence.Tests;

/// <summary>A database file for one test (new and empty, or a copy), deleted afterwards.</summary>
internal sealed class TemporaryDatabase : IDisposable
{
    private readonly TemporaryFile _file;

    private TemporaryDatabase(TemporaryFile file)
    {
        _file = file;
        Connection = new DatabaseConnection(file.Path);
    }

    public DatabaseConnection Connection { get; }

    public static TemporaryDatabase CreateEmpty() => new(TemporaryFile.Create(".db"));

    public static TemporaryDatabase CopyOf(TemporaryFile copy) => new(copy);

    public void Dispose() => _file.Dispose();
}
