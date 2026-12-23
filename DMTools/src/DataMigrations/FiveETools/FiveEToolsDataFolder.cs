using System;
using System.IO;

namespace DatabaseCreationTool.FiveETools
{
    /// <summary>Finds a 5e.tools data folder ("5etools - Spells"...) for the import migrations.</summary>
    public static class FiveEToolsDataFolder
    {
        /// <summary>
        /// The environment variable if set, else the folder next to the tool or in a parent folder,
        /// else asks for its path. Throws when it is not found, so the migration is not marked as applied.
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

            Console.Write($"  Folder \"{folderName}\" not found. Enter its full path: ");
            string typed = (Console.ReadLine() ?? "").Trim('"', ' ');
            if (typed.Length > 0 && Directory.Exists(typed)) return typed;
            throw new DirectoryNotFoundException($"5e.tools folder not found (\"{folderName}\").");
        }
    }
}
