namespace DMTools.Persistence.Initialization;

/// <summary>
/// The user's database was updated by a newer DM Tools than this one (it has migrations this one does not know): this one
/// would drop what the newer one added when it saves, so it does not open the database.
/// </summary>
public sealed class NewerDatabaseException : Exception
{
    public NewerDatabaseException()
        : this("")
    {
    }

    public NewerDatabaseException(string databasePath)
        : base(MessageFor(databasePath))
    {
    }

    public NewerDatabaseException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    private static string MessageFor(string databasePath) =>
        "This DM Tools is older than the one that last updated your database" + (databasePath.Length > 0 ? " (" + databasePath + ")" : "")
        + ".\n\nOpen the newest DM Tools instead (the one you installed last): this one could lose what the newer one added. "
        + "Your database was left as it is.";
}
