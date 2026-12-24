namespace DMTools.Persistence.Initialization;

/// <summary>Where the user's database came from when DM Tools started.</summary>
public enum DatabaseCreation
{
    /// <summary>It was already there.</summary>
    AlreadyThere,

    /// <summary>First launch: copied from the database installed with DM Tools.</summary>
    CopiedFromShippedDatabase,

    /// <summary>
    /// First launch: copied from an earlier database (<see cref="DatabaseLocation.FirstCopySourcePath"/>): DM Tools 1.1's,
    /// or the user's own for the preview of the new app.
    /// </summary>
    CopiedFromEarlierDatabase,

    /// <summary>First launch without the database installed with DM Tools: started empty.</summary>
    StartedEmpty,
}
