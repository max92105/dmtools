namespace DMTools.Migrations.FiveETools;

/// <summary>Finds a 5e.tools data folder ("5etools - Spells"...) for the import migrations.</summary>
public static class FiveEToolsDataFolder
{
    /// <summary>
    /// The folder the environment variable names, else the folder next to the tool or in a parent folder (the folders sit
    /// next to the solution).
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">It is not found: the migration is not marked as applied.</exception>
    public static string Find(string folderName, string environmentVariable)
    {
        string? fromEnvironment = Environment.GetEnvironmentVariable(environmentVariable);
        if (!string.IsNullOrWhiteSpace(fromEnvironment) && Directory.Exists(fromEnvironment))
        {
            return fromEnvironment;
        }

        for (DirectoryInfo? folder = new(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            string candidate = Path.Combine(folder.FullName, folderName);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new DirectoryNotFoundException(
            $"5e.tools folder \"{folderName}\" not found next to the program or in a parent folder; set {environmentVariable} to its path.");
    }
}
