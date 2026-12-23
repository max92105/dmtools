using DMTools.Persistence;

namespace DMTools.DatabaseBuilder;

/// <summary>The shipped database in the repository: <c>database/DmToolDatabase.db</c> above the program's folder.</summary>
internal static class RepositoryDatabase
{
    private const string FolderName = "database";

    /// <summary>Its path, or null when the program doesn't run from inside the repository.</summary>
    public static string? Find()
    {
        for (DirectoryInfo? folder = new(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            string candidate = Path.Combine(folder.FullName, FolderName, DatabaseLocation.FileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}
