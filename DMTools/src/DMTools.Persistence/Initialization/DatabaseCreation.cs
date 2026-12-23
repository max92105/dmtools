namespace DMTools.Persistence.Initialization;

/// <summary>Where the user's database came from when DM Tools started.</summary>
public enum DatabaseCreation
{
    /// <summary>It was already there.</summary>
    AlreadyThere,

    /// <summary>First launch: copied from the database installed with DM Tools.</summary>
    CopiedFromShippedDatabase,

    /// <summary>First launch: copied from the database DM Tools 1.1 kept in its program folder.</summary>
    CopiedFromDmTools11,

    /// <summary>First launch without the database installed with DM Tools: started empty.</summary>
    StartedEmpty,
}
