namespace DMTools.Persistence.Tests.Initialization;

public sealed class DatabaseLocationTests
{
    [Fact]
    public void The_user_database_is_in_the_users_application_data_folder()
    {
        DatabaseLocation location = DatabaseLocation.ForCurrentUser(AppContext.BaseDirectory);

        string expectedFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DMTools");
        Assert.Equal(Path.Combine(expectedFolder, DatabaseLocation.FileName), location.DatabasePath);
    }

    [Fact]
    public void The_shipped_database_is_in_the_programs_Database_folder()
    {
        DatabaseLocation location = DatabaseLocation.ForCurrentUser(AppContext.BaseDirectory);

        Assert.Equal(Path.Combine(AppContext.BaseDirectory, "Database", DatabaseLocation.FileName), location.ShippedDatabasePath);
    }

    [Fact]
    public void Only_Windows_has_a_DM_Tools_1_1_database_to_copy() =>
        Assert.Equal(OperatingSystem.IsWindows(), DatabaseLocation.ForCurrentUser(AppContext.BaseDirectory).LegacyDatabasePath is not null);
}
