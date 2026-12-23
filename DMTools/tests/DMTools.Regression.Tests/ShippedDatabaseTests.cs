using DMTools.TestKit;

namespace DMTools.Regression.Tests;

public class ShippedDatabaseTests
{
    [Fact]
    public void Shipped_database_is_the_real_file_not_a_Git_LFS_pointer()
    {
        var database = new FileInfo(ShippedDatabase.Path);

        Assert.True(database.Exists, $"The shipped database is missing: {database.FullName}");
        Assert.True(
            database.Length >= ShippedDatabase.MinimumSizeInBytes,
            $"The shipped database is only {database.Length} bytes: probably a Git LFS pointer (run `git lfs pull`).");
    }

    [Fact]
    public void Shipped_database_matches_the_approved_snapshot()
    {
        string snapshot = DatabaseSnapshot.Of(ShippedDatabase.Path);

        ApprovedFile.Verify(snapshot, "database-snapshot", "txt");
    }
}
