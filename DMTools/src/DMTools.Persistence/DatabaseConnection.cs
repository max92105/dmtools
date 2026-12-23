using DMTools.Persistence.Documents;
using LiteDB;

namespace DMTools.Persistence;

/// <summary>
/// The one place that opens the database. It is opened for each piece of work and closed after it, as DM Tools has
/// always done: the file stays complete on disk between operations (safe to copy), and other code of the same program
/// can open it in between.
/// </summary>
public sealed class DatabaseConnection
{
    private readonly BsonMapper _mapper = DocumentMapping.Create();

    /// <summary>A connection to the database DM Tools works on (<see cref="DatabaseLocation.DatabasePath"/>).</summary>
    public DatabaseConnection(DatabaseLocation location)
        : this(location.DatabasePath)
    {
    }

    /// <summary>A connection to the database file at <paramref name="databasePath"/> (created when first opened).</summary>
    public DatabaseConnection(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        DatabasePath = databasePath;
    }

    public string DatabasePath { get; }

    /// <summary>Opens the database with DM Tools' document mapping; dispose it to close it.</summary>
    public ILiteDatabase Open() =>
        new LiteDatabase(new ConnectionString { Filename = DatabasePath, Connection = ConnectionType.Direct }, _mapper);

    /// <summary>Opens the database, runs <paramref name="query"/> and closes the database.</summary>
    public TResult Read<TResult>(Func<ILiteDatabase, TResult> query) => Use(query);

    /// <summary>
    /// Opens the database, runs <paramref name="work"/>, which manages its own transactions (the migrations), and closes
    /// the database.
    /// </summary>
    public TResult Use<TResult>(Func<ILiteDatabase, TResult> work)
    {
        using ILiteDatabase database = Open();
        return work(database);
    }

    /// <summary>Opens the database, runs <paramref name="change"/> in one transaction and closes the database.</summary>
    public void Write(Action<ILiteDatabase> change)
    {
        using ILiteDatabase database = Open();
        database.BeginTrans();
        try
        {
            change(database);
            database.Commit();
        }
        catch
        {
            database.Rollback();
            throw;
        }
    }
}
