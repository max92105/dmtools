// Not yet brought to the standards (phase 7, file by file): this line goes when it is.
#nullable disable
#pragma warning disable

using System;
using System.IO;

namespace DMTools.Migrations.FiveETools
{
    /// <summary>Finds a 5e.tools data folder ("5etools - Spells"...) for the import migrations.</summary>
    public static class FiveEToolsDataFolder
    {
        /// <summary>
        /// The environment variable if set, else the folder next to the tool or in a parent folder (the folders sit next
        /// to the solution). Throws when it is not found, so the migration is not marked as applied.
        /// </summary>
        public static string Find(string folderName, string environmentVariable)
        {
            string fromEnv = Environment.GetEnvironmentVariable(environmentVariable);
            if (!string.IsNullOrWhiteSpace(fromEnv) && Directory.Exists(fromEnv)) return fromEnv;

            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, folderName);
                if (Directory.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }

            throw new DirectoryNotFoundException(
                $"5e.tools folder \"{folderName}\" not found next to the program or in a parent folder; set {environmentVariable} to its path.");
        }
    }
}
