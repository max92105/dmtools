namespace DMTools.Regression.Tests.Legacy;

/// <summary>
/// The WPF code keeps the database path in a static property (DatabaseInfo.DatabasePath): its tests share one database and
/// never run in parallel.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SharedLegacyDatabase : ICollectionFixture<LegacyDatabaseFixture>
{
    public const string Name = "Legacy WPF code";
}
